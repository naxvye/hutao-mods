using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;
using HuTao.Characters;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace HuTao.Cards;

/// <summary>
/// 火势回旋：对所有敌人造成 {Damage} 点伤害 4 次。（2026-12-08 调整：罕见→普通；2026-12-13 调整：4伤×4段，升级只加段数）
/// </summary>
[RegisterCard(typeof(HuTaoCardPool))]
public sealed class HuoShiHuiXuan : ModCardTemplate
{
    private const int BaseEnergyCost = 2;
    private const int BaseDamage = 4;
    private const decimal BaseHitCount = 4m;

    public HuoShiHuiXuan() : base(BaseEnergyCost, CardType.Attack, CardRarity.Common, TargetType.AllEnemies, true)
    {
    }

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(BaseDamage, ValueProp.Move),
        new DynamicVar("HitCount", BaseHitCount)
    ];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await DamageCmd.Attack((int)DynamicVars.Damage.BaseValue)
            .FromCard(this, cardPlay)
            .WithHitCount((int)DynamicVars["HitCount"].BaseValue)
            .WithHitFx("vfx/vfx_attack_blunt")
            .TargetingAllOpponents(Owner.Creature.CombatState!)
            .Execute(choiceContext);
    }

    protected override void OnUpgrade()
    {
        // 升级只加段数（4→5），伤害不变。
        DynamicVars["HitCount"].UpgradeValueBy(1m);
    }
}
