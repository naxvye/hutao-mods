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
using HuTao.Powers;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace HuTao.Cards;

/// <summary>
/// 焚心突刺：造成 {Damage} 点伤害；
/// 若处于蝶引状态，额外造成相当于攻击力 {AtkPercent}% 的伤害。
/// 加成通过 ModifyDamageAdditive 接入原生伤害管线，卡面预览与实际伤害一致。
/// </summary>
// [TEST-DISABLED] 测试新卡期间临时移出卡池，测试完恢复
// [RegisterCard(typeof(HuTaoCardPool))]
public sealed class FenXinTuCi : ModCardTemplate
{
    private const int BaseEnergyCost = 1;
    private const int BaseDamage = 8;

    private const decimal BaseAtkPercent = 50m;
    private const decimal UpgradeAtkPercentBonus = 50m;

    public FenXinTuCi() : base(BaseEnergyCost, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy, true)
    {
    }

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(BaseDamage, ValueProp.Move),
        new DynamicVar("AtkPercent", BaseAtkPercent)
    ];

    public override CardAssetProfile AssetProfile => new(
        PortraitPath: $"{Entry.ResPath}/images/cards/{GetType().Name}.png");

    // 自定义关键词（卡面悬停显示词条解释）。
    protected override IEnumerable<IHoverTip> AdditionalHoverTips => [HuTaoHoverTips.Atk];

    // 蝶引状态的攻击力百分比加成（仅在自身作为伤害来源的 powered attack 时生效，
    // 排除腐化附魔等 Unpowered 自伤，官方 StrengthPower 同款过滤）。
    public override decimal ModifyDamageAdditive(Creature? target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource, CardPlay? cardPlay)
    {
        if (cardSource != this || !props.IsPoweredAttack())
        {
            return base.ModifyDamageAdditive(target, amount, props, dealer, cardSource, cardPlay);
        }
        if (Owner?.Creature == null || Owner.Creature.GetPower<DieYinPower>() == null)
        {
            return base.ModifyDamageAdditive(target, amount, props, dealer, cardSource, cardPlay);
        }
        decimal percent = DynamicVars["AtkPercent"].BaseValue;
        return base.ModifyDamageAdditive(target, amount, props, dealer, cardSource, cardPlay) + HuTaoCmd.GetAtk(Owner) * percent / 100m;
    }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target, "cardPlay.Target");

        await DamageCmd.Attack((int)DynamicVars.Damage.BaseValue)
            .FromCard(this, cardPlay)
            .Targeting(cardPlay.Target)
            .WithHitFx("vfx/vfx_attack_blunt")
            .Execute(choiceContext);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(3m);
        DynamicVars["AtkPercent"].UpgradeValueBy(UpgradeAtkPercentBonus);
    }
}
