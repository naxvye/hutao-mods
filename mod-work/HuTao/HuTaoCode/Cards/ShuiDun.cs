using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using HuTao.Characters;
using HuTao.Combat;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace HuTao.Cards;

/// <summary>
/// 水盾：对一名敌人施加 2 层【水元素】，获得 {Block} 点格挡。
/// 升级：格挡 8→12。
/// </summary>
[RegisterCard(typeof(HuTaoCardPool))]
public sealed class ShuiDun : ModCardTemplate
{
    private const int BaseEnergyCost = 1;
    private const int ElementStacks = 2;
    private const decimal BaseBlock = 8m;
    private const decimal UpgradeBlockBonus = 4m;

    public ShuiDun() : base(BaseEnergyCost, CardType.Skill, CardRarity.Common, TargetType.AnyEnemy, true)
    {
    }

    public override bool GainsBlock => true;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new BlockVar(BaseBlock, ValueProp.Move)
    ];

    protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
        [HuTaoHoverTips.Hydro];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target, "cardPlay.Target");

        await ElementCmd.ApplyElement(choiceContext, Owner.Creature, cardPlay.Target,
            ElementType.Hydro, ElementStacks, this, cardPlay);
        await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, cardPlay);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Block.UpgradeValueBy(UpgradeBlockBonus);
    }
}
