using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;
using HuTao.Combat;

namespace HuTao.Powers;

/// <summary>
/// 火元素附着（敌人侧层数型）。衰减在敌人回合末由 ElementCmd 统一处理（层数减半向下取整）。
/// 敌人侧是被触发方，Power 描述本身即为完整解释（被动视角），不挂触发视角的元素弹窗。
/// </summary>
[RegisterPower]
public sealed class PyroPower : ModPowerTemplate
{
    public override PowerType Type => PowerType.Debuff;

    public override PowerStackType StackType => PowerStackType.Counter;

    public override string? CustomIconPath => $"{Entry.ResPath}/images/powers/pyro_element.png";
}

/// <summary>
/// 水元素附着（敌人侧层数型）。衰减在敌人回合末由 ElementCmd 统一处理（-1）。
/// 敌人侧是被触发方，Power 描述本身即为完整解释（被动视角），不挂触发视角的元素弹窗。
/// </summary>
[RegisterPower]
public sealed class HydroPower : ModPowerTemplate
{
    public override PowerType Type => PowerType.Debuff;

    public override PowerStackType StackType => PowerStackType.Counter;

    public override string? CustomIconPath => $"{Entry.ResPath}/images/powers/hydro_element.png";
}

/// <summary>
/// 雷元素附着（敌人侧层数型）。衰减在敌人回合末由 ElementCmd 统一处理（-1）。
/// 敌人侧是被触发方，Power 描述本身即为完整解释（被动视角），不挂触发视角的元素弹窗。
/// </summary>
[RegisterPower]
public sealed class ElectroPower : ModPowerTemplate
{
    public override PowerType Type => PowerType.Debuff;

    public override PowerStackType StackType => PowerStackType.Counter;

    public override string? CustomIconPath => $"{Entry.ResPath}/images/powers/electro_element.png";
}

/// <summary>
/// 冰元素附着（敌人侧层数型）。衰减在敌人回合末由 ElementCmd 统一处理（-1）。
/// 敌人侧是被触发方，Power 描述本身即为完整解释（被动视角），不挂触发视角的元素弹窗。
/// </summary>
[RegisterPower]
public sealed class CryoPower : ModPowerTemplate
{
    public override PowerType Type => PowerType.Debuff;

    public override PowerStackType StackType => PowerStackType.Counter;

    public override string? CustomIconPath => $"{Entry.ResPath}/images/powers/cryo_element.png";
}

/// <summary>
/// 草元素附着（敌人侧层数型）。衰减在敌人回合末由 ElementCmd 统一处理（-1）；
/// 与火元素共存时回合末触发燃烧。
/// 敌人侧是被触发方，Power 描述本身即为完整解释（被动视角），不挂触发视角的元素弹窗。
/// 描述中的 {BurnDamage} 为实时动态变量（火层×草层×2，tooltip 渲染时求值）。
/// </summary>
[RegisterPower]
public sealed class DendroPower : ModPowerTemplate
{
    public override PowerType Type => PowerType.Debuff;

    public override PowerStackType StackType => PowerStackType.Counter;

    public override string? CustomIconPath => $"{Entry.ResPath}/images/powers/dendro_element.png";

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new BurnDamageVar()
    ];

    /// <summary>
    /// 燃烧伤害动态变量：实时显示当前火层×草层×2（与 ElementCmd.OnEnemyTurnEnd 同一公式）。
    /// 注意：power tooltip 的 {BurnDamage} 为不带 :diff() 的普通占位符，SmartFormat 默认走
    /// ToString()（返回 BaseValue），因此必须同时重写 ToString() 与 GetBaseValueForIConvertible()
    /// 两条求值路径，缺一会退化为 BaseValue（同血梅香 TotalDamageVar 的经验）。
    /// </summary>
    private sealed class BurnDamageVar : DynamicVar
    {
        public BurnDamageVar() : base("BurnDamage", 0m)
        {
        }

        private int LiveValue => _owner is DendroPower power
            ? power.Owner.GetAttachAmount(ElementType.Pyro) * power.Amount * 2
            : 0;

        public override string ToString()
        {
            return LiveValue.ToString();
        }

        protected override decimal GetBaseValueForIConvertible()
        {
            return LiveValue;
        }
    }
}
