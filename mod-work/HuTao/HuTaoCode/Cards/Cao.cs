using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using HuTao.Characters;
using HuTao.Combat;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace HuTao.Cards;

/// <summary>
/// 草！：对所有敌人施加 {Stacks} 层【草元素】。
/// 草与火共存不消耗：敌人回合结束时受到 火层×草层×2 点燃烧伤害。
/// 升级：层数 2→4。
/// </summary>
[RegisterCard(typeof(HuTaoCardPool))]
public sealed class Cao : ModCardTemplate
{
    private const int BaseEnergyCost = 1;
    private const decimal BaseStacks = 2m;
    private const decimal UpgradeStacksBonus = 2m;

    public Cao() : base(BaseEnergyCost, CardType.Skill, CardRarity.Rare, TargetType.AllEnemies, true)
    {
    }

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar("Stacks", BaseStacks)
    ];

    protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
        [HuTaoHoverTips.Dendro];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        int stacks = (int)DynamicVars["Stacks"].BaseValue;
        foreach (Creature enemy in Owner.Creature.CombatState!.GetOpponentsOf(Owner.Creature).ToList())
        {
            if (!enemy.IsAlive)
            {
                continue;
            }
            await ElementCmd.ApplyElement(choiceContext, Owner.Creature, enemy,
                ElementType.Dendro, stacks, this, cardPlay);
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars["Stacks"].UpgradeValueBy(UpgradeStacksBonus);
    }
}
