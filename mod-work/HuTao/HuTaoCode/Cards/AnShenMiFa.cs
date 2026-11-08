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
using STS2RitsuLib.Combat.SecondaryResources;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace HuTao.Cards;

/// <summary>
/// 安神秘法：消耗 1 点能量与 2 点元素能量。对所有敌人造成 {Damage} 点伤害，
/// 并额外造成 {AtkPercent}% 攻击力的伤害；回复造成伤害 20% 的生命值（含被格挡的伤害，不计溢出；
/// 最多计算 2 个敌人）；若生命值低于等于 50%，伤害提高 20%，并额外回复造成伤害 50% 的生命值。
/// 升级：伤害 8→10，攻击力加成 150%→200%。
/// </summary>
[RegisterCard(typeof(HuTaoCardPool))]
[RegisterCharacterStarterCard(typeof(HuTaoCharacter), 1)]
public sealed class AnShenMiFa : ModCardTemplate
{
    private const int BaseEnergyCost = 1;
    private const int SpiritChargeCost = 2;

    private const decimal BaseDamage = 8m;
    private const decimal UpgradeDamageBonus = 2m;
    private const decimal BaseAtkPercent = 150m;
    private const decimal UpgradeAtkPercentBonus = 50m;

    private const decimal HealRatio = 0.2m;
    private const decimal LowHpHealRatio = 0.7m; // 基础 20% + 半血额外 50%。
    private const decimal LowHpDamageMultiplier = 1.2m;
    private const int MaxHealTargets = 2;

    public AnShenMiFa() : base(BaseEnergyCost, CardType.Attack, CardRarity.Basic, TargetType.AllEnemies, true)
    {
        // 挂接必需的元素能量附加费用：不足 2 点时 CanPlay 自动失败。
        this.SecondaryCosts().Set(HuTaoSecondaryResources.ElementalEnergy.Id, SpiritChargeCost);
    }

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(BaseDamage, ValueProp.Move),
        new DynamicVar("AtkPercent", BaseAtkPercent)
    ];

    public override CardAssetProfile AssetProfile => new(
        PortraitPath: $"{Entry.ResPath}/images/cards/{GetType().Name}.png");

    // 自定义关键词（卡面悬停显示词条解释）。
    protected override IEnumerable<IHoverTip> AdditionalHoverTips => [HuTaoHoverTips.ElementalEnergy, HuTaoHoverTips.Atk];

    // 攻击力百分比加成：+ 攻击力 × AtkPercent%（仅在自身作为伤害来源的 powered attack 时生效，
    // 排除腐化附魔等 Unpowered 自伤，官方 StrengthPower 同款过滤）。
    public override decimal ModifyDamageAdditive(Creature? target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource, CardPlay? cardPlay)
    {
        decimal result = base.ModifyDamageAdditive(target, amount, props, dealer, cardSource, cardPlay);
        if (cardSource != this || Owner == null || !props.IsPoweredAttack())
        {
            return result;
        }
        decimal percent = DynamicVars["AtkPercent"].BaseValue;
        return result + HuTaoCmd.GetAtk(Owner) * percent / 100m;
    }

    // 低血加成：生命值低于等于 50% 时伤害 ×1.2（仅 powered attack 生效，排除 Unpowered 自伤）。
    public override decimal ModifyDamageMultiplicative(Creature? target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource, CardPlay? cardPlay)
    {
        decimal result = base.ModifyDamageMultiplicative(target, amount, props, dealer, cardSource, cardPlay);
        if (cardSource != this || Owner == null || !props.IsPoweredAttack())
        {
            return result;
        }
        return Owner.Creature.CurrentHp * 2 <= Owner.Creature.MaxHp ? result * LowHpDamageMultiplier : result;
    }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var creature = Owner.Creature;
        bool lowHp = creature.CurrentHp * 2 <= creature.MaxHp;

        // 基础伤害值；攻击力加成与低血乘数由伤害管线（CreatureCmd → Hook.ModifyDamage）应用。
        AttackCommand attack = DamageCmd.Attack((int)DynamicVars.Damage.BaseValue)
            .FromCard(this, cardPlay)
            .TargetingAllOpponents(CombatState!)
            .WithHitFx("vfx/vfx_attack_blunt");
        await attack.Execute(choiceContext);

        // 回复基数 = 总伤害（含被格挡部分）- 溢出伤害；2026-11-07 调整：打在格挡上的伤害也计入。
        // 回复计算最多计入 2 个敌人（取造成伤害最高的两个）。
        int healBase = attack.Results
            .Select(group => group.Sum(d => d.TotalDamage - d.OverkillDamage))
            .OrderByDescending(total => total)
            .Take(MaxHealTargets)
            .Sum();
        int heal = (int)Math.Floor(healBase * (lowHp ? LowHpHealRatio : HealRatio));
        if (heal > 0)
        {
            await CreatureCmd.Heal(creature, heal, playAnim: true);
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(UpgradeDamageBonus);
        DynamicVars["AtkPercent"].UpgradeValueBy(UpgradeAtkPercentBonus);
    }
}
