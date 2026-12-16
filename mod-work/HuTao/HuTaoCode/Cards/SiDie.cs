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
/// 饲蝶（罕见技能）：失去 2 点生命；获得【蝶引】2 回合；抽 1 张牌。
/// 蝶引自带攻击力（2026-12-05 用户确认，与蝶引来生口径一致）：
/// 无蝶引时施加蝶引并按蝶引来生公式获得攻击力——
/// B 口径：跟随牌库中蝶引来生的升级状态（有升级版 = 7%~14% 最大生命随当前生命插值，否则 7%），
/// 快照值受「买一送一」加成；同时压入火附着栈。
/// 已有蝶引时：纯延长（升级后按 3 回合累加剩余回合），不重复提供攻击力（用户确认）。
/// 升级：失血 2→1、抽牌 1→2、蝶引 2→3 回合（2026-12-14 用户确认：升级再增加一回合蝶引）。
/// </summary>
[RegisterCard(typeof(HuTaoCardPool))]
public sealed class SiDie : ModCardTemplate
{
    private const int BaseEnergyCost = 1;
    private const decimal BaseHpLoss = 2m;
    private const decimal BaseDraw = 1m;
    private const decimal DieYinDuration = 2m;
    private const decimal FallbackAtkRatio = 0.07m;

    public SiDie() : base(BaseEnergyCost, CardType.Skill, CardRarity.Uncommon, TargetType.Self, true)
    {
    }

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar("HpLoss", BaseHpLoss),
        new DynamicVar("Duration", DieYinDuration),
        new DynamicVar("Draw", BaseDraw)
    ];

    // 自定义关键词（卡面悬停显示词条解释）。
    protected override IEnumerable<IHoverTip> AdditionalHoverTips => [HuTaoHoverTips.DieYin];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        Creature creature = Owner.Creature;

        // 失去生命（无保底保护，走统一入口）。
        await HuTaoCmd.LoseHpFromCard(choiceContext, Owner, (int)DynamicVars["HpLoss"].BaseValue, this, cardPlay);

        decimal duration = DynamicVars["Duration"].BaseValue;
        DieYinPower? existing = creature.GetPower<DieYinPower>();
        if (existing != null)
        {
            // 已有蝶引：纯延长 2 回合，不重复获得攻击力（2026-12-05 用户确认）。
            await PowerCmd.ModifyAmount(choiceContext, existing, duration, null, cardPlay.Card);
        }
        else
        {
            // 无蝶引：施加蝶引并按蝶引来生公式快照攻击力（受买一送一加成），与蝶引来生同口径。
            int atkGain = HuTaoCmd.BoostCardGain(creature, ComputeDieYinAtkGain());
            DieYinPower? dieYin = await PowerCmd.Apply<DieYinPower>(choiceContext, creature, duration, null, cardPlay.Card);
            if (dieYin != null)
            {
                dieYin.GrantedAtk = atkGain;
            }
            // 武器附着栈：蝶引触发 → 火附着。
            ElementInfusionState.PushDieYin();
            if (atkGain > 0)
            {
                await PowerCmd.Apply<HuTaoAtkPower>(choiceContext, creature, atkGain, null, cardPlay.Card);
            }
        }

        await CardPileCmd.Draw(choiceContext, (int)DynamicVars["Draw"].BaseValue, Owner);
    }

    /// <summary>
    /// 蝶引攻击力快照（B 口径）：按战斗牌库中蝶引来生的升级状态取公式——
    /// 有升级版 = 最大生命 7%~14% 随当前生命插值（向下取整）；否则 = 最大生命 7%（向下取整）。
    /// </summary>
    private int ComputeDieYinAtkGain()
    {
        IReadOnlyList<CardModel> cards = Owner.PlayerCombatState.AllCards.ToList();
        DieYinLaiSheng? laiSheng = cards.OfType<DieYinLaiSheng>().FirstOrDefault(c => c.CurrentUpgradeLevel > 0)
            ?? cards.OfType<DieYinLaiSheng>().FirstOrDefault();
        if (laiSheng == null)
        {
            return (int)Math.Floor(Owner.Creature.MaxHp * FallbackAtkRatio);
        }
        return DieYinLaiSheng.ComputeAtkGain(laiSheng);
    }

    protected override void OnUpgrade()
    {
        DynamicVars["HpLoss"].UpgradeValueBy(-1m);
        DynamicVars["Draw"].UpgradeValueBy(1m);
        // 2026-12-14 用户确认：升级蝶引 2→3 回合（延长已有蝶引时同样按 3 回合累加）。
        DynamicVars["Duration"].UpgradeValueBy(1m);
    }
}
