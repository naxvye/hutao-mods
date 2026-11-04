using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using HuTao;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace HuTao.Powers;

/// <summary>
/// 血梅香（敌人身上的层数型 debuff）。
/// 回合自动型：敌人回合开始时触发一次 —— 造成 层数×基础伤害 点不可格挡伤害，随后消耗 1 层。
/// 「立即触发 N 次」由 <see cref="HuTaoCmd.TriggerXueMeiXiang"/> 调用本方法实现。
/// 伤害加成管线（血梅香组新增）：
/// - 血梅渗透：玩家身上的基础伤害加算 buff，基础伤害 2 → (2+Amount)（用户确认：加的是基础伤害，3 层时 3×2 → 3×3）。
/// - 梅火积势：目标层数 > 阈值时 ×(1+增伤%)（增伤 50% 基础 / 100% 升级；Q7：叠加后小数向上取整）。
/// 结算公式：ceil(层数 × (基础伤害 + 渗透加成) × (1+增伤%)?).
/// 描述中的 {TotalDamage} 为实时动态变量（含全部加成，tooltip 渲染时求值）。
/// </summary>
[RegisterPower]
public sealed class XueMeiXiangPower : ModPowerTemplate
{
    // 血梅香基础伤害：每次触发造成 层数 × 基础伤害 点伤害。
    public const decimal BaseDamage = 2m;

    public override PowerType Type => PowerType.Debuff;

    public override PowerStackType StackType => PowerStackType.Counter;

    public override string? CustomIconPath => $"{Entry.ResPath}/images/powers/xue_mei_xiang.png";

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new TotalDamageVar()
    ];

    /// <summary>
    /// 触发一次：结算伤害并（默认）消耗 1 层。
    /// </summary>
    /// <param name="consume">是否消耗 1 层（血梅绽放传 false）。</param>
    /// <param name="allowFission">是否允许血梅裂变的额外触发（防递归）。</param>
    public async Task Trigger(bool consume = true, bool allowFission = true)
    {
        if (!Owner.IsAlive)
        {
            return;
        }

        await CreatureCmd.Damage(new ThrowingPlayerChoiceContext(), Owner, ComputeDamage(Amount),
            ValueProp.Unblockable | ValueProp.Unpowered, null, null);

        // 梅焰余生：本战斗回合内有敌人死于血梅香伤害则置位（下回合开始结算奖励）。
        if (!Owner.IsAlive)
        {
            FindPlayerPower<MeiYanYuShengPower>()?.MarkKillThisRound();
        }

        if (consume && Owner.IsAlive && Amount > 0)
        {
            await PowerCmd.Decrement(this);
        }

        // 血梅裂变：本回合每次触发时额外触发一次，且额外触发同样消耗 1 层（Q3-B）。
        // 层数已被消耗至 0（power 被移除）或目标死亡时跳过。
        if (allowFission && Owner.IsAlive && Owner.GetPower<XueMeiXiangPower>() != null
            && FindPlayerPower<XueMeiLieBianPower>() != null)
        {
            await Trigger(consume: true, allowFission: false);
        }

        // 梅魂循环：每次触发计一次（每战斗回合最多生效 1 次）。
        FindPlayerPower<MeiHunXunHuanPower>()?.OnXueMeiXiangTriggered();
    }

    public override async Task AfterSideTurnStart(CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        if (participants.Contains(Owner))
        {
            await Trigger();
        }
    }

    /// <summary>
    /// 当前层数下一次触发的伤害（含血梅渗透/梅火积势加成，向上取整）。
    /// 供 TotalDamageVar 动态求值，与 Trigger 实际结算保持同一公式。
    /// </summary>
    internal decimal ComputeLiveDamage()
    {
        return ComputeDamage(Amount);
    }

    private decimal ComputeDamage(int amount)
    {
        // 血梅渗透：提高基础伤害（2 → 2+Amount），随层数相乘而非固定加算。
        decimal perStackDamage = BaseDamage + (FindPlayerPower<XueMeiShenTouPower>()?.Amount ?? 0);
        decimal result = amount * perStackDamage;
        MeiHuoJiShiPower? jiShi = FindPlayerPower<MeiHuoJiShiPower>();
        if (jiShi != null && amount > jiShi.Amount)
        {
            result *= jiShi.DamageMultiplier;
        }
        return Math.Ceiling(result);
    }

    /// <summary>查找玩家阵营身上（胡桃）的指定 Power；血梅香的 Owner 是敌人，加成来源均挂在玩家侧。</summary>
    private T? FindPlayerPower<T>() where T : PowerModel
    {
        return Owner.CombatState?.PlayerCreatures
            .Select(c => c.GetPower<T>())
            .FirstOrDefault(p => p != null);
    }

    /// <summary>
    /// TotalDamage 动态变量：实时显示 含加成的一次触发伤害。
    /// 注意：power tooltip 的 {TotalDamage} 为不带 :diff() 的普通占位符，SmartFormat 默认走
    /// ToString()（返回 BaseValue），因此必须同时重写 ToString() 与 GetBaseValueForIConvertible()
    /// 两条求值路径，缺一会退化为 BaseValue（曾导致 3 层只显示 2 点）。
    /// </summary>
    private sealed class TotalDamageVar : DynamicVar
    {
        public TotalDamageVar() : base("TotalDamage", 2m)
        {
        }

        private decimal LiveValue => _owner is XueMeiXiangPower power
            ? power.ComputeLiveDamage()
            : BaseValue;

        public override string ToString()
        {
            return ((int)LiveValue).ToString();
        }

        protected override decimal GetBaseValueForIConvertible()
        {
            return LiveValue;
        }
    }
}
