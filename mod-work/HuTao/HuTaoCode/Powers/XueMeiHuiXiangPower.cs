using HuTao;
using MegaCrit.Sts2.Core.Entities.Powers;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace HuTao.Powers;

/// <summary>
/// 血梅回响（能力「血梅回响」的载体，挂在玩家身上的常驻 buff，可叠加）：
/// 施加【血梅香】时抽 1 张牌（Q2-A：按施加动作计，不按层数计）。
/// 触发逻辑在 <see cref="HuTaoCmd.ApplyXueMeiXiang"/> 统一施加入口内实现。
/// </summary>
[RegisterPower]
public sealed class XueMeiHuiXiangPower : ModPowerTemplate
{
    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    // 单实例叠加：打出多张时层数 +1，而不是生成多个独立实例。
    public override PowerInstanceType InstanceType => PowerInstanceType.None;

    public override string? CustomIconPath => $"{Entry.ResPath}/images/powers/xue_mei_hui_xiang.png";
}
