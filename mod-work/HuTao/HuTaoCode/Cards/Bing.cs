using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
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
/// 冰！：【消耗】清除一名敌人身上的所有元素（直接移除不触发反应），并施加 {Stacks} 层【冰元素】。
/// 升级：层数 3→5。
/// </summary>
[RegisterCard(typeof(HuTaoCardPool))]
public sealed class Bing : ModCardTemplate
{
    private const int BaseEnergyCost = 1;
    private const decimal BaseStacks = 3m;
    private const decimal UpgradeStacksBonus = 2m;

    public Bing() : base(BaseEnergyCost, CardType.Skill, CardRarity.Uncommon, TargetType.AnyEnemy, true)
    {
    }

    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar("Stacks", BaseStacks)
    ];

    protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
        [HuTaoHoverTips.Cryo];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target, "cardPlay.Target");

        await ElementCmd.ClearAllElements(choiceContext, cardPlay.Target);
        await ElementCmd.ApplyElement(choiceContext, Owner.Creature, cardPlay.Target,
            ElementType.Cryo, (int)DynamicVars["Stacks"].BaseValue, this, cardPlay);
    }

    protected override void OnUpgrade()
    {
        DynamicVars["Stacks"].UpgradeValueBy(UpgradeStacksBonus);
    }
}
