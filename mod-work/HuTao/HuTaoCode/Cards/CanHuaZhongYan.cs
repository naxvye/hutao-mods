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
using HuTao.Powers;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace HuTao.Cards;

/// <summary>
/// 残花终焰：对所有敌人造成（【血梅香】总层数 × {DamageMult}）点伤害
/// （Q4-A：总层数 = 所有敌人身上的血梅香层数之和）。
/// 伤害走攻击管线（可被格挡、吃力量），通过 ModifyDamageAdditive 接入，
/// 卡面 {Damage} 实时显示 当前总层数×倍率。
/// 升级：倍率 ×2 → ×3。
/// </summary>
[RegisterCard(typeof(HuTaoCardPool))]
public sealed class CanHuaZhongYan : ModCardTemplate
{
    private const int BaseEnergyCost = 1;
    private const int BaseDamage = 0;
    private const decimal BaseDamageMult = 2m;

    public CanHuaZhongYan() : base(BaseEnergyCost, CardType.Attack, CardRarity.Uncommon, TargetType.AllEnemies, true)
    {
    }

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(BaseDamage, ValueProp.Move),
        new DynamicVar("DamageMult", BaseDamageMult)
    ];

    public override CardAssetProfile AssetProfile => new(
        PortraitPath: $"{Entry.ResPath}/images/cards/{GetType().Name}.png");

    protected override IEnumerable<IHoverTip> AdditionalHoverTips => [HuTaoHoverTips.XueMei];

    // 伤害 = 基础值 + 全场血梅香总层数 × DamageMult（仅在自身作为伤害来源的 powered attack 时生效）。
    public override decimal ModifyDamageAdditive(Creature? target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource, CardPlay? cardPlay)
    {
        decimal result = base.ModifyDamageAdditive(target, amount, props, dealer, cardSource, cardPlay);
        if (cardSource != this || Owner == null || !props.IsPoweredAttack())
        {
            return result;
        }
        decimal mult = DynamicVars["DamageMult"].BaseValue;
        return result + GetTotalXueMeiStacks() * mult;
    }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await DamageCmd.Attack((int)DynamicVars.Damage.BaseValue)
            .FromCard(this, cardPlay)
            .WithHitFx("vfx/vfx_attack_blunt")
            .TargetingAllOpponents(Owner.Creature.CombatState!)
            .Execute(choiceContext);
    }

    protected override void OnUpgrade()
    {
        DynamicVars["DamageMult"].UpgradeValueBy(1m);
    }

    /// <summary>所有敌人身上的血梅香层数之和（Q4-A）。</summary>
    private int GetTotalXueMeiStacks()
    {
        return Owner.Creature.CombatState!
            .GetOpponentsOf(Owner.Creature)
            .Sum(opponent => opponent.GetPower<XueMeiXiangPower>()?.Amount ?? 0);
    }
}
