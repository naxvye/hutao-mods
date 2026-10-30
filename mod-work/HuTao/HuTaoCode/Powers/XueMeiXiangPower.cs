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
/// 描述中的 {TotalDamage} 为实时动态变量（层数×基础伤害，tooltip 渲染时求值）。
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
    /// 触发一次：结算伤害并消耗 1 层。
    /// </summary>
    public async Task Trigger()
    {
        if (!Owner.IsAlive)
        {
            return;
        }
        decimal damage = Amount * BaseDamage;
        await CreatureCmd.Damage(new ThrowingPlayerChoiceContext(), Owner, damage,
            ValueProp.Unblockable | ValueProp.Unpowered, null, null);
        if (Owner.IsAlive && Amount > 0)
        {
            await PowerCmd.Decrement(this);
        }
    }

    public override async Task AfterSideTurnStart(CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        if (participants.Contains(Owner))
        {
            await Trigger();
        }
    }

    /// <summary>
    /// TotalDamage 动态变量：实时显示 层数×基础伤害。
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
            ? power.Amount * BaseDamage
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
