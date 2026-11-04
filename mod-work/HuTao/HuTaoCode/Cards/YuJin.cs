using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using HuTao.Characters;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace HuTao.Cards;

/// <summary>
/// 余烬：虚无。造成（{Damage}+攻击力×{AtkPercent}%）点伤害；若击杀目标，
/// 获得 1 点能量、抽 1 张牌，并将本牌立即返回手牌
/// （OnPlay 中确认击杀后直接 CardPileCmd.Add 加回手牌——打出后的移动只在牌仍在 Play 堆时执行，
/// 见 CardModel.cs 打出流程，因此不会重复进弃牌堆）。
/// 升级：伤害 6→9，攻击力加成 100%→150%。
/// </summary>
// [TEST-DISABLED] 测试新卡期间临时移出卡池，测试完恢复
// [RegisterCard(typeof(HuTaoCardPool))]
public sealed class YuJin : ModCardTemplate
{
    private const int BaseEnergyCost = 1;
    private const int BaseDamage = 6;

    // 攻击力加成（%）：基础 100%，升级 150%。
    private const decimal BaseAtkPercent = 100m;
    private const decimal UpgradeAtkPercentBonus = 50m;

    public YuJin() : base(BaseEnergyCost, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy, true)
    {
    }

    // 虚无：回合结束后此牌消耗（官方关键词，卡面自动附加"虚无。"文本与悬停解释）。
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Ethereal];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(BaseDamage, ValueProp.Move),
        new DynamicVar("AtkPercent", BaseAtkPercent)
    ];

    public override CardAssetProfile AssetProfile => new(
        PortraitPath: $"{Entry.ResPath}/images/cards/{GetType().Name}.png");

    // 自定义关键词（卡面悬停显示词条解释）。
    protected override IEnumerable<IHoverTip> AdditionalHoverTips => [HuTaoHoverTips.Atk];

    // 伤害 = 基础值 + 攻击力 × AtkPercent%（仅在自身作为伤害来源的 powered attack 时生效）。
    public override decimal ModifyDamageAdditive(Creature? target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource, CardPlay? cardPlay)
    {
        decimal result = base.ModifyDamageAdditive(target, amount, props, dealer, cardSource, cardPlay);
        if (cardSource != this || Owner == null || !props.IsPoweredAttack())
        {
            return result;
        }
        decimal percent = DynamicVars["AtkPercent"].BaseValue;
        return result + HuTaoCmd.GetAtk(Owner) * percent / 100m;
    }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target, "cardPlay.Target");

        await DamageCmd.Attack((int)DynamicVars.Damage.BaseValue)
            .FromCard(this, cardPlay)
            .Targeting(cardPlay.Target)
            .WithHitFx("vfx/vfx_attack_blunt")
            .Execute(choiceContext);

        if (cardPlay.Target.IsDead)
        {
            await PlayerCmd.GainEnergy(1, Owner);
            await CardPileCmd.Draw(choiceContext, 1, Owner);
            // 击杀回手：牌当前仍在 Play 堆，直接加入手牌；
            // 打出后的结果移动仅在牌位于 Play 堆时执行（CardModel 打出流程），因此不会再次进入弃牌堆。
            await CardPileCmd.Add(this, PileType.Hand);
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(3m);
        DynamicVars["AtkPercent"].UpgradeValueBy(UpgradeAtkPercentBonus);
    }
}
