using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace HuTao.Powers;

/// <summary>
/// 控梅术（能力「控梅术」的载体，挂在玩家身上的常驻 buff）：
/// 1. 血梅香不再自动触发（见 XueMeiXiangPower.AfterSideTurnStart 的检查）；
/// 2. 玩家卡牌直接造成的攻击伤害，每段附加相当于全场血梅香总层数的伤害。
/// 加成通过 ModifyDamageAdditive 接入官方伤害管线：加在基础值之后、易伤/反应倍率之前，
/// 因此吃易伤等乘算加成（2026-11-23 用户确认），并随卡牌一起被格挡吸收。
/// 卡面预览（DamageVar.UpdateCardPreview）与实际结算共用同一钩子链，牌面数字实时含加成。
/// 排除范围（cardSource 为空）：血梅香触发伤害、燃烧/超载等反应固定伤害、非卡牌来源伤害。
/// </summary>
[RegisterPower]
public sealed class KongMeiShuPower : ModPowerTemplate
{
    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    // 单实例叠加：打出多张时层数 +1（重复打出只获得一半效果，见 BonusDamage），而不是生成多个独立实例。
    public override PowerInstanceType InstanceType => PowerInstanceType.None;

    public override string? CustomIconPath => $"{Entry.ResPath}/images/powers/kong_mei_shu.png";

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new BonusDamageVar()
    ];

    /// <summary>全场敌人血梅香总层数（所有敌人身上的层数求和，2026-11-23 用户确认口径）。</summary>
    public int TotalBonusStacks => Owner?.CombatState?.Enemies
        .Sum(enemy => enemy.GetPower<XueMeiXiangPower>()?.Amount ?? 0) ?? 0;

    /// <summary>
    /// 当前附加伤害：全场总层数 × 层数系数。重复打出只获得一半效果（2026-11-25 用户确认）：
    /// 第 1 层 = 1.0× 总层数，之后每层 +0.5×（即 系数 = 1 + 0.5×(层数-1)）。
    /// 结果四舍五入取整（2026-11-25 用户确认：buff 栏文本不显示小数，预览与结算保持一致口径）。
    /// </summary>
    public int BonusDamage => (int)Math.Round(TotalBonusStacks * (1m + 0.5m * (Amount - 1)), MidpointRounding.AwayFromZero);

    /// <summary>
    /// 附加伤害动态变量：实时显示全场血梅香总层数（与 ModifyDamageAdditive 同一口径）。
    /// 双路径求值：tooltip 的 {BonusDamage} 为不带 :diff() 的普通占位符，SmartFormat 默认走
    /// ToString()，因此必须同时重写 ToString() 与 GetBaseValueForIConvertible()（同 BurnDamageVar 经验）。
    /// </summary>
    private sealed class BonusDamageVar : DynamicVar
    {
        public BonusDamageVar() : base("BonusDamage", 0m)
        {
        }

        private int LiveValue => _owner is KongMeiShuPower power ? power.BonusDamage : 0;

        public override string ToString()
        {
            return LiveValue.ToString();
        }

        protected override decimal GetBaseValueForIConvertible()
        {
            return LiveValue;
        }
    }

    public override decimal ModifyDamageAdditive(Creature? target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource, CardPlay? cardPlay)
    {
        decimal result = base.ModifyDamageAdditive(target, amount, props, dealer, cardSource, cardPlay);
        // 仅玩家自己打出卡牌的攻击伤害（powered attack）；
        // dealer != Owner 时（敌人攻击玩家）不生效。
        if (dealer != Owner || cardSource == null || !props.IsPoweredAttack())
        {
            return result;
        }
        // 叠加递减（2026-11-25 用户确认）：重复打出只获得一半效果，每层 +0.5× 总层数。
        return result + BonusDamage;
    }
}
