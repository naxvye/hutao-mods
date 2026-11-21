using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Cards;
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
/// 风！（攻击）：对一名敌人造成 {Damage} 点伤害，附加 1 层【风元素】，抽 {DrawCount} 张牌。
/// 自带风属性，不受武器附着影响（ISelfElementAttack）；直接伤害不吃反应倍率增幅。
/// 风元素触发扩散时：只对其余敌人施加 2 层该附着元素，每只敌人只结算一次伤害——
/// 触发蒸发/融化时为 本卡伤害×倍率，否则为本卡伤害。
/// 升级：伤害 5→8，抽牌 1→2。
/// </summary>
[RegisterCard(typeof(HuTaoCardPool))]
public sealed class Feng : ModCardTemplate, ISelfElementAttack
{
    private const int BaseEnergyCost = 0;
    private const int BaseDamage = 5;
    private const int UpgradeDamageBonus = 3;
    private const int AnemoStacks = 1;
    private const decimal BaseDrawCount = 1m;
    private const decimal UpgradeDrawBonus = 1m;

    public Feng() : base(BaseEnergyCost, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy, true)
    {
    }

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(BaseDamage, ValueProp.Move),
        new DynamicVar("DrawCount", BaseDrawCount)
    ];

    protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
        [HuTaoHoverTips.Anemo];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target, "cardPlay.Target");

        await DamageCmd.Attack((int)DynamicVars.Damage.BaseValue)
            .FromCard(this, cardPlay)
            .WithHitFx("vfx/vfx_attack_blunt")
            .Targeting(cardPlay.Target)
            .Execute(choiceContext);

        // 附加风元素并触发扩散；扩散伤害基数 = 本卡伤害（扩散施加的元素触发蒸发/融化时继承）
        await ElementCmd.ApplyElement(choiceContext, Owner.Creature, cardPlay.Target,
            ElementType.Anemo, AnemoStacks, this, cardPlay, (int)DynamicVars.Damage.BaseValue);
        await CardPileCmd.Draw(choiceContext, (int)DynamicVars["DrawCount"].BaseValue, Owner);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(UpgradeDamageBonus);
        DynamicVars["DrawCount"].UpgradeValueBy(UpgradeDrawBonus);
    }
}
