using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;
using HuTao.Characters;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace HuTao.Cards;

/// <summary>
/// 往生护符：获得 {Block} 点格挡。
/// </summary>
[RegisterCard(typeof(HuTaoCardPool))]
[RegisterCharacterStarterCard(typeof(HuTaoCharacter), 4)]
public sealed class WangShengHuFu : ModCardTemplate
{
    private const int BaseEnergyCost = 1;
    private const decimal BaseBlock = 6m;
    private const decimal UpgradeBlockBonus = 3m;

    public override bool GainsBlock => true;

    public WangShengHuFu() : base(BaseEnergyCost, CardType.Skill, CardRarity.Basic, TargetType.Self, true)
    {
    }

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new BlockVar(BaseBlock, ValueProp.Move)
    ];

    public override CardAssetProfile AssetProfile => new(
        PortraitPath: $"{Entry.ResPath}/images/cards/{GetType().Name}.png");

    protected override HashSet<CardTag> CanonicalTags => new() { CardTag.Defend };

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, cardPlay);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Block.UpgradeValueBy(UpgradeBlockBonus);
    }
}
