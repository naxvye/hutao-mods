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
using HuTao.Combat;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace HuTao.Cards;

/// <summary>
/// 雷！：【消耗】对所有敌人造成 {Damage} 点伤害，并施加 {Stacks} 层【雷元素】。
/// 自带元素施加的攻击牌，不触发武器附着（附着补充第 2 条）。
/// 升级：伤害 3→7，层数 2→4。
/// </summary>
[RegisterCard(typeof(HuTaoCardPool))]
public sealed class Lei : ModCardTemplate, ISelfElementAttack
{
    private const int BaseEnergyCost = 1;
    private const int BaseDamage = 3;
    private const decimal BaseStacks = 2m;
    private const int UpgradeDamageBonus = 4;
    private const decimal UpgradeStacksBonus = 2m;

    public Lei() : base(BaseEnergyCost, CardType.Attack, CardRarity.Rare, TargetType.AllEnemies, true)
    {
    }

    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(BaseDamage, ValueProp.Move),
        new DynamicVar("Stacks", BaseStacks)
    ];

    protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
        [HuTaoHoverTips.Electro];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        // 先造成伤害，再施加雷元素（施加时可触发超载等反应）。
        await DamageCmd.Attack((int)DynamicVars.Damage.BaseValue)
            .FromCard(this, cardPlay)
            .WithHitFx("vfx/vfx_attack_blunt")
            .TargetingAllOpponents(Owner.Creature.CombatState!)
            .Execute(choiceContext);

        int stacks = (int)DynamicVars["Stacks"].BaseValue;
        foreach (Creature enemy in Owner.Creature.CombatState!.GetOpponentsOf(Owner.Creature).ToList())
        {
            if (!enemy.IsAlive)
            {
                continue;
            }
            await ElementCmd.ApplyElement(choiceContext, Owner.Creature, enemy,
                ElementType.Electro, stacks, this, cardPlay);
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(UpgradeDamageBonus);
        DynamicVars["Stacks"].UpgradeValueBy(UpgradeStacksBonus);
    }
}
