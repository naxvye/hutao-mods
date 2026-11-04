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
/// 火势回旋：对所有敌人造成 {Damage} 点伤害 3 次。
/// </summary>
// [TEST-DISABLED] 测试新卡期间临时移出卡池，测试完恢复
// [RegisterCard(typeof(HuTaoCardPool))]
public sealed class HuoShiHuiXuan : ModCardTemplate
{
    private const int BaseEnergyCost = 2;
    private const int BaseDamage = 4;
    private const decimal BaseHitCount = 3m;

    public HuoShiHuiXuan() : base(BaseEnergyCost, CardType.Attack, CardRarity.Uncommon, TargetType.AllEnemies, true)
    {
    }

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(BaseDamage, ValueProp.Move),
        new DynamicVar("HitCount", BaseHitCount)
    ];

    public override CardAssetProfile AssetProfile => new(
        PortraitPath: $"{Entry.ResPath}/images/cards/{GetType().Name}.png");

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
        DynamicVars.Damage.UpgradeValueBy(1m);
        DynamicVars["HitCount"].UpgradeValueBy(1m);
    }
}
