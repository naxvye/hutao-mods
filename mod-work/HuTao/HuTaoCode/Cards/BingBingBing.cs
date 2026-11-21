using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using HuTao.Characters;
using HuTao.Combat;
using HuTao.Powers;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace HuTao.Cards;

/// <summary>
/// 冰冰冰：【虚无】。对所有敌人施加 {Stacks} 层【冰元素】；{Duration} 回合内每次攻击后，
/// 对被攻击的敌人额外施加 2 层【冰元素】。
/// 升级：去掉虚无。
/// </summary>
[RegisterCard(typeof(HuTaoCardPool))]
public sealed class BingBingBing : ModCardTemplate
{
    private const int BaseEnergyCost = 2;
    private const decimal BaseStacks = 3m;
    private const decimal BuffDuration = 3m;

    public BingBingBing() : base(BaseEnergyCost, CardType.Skill, CardRarity.Rare, TargetType.AllEnemies, true)
    {
    }

    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Ethereal];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar("Stacks", BaseStacks),
        new DynamicVar("Duration", BuffDuration)
    ];

    protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
        [HuTaoHoverTips.Cryo];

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
                ElementType.Cryo, stacks, this, cardPlay);
        }
        await PowerCmd.Apply<BingBingBingPower>(choiceContext, Owner.Creature,
            DynamicVars["Duration"].BaseValue, null, cardPlay.Card);
    }

    protected override void OnUpgrade()
    {
        // 升级唯一变化：去掉虚无（官方 Apparition 同款 RemoveKeyword 模式）。
        RemoveKeyword(CardKeyword.Ethereal);
    }
}
