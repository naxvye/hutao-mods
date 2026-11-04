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
/// 蝶灭连斩：造成（{Damage} + 攻击力×{AtkPercent}%）点伤害 2 次，并立即触发 2 次【血梅香】。
/// 加成通过 ModifyDamageAdditive 接入管线（每段独立结算，仅 powered attack 生效）。
/// </summary>
// [TEST-DISABLED] 测试新卡期间临时移出卡池，测试完恢复
// [RegisterCard(typeof(HuTaoCardPool))]
public sealed class DieMieLianZhan : ModCardTemplate
{
    private const int BaseEnergyCost = 2;
    private const int BaseDamage = 5;

    // 追加比例（%）：基础 50%，升级 80%。
    private const decimal BaseAtkPercent = 50m;
    private const decimal UpgradeAtkPercentBonus = 30m;

    public DieMieLianZhan() : base(BaseEnergyCost, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy, true)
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
    protected override IEnumerable<IHoverTip> AdditionalHoverTips => [HuTaoHoverTips.XueMei, HuTaoHoverTips.Atk];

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
            .WithHitCount(2)
            .WithHitFx("vfx/vfx_attack_blunt")
            .Targeting(cardPlay.Target)
            .Execute(choiceContext);

        // 血梅香立即触发 2 次（Trigger 内部自带存活检查，目标已死则安全跳过）。
        await HuTaoCmd.TriggerXueMeiXiang(cardPlay.Target, 2);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(2m);
        DynamicVars["AtkPercent"].UpgradeValueBy(UpgradeAtkPercentBonus);
    }
}
