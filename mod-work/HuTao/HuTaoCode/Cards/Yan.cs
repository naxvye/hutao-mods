using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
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
/// 岩！：获得 {Block} 点格挡，并对所有敌人附加 {Stacks} 层【岩元素】。
/// 岩元素不附着在敌人身上，只能与身上的火/水/雷/冰反应触发结晶
/// （每消耗 1 层获得 5 点格挡）；敌人没有元素时只获得基础格挡。
/// 升级：格挡 5→8，层数 1→2。
/// </summary>
[RegisterCard(typeof(HuTaoCardPool))]
public sealed class Yan : ModCardTemplate
{
    private const int BaseEnergyCost = 1;
    private const decimal BaseBlock = 5m;
    private const decimal UpgradeBlockBonus = 3m;
    private const decimal BaseGeoStacks = 1m;
    private const decimal UpgradeGeoStacksBonus = 1m;

    public Yan() : base(BaseEnergyCost, CardType.Skill, CardRarity.Uncommon, TargetType.AllEnemies, true)
    {
    }

    public override bool GainsBlock => true;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new BlockVar(BaseBlock, ValueProp.Move),
        new DynamicVar("Stacks", BaseGeoStacks)
    ];

    protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
        [HuTaoHoverTips.Geo];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, cardPlay);
        foreach (Creature enemy in Owner.Creature.CombatState!.GetOpponentsOf(Owner.Creature).ToList())
        {
            if (!enemy.IsAlive)
            {
                continue;
            }
            await ElementCmd.ApplyElement(choiceContext, Owner.Creature, enemy,
                ElementType.Geo, (int)DynamicVars["Stacks"].BaseValue, this, cardPlay);
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Block.UpgradeValueBy(UpgradeBlockBonus);
        DynamicVars["Stacks"].UpgradeValueBy(UpgradeGeoStacksBonus);
    }
}
