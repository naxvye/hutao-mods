using MegaCrit.Sts2.Core.Commands;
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
/// 终祭蝶舞：造成 6 点伤害；
/// 若你处于蝶引状态，改为造成 6+{AtkPercent}% 攻击力 点伤害，并施加 {XueMeiStacks} 层血梅香。
/// 蝶引加成通过 ModifyDamageAdditive 接入游戏原生伤害管线，
/// 卡面预览（DamageVar）与实际伤害（CreatureCmd）自动应用同一加成与易伤/减伤修正。
/// </summary>
[RegisterCard(typeof(HuTaoCardPool))]
[RegisterCharacterStarterCard(typeof(HuTaoCharacter), 1)]
public sealed class ZhongJiDieWu : ModCardTemplate
{
    private const int BaseEnergyCost = 2;
    private const int BaseDamage = 6;

    // 追加比例（%）：基础 100%，升级 150%。
    private const decimal BaseAtkPercent = 100m;
    private const decimal UpgradeAtkPercentBonus = 50m;

    // 血梅香层数：基础 3，升级不增加。
    private const decimal BaseXueMeiStacks = 3m;

    public ZhongJiDieWu() : base(BaseEnergyCost, CardType.Attack, CardRarity.Basic, TargetType.AnyEnemy, true)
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

    // 蝶引状态的攻击力百分比加成（仅在自身作为伤害来源的 powered attack 时生效，
    // 排除腐化附魔等 Unpowered 自伤，官方 StrengthPower 同款过滤）。
    public override decimal ModifyDamageAdditive(Creature? target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource, CardPlay? cardPlay)
    {
        if (cardSource != this || !props.IsPoweredAttack())
        {
            return base.ModifyDamageAdditive(target, amount, props, dealer, cardSource, cardPlay);
        }
        if (Owner?.Creature == null || Owner.Creature.GetPower<DieYinPower>() == null)
        {
            return base.ModifyDamageAdditive(target, amount, props, dealer, cardSource, cardPlay);
        }
        decimal percent = DynamicVars["AtkPercent"].BaseValue;
        return base.ModifyDamageAdditive(target, amount, props, dealer, cardSource, cardPlay) + HuTaoCmd.GetAtk(Owner) * percent / 100m;
    }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target, "cardPlay.Target");

        await DamageCmd.Attack((int)DynamicVars.Damage.BaseValue)
            .FromCard(this, cardPlay)
            .Targeting(cardPlay.Target)
            .WithHitFx("vfx/vfx_attack_blunt")
            .Execute(choiceContext);

        if (Owner.Creature.GetPower<DieYinPower>() != null)
        {
            decimal stacks = DynamicVars["XueMeiStacks"].BaseValue;
            await PowerCmd.Apply<XueMeiXiangPower>(choiceContext, cardPlay.Target, stacks, null, cardPlay.Card);
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(3m);
        DynamicVars["AtkPercent"].UpgradeValueBy(UpgradeAtkPercentBonus);
    }
}
