using MegaCrit.Sts2.Core.Combat;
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
/// 水！：对所有敌人施加 2 层【水元素】。获得雨帘剑 {Duration} 回合
/// （每回合首次攻击后，对被攻击的敌人施加 2 层【水元素】）。
/// 升级：雨帘剑持续时间 3→4 回合。（2026-12-13 费用 2→1）
/// </summary>
[RegisterCard(typeof(HuTaoCardPool))]
public sealed class Shui : ModCardTemplate
{
    private const int BaseEnergyCost = 1;
    private const int ElementStacks = 2;
    private const decimal BaseDuration = 3m;
    private const decimal UpgradeDurationBonus = 1m;

    public Shui() : base(BaseEnergyCost, CardType.Skill, CardRarity.Uncommon, TargetType.AllEnemies, true)
    {
    }

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar("Duration", BaseDuration)
    ];

    protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
        [HuTaoHoverTips.Hydro, HuTaoHoverTips.YuLianJian];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        foreach (Creature enemy in Owner.Creature.CombatState!.GetOpponentsOf(Owner.Creature).ToList())
        {
            if (!enemy.IsAlive)
            {
                continue;
            }
            await ElementCmd.ApplyElement(choiceContext, Owner.Creature, enemy,
                ElementType.Hydro, ElementStacks, this, cardPlay);
        }
        await PowerCmd.Apply<YuLianJianPower>(choiceContext, Owner.Creature,
            DynamicVars["Duration"].BaseValue, null, cardPlay.Card);
    }

    protected override void OnUpgrade()
    {
        DynamicVars["Duration"].UpgradeValueBy(UpgradeDurationBonus);
    }
}
