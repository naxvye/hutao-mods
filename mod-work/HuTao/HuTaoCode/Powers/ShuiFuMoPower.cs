using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using HuTao.Combat;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace HuTao.Powers;

/// <summary>
/// 水附魔（玩家侧 buff，2/3 回合）：攻击附加水附着。
/// Amount = 剩余回合数（在玩家回合结束时递减，归零自动移除）。
/// 武器附着栈由 <see cref="ElementInfusionState"/> 管理：施加时压栈（后触发的覆盖先触发的），
/// 来源到期（本 Power 被移除）自动回落到先前的附着。
/// </summary>
[RegisterPower]
public sealed class ShuiFuMoPower : ModPowerTemplate
{
    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    public override string? CustomIconPath => $"{Entry.ResPath}/images/powers/shui_fu_mo.png";

    // tooltip 附带水元素关键词解释弹窗
    protected override IEnumerable<IHoverTip> AdditionalHoverTips => [HuTaoHoverTips.Hydro];

    /// <summary>施加（含重新注册实例）时压入武器附着栈（双向覆盖）。</summary>
    public override Task AfterApplied(Creature? applier, CardModel? cardSource)
    {
        ElementInfusionState.PushShuiFuMo();
        return Task.CompletedTask;
    }

    /// <summary>玩家回合结束时递减剩余回合。</summary>
    public override async Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
    {
        if (side == CombatSide.Player && participants.Contains(Owner))
        {
            await PowerCmd.TickDownDuration(this);
        }
    }
}
