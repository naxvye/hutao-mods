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
/// 残火回避：获得 {Block} 点格挡；
/// 若生命值低于等于 50%，额外获得 10 点格挡。
/// </summary>
// [TEST-DISABLED] 测试新卡期间临时移出卡池，测试完恢复
// [RegisterCard(typeof(HuTaoCardPool))]
public sealed class CanHuoHuiBi : ModCardTemplate
{
    private const int BaseEnergyCost = 1;
    private const decimal BaseBlock = 4m;
    private const decimal UpgradeBlockBonus = 2m;
    private const decimal BaseLowHpBlock = 10m;
    private const decimal UpgradeLowHpBlockBonus = 3m;

    public override bool GainsBlock => true;

    public CanHuoHuiBi() : base(BaseEnergyCost, CardType.Skill, CardRarity.Common, TargetType.Self, true)
    {
    }

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new BlockVar(BaseBlock, ValueProp.Move),
        new DynamicVar("LowHpBlock", BaseLowHpBlock)
    ];

    public override CardAssetProfile AssetProfile => new(
        PortraitPath: $"{Entry.ResPath}/images/cards/{GetType().Name}.png");

    protected override HashSet<CardTag> CanonicalTags => new() { CardTag.Defend };

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, cardPlay);
        if (Owner.Creature.CurrentHp * 2 <= Owner.Creature.MaxHp)
        {
            await CreatureCmd.GainBlock(Owner.Creature, (int)DynamicVars["LowHpBlock"].BaseValue, ValueProp.Move, cardPlay);
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Block.UpgradeValueBy(UpgradeBlockBonus);
        DynamicVars["LowHpBlock"].UpgradeValueBy(UpgradeLowHpBlockBonus);
    }
}
