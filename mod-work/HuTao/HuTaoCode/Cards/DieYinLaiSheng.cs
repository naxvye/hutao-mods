using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using HuTao.Characters;
using HuTao.Combat;
using HuTao.Powers;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace HuTao.Cards;

/// <summary>
/// 蝶引来生：失去 10% 当前生命（至少 1 点），进入蝶引状态（4 回合，升级 5 回合）。
/// 攻击力获取（均为最大生命值的百分比，随当前生命插值）：
/// - 未升级：最大生命值的 7%（向下取整）。
/// - 升级后：最大生命值的 7%~14%，满血 7%，血量越低越高（向下取整），并附加固有关键词。
/// 蝶引在玩家回合结束时自然到期才清除全部攻击力；战斗中重复打出仅刷新蝶引，
/// 且蝶引自身的攻击力份额以新快照替换（不叠加），其他来源的攻击力保留。
/// </summary>
[RegisterCard(typeof(HuTaoCardPool))]
[RegisterCharacterStarterCard(typeof(HuTaoCharacter), 1)]
public sealed class DieYinLaiSheng : ModCardTemplate
{
    private const int BaseEnergyCost = 1;

    private const decimal BaseAtkRatio = 0.07m;
    private const decimal UpgradedAtkRatio = 0.14m;

    private const decimal DieYinDuration = 4m;
    private const decimal UpgradeDurationBonus = 1m;

    public DieYinLaiSheng() : base(BaseEnergyCost, CardType.Skill, CardRarity.Basic, TargetType.Self, true)
    {
    }

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar("Duration", DieYinDuration),
        new DieYinAtkVar()
    ];

    /// <summary>
    /// 攻击力获取量：随当前生命实时计算（升级后 7%~14% 最大生命插值），卡面显示动态单数值。
    /// 局外（图鉴/牌库无 Creature 上下文）保持 BaseValue 兜底 = 胡桃初始生命 75 × 7% = 5。
    /// </summary>
    private sealed class DieYinAtkVar : DynamicVar
    {
        public DieYinAtkVar() : base("AtkGain", (int)Math.Floor(75m * BaseAtkRatio))
        {
        }

        public override void UpdateCardPreview(CardModel card, CardPreviewMode previewMode, Creature? target, bool runGlobalHooks)
        {
            Creature? creature = card.Owner?.Creature;
            if (creature != null && creature.MaxHp > 0)
            {
                PreviewValue = ComputeAtkGain(card);
            }
        }
    }

    // 卡面简洁化：蝶引/攻击力的详细规则放关键词解释弹窗
    protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
        [HuTaoHoverTips.DieYin, HuTaoHoverTips.Atk, HuTaoHoverTips.Pyro];

    public override CardAssetProfile AssetProfile => new(
        PortraitPath: $"{Entry.ResPath}/images/cards/{GetType().Name}.png");

    /// <summary>按升级状态与玩家血量计算本次蝶引获得的攻击力（最大生命值百分比口径）。</summary>
    internal static int ComputeAtkGain(CardModel card)
    {
        Creature? creature = card.Owner?.Creature;
        if (creature == null || creature.MaxHp <= 0)
        {
            // 局外兜底：胡桃初始生命 75 × 7%（向下取整）
            return (int)Math.Floor(75m * BaseAtkRatio);
        }
        if (card.CurrentUpgradeLevel > 0)
        {
            decimal lostRatio = 1m - (decimal)creature.CurrentHp / creature.MaxHp;
            decimal ratio = BaseAtkRatio + (UpgradedAtkRatio - BaseAtkRatio) * lostRatio;
            return (int)Math.Floor(creature.MaxHp * ratio);
        }
        return (int)Math.Floor(creature.MaxHp * BaseAtkRatio);
    }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var creature = Owner.Creature;

        // 重复施放 = 刷新：置 SuppressAtkClearOnRemoval 使旧蝶引移除时保留攻击力；
        // 蝶引自身的攻击力份额以本次快照替换（不叠加），其他来源（焚身步法等）不受影响。
        DieYinPower? existing = creature.GetPower<DieYinPower>();
        decimal oldShare = existing?.GrantedAtk ?? 0m;
        if (existing != null)
        {
            existing.SuppressAtkClearOnRemoval = true;
            await PowerCmd.Remove(existing);
        }

        // 失去 10% 当前生命（向下取整，至少 1 点）；蝶引来生不会把自己扣死：最多扣到剩 1 点生命
        // （1 血时打出不失血，仅刷新蝶引；该保护仅蝶引来生需要，其他失血卡不加）。
        int hpLoss = Math.Max(1, (int)Math.Floor(creature.CurrentHp * 0.1m));
        hpLoss = Math.Min(hpLoss, creature.CurrentHp - 1);
        await HuTaoCmd.LoseHpFromCard(choiceContext, Owner, hpLoss, this, cardPlay);

        // 攻击力快照：未升级=最大生命 7%；升级后=最大生命 7%~14% 随当前生命插值（满血 7%）。
        // 快照量受「买一送一」加成（四舍五入）后再记录 GrantedAtk，保证刷新替换的差值结算一致。
        int atkGain = HuTaoCmd.BoostCardGain(creature, ComputeAtkGain(this));

        DieYinPower? dieYin = await PowerCmd.Apply<DieYinPower>(choiceContext, creature, DynamicVars["Duration"].BaseValue, null, cardPlay.Card);
        if (dieYin != null)
        {
            dieYin.GrantedAtk = atkGain;
        }
        // 武器附着栈：蝶引触发 → 火附着（后触发的覆盖先触发的，双向覆盖由 ElementInfusionState 管理）。
        ElementInfusionState.PushDieYin();

        // 攻击力份额替换：增减差值（ModifyAmount 支持负 offset）。
        decimal delta = atkGain - oldShare;
        HuTaoAtkPower? atkPower = creature.GetPower<HuTaoAtkPower>();
        if (atkPower != null)
        {
            if (delta != 0m)
            {
                await PowerCmd.ModifyAmount(choiceContext, atkPower, delta, null, cardPlay.Card);
            }
        }
        else if (delta > 0m)
        {
            await PowerCmd.Apply<HuTaoAtkPower>(choiceContext, creature, delta, null, cardPlay.Card);
        }
    }

    protected override void OnUpgrade()
    {
        // 升级附加固有：战斗开始时必在手牌（官方 Aggression/Arsenal 同款）。
        AddKeyword(CardKeyword.Innate);
        // 蝶引持续时间 4→5 回合。
        DynamicVars["Duration"].UpgradeValueBy(UpgradeDurationBonus);
    }
}
