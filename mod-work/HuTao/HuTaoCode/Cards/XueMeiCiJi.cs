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
/// 血梅刺击：造成 {Damage} 点伤害，施加 {XueMeiStacks} 层【血梅香】。
/// 升级：伤害 8→10，血梅香 2→3 层。
/// </summary>
[RegisterCard(typeof(HuTaoCardPool))]
public sealed class XueMeiCiJi : ModCardTemplate
{
    private const int BaseEnergyCost = 1;
    private const int BaseDamage = 8;
    private const decimal BaseXueMeiStacks = 2m;

    public XueMeiCiJi() : base(BaseEnergyCost, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy, true)
    {
    }

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(BaseDamage, ValueProp.Move),
        new DynamicVar("XueMeiStacks", BaseXueMeiStacks)
    ];

    public override CardAssetProfile AssetProfile => new(
        PortraitPath: $"{Entry.ResPath}/images/cards/{GetType().Name}.png");

    protected override IEnumerable<IHoverTip> AdditionalHoverTips => [HuTaoHoverTips.XueMei];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target, "cardPlay.Target");

        await DamageCmd.Attack((int)DynamicVars.Damage.BaseValue)
            .FromCard(this, cardPlay)
            .Targeting(cardPlay.Target)
            .WithHitFx("vfx/vfx_attack_blunt")
            .Execute(choiceContext);

        int stacks = (int)DynamicVars["XueMeiStacks"].BaseValue;
        await HuTaoCmd.ApplyXueMeiXiang(choiceContext, Owner, cardPlay.Target, stacks, null, cardPlay);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(2m);
        DynamicVars["XueMeiStacks"].UpgradeValueBy(1m);
    }
}
