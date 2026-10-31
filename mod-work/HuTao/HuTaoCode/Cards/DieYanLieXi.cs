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
/// 蝶焰裂袭：对所有敌人造成（攻击力×{AtkPercent}%）点伤害（基础 0，卡面 {Damage} 动态显示实际总伤害），
/// 并施加 {XueMeiStacks} 层血梅香。
/// </summary>
[RegisterCard(typeof(HuTaoCardPool))]
public sealed class DieYanLieXi : ModCardTemplate
{
    private const int BaseEnergyCost = 1;
    private const int BaseDamage = 0;

    // 追加比例（%）：基础 50%，升级 75%。
    private const decimal BaseAtkPercent = 50m;
    private const decimal UpgradeAtkPercentBonus = 25m;

    // 血梅香层数：基础 2，升级 3。
    private const decimal BaseXueMeiStacks = 2m;

    public DieYanLieXi() : base(BaseEnergyCost, CardType.Attack, CardRarity.Uncommon, TargetType.AllEnemies, true)
    {
    }

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(BaseDamage, ValueProp.Move),
        new DynamicVar("AtkPercent", BaseAtkPercent),
        new DynamicVar("XueMeiStacks", BaseXueMeiStacks)
    ];

    public override CardAssetProfile AssetProfile => new(
        PortraitPath: $"{Entry.ResPath}/images/cards/{GetType().Name}.png");

    // 自定义关键词（卡面悬停显示词条解释）。
    protected override IEnumerable<IHoverTip> AdditionalHoverTips => [HuTaoHoverTips.XueMei, HuTaoHoverTips.Atk];

    // 伤害 = 攻击力 × AtkPercent%（无蝶引条件，仅在自身作为伤害来源的 powered attack 时生效）。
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

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await DamageCmd.Attack((int)DynamicVars.Damage.BaseValue)
            .FromCard(this, cardPlay)
            .WithHitFx("vfx/vfx_attack_blunt")
            .TargetingAllOpponents(Owner.Creature.CombatState!)
            .Execute(choiceContext);

        decimal stacks = DynamicVars["XueMeiStacks"].BaseValue;
        foreach (Creature opponent in Owner.Creature.CombatState!.GetOpponentsOf(Owner.Creature))
        {
            if (opponent.IsAlive)
            {
                await PowerCmd.Apply<XueMeiXiangPower>(choiceContext, opponent, stacks, null, cardPlay.Card);
            }
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars["AtkPercent"].UpgradeValueBy(UpgradeAtkPercentBonus);
        DynamicVars["XueMeiStacks"].UpgradeValueBy(1m);
    }
}
