using MegaCrit.Sts2.Core.Entities.Powers;
using HuTao;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace HuTao.Powers;

/// <summary>
/// 血梅裂变（技能「血梅裂变」的载体，挂在玩家身上的常驻 buff）：
/// 【血梅香】每次触发时额外触发 Amount 次（打出多张可叠加，2026-11-07），
/// 额外触发同样消耗 1 层（Q3-B）。
/// 2026-11-05 调整：去掉"本回合"限制，效果持续整场战斗。
/// 触发逻辑在 <see cref="XueMeiXiangPower.Trigger"/> 内实现，本类仅承载状态。
/// </summary>
[RegisterPower]
public sealed class XueMeiLieBianPower : ModPowerTemplate
{
    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    public override string? CustomIconPath => $"{Entry.ResPath}/images/powers/xue_mei_lie_bian.png";
}
