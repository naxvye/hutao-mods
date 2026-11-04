using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Cards;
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
/// 血梅花开：造成 {Damage} 点伤害，施加「造成的伤害」层数的【血梅香】
/// （Q1-A：按实际造成的伤害数值计，被格挡吸收的部分也算——即 DamageResult.TotalDamage）。
/// 升级：伤害 5→8。
/// </summary>
[RegisterCard(typeof(HuTaoCardPool))]
public sealed class XueMeiHuaKai : ModCardTemplate
{
    private const int BaseEnergyCost = 2;
    private const int BaseDamage = 5;

    public XueMeiHuaKai() : base(BaseEnergyCost, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy, true)
    {
    }

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(BaseDamage, ValueProp.Move)
    ];

    public override CardAssetProfile AssetProfile => new(
        PortraitPath: $"{Entry.ResPath}/images/cards/{GetType().Name}.png");

    protected override IEnumerable<IHoverTip> AdditionalHoverTips => [HuTaoHoverTips.XueMei];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target, "cardPlay.Target");

        AttackCommand attack = await DamageCmd.Attack((int)DynamicVars.Damage.BaseValue)
            .FromCard(this, cardPlay)
            .Targeting(cardPlay.Target)
            .WithHitFx("vfx/vfx_attack_blunt")
            .Execute(choiceContext);

        // 施加层数 = 对目标实际造成的伤害数值（含被格挡吸收部分，Q1-A）。
        int dealt = attack.Results
            .SelectMany(hit => hit)
            .Where(result => result.Receiver == cardPlay.Target)
            .Sum(result => result.TotalDamage);
        await HuTaoCmd.ApplyXueMeiXiang(choiceContext, Owner, cardPlay.Target, dealt, null, cardPlay);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(3m);
    }
}
