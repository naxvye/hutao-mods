using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace HuTao.Powers;

/// <summary>
/// 雨帘剑（玩家侧 buff，3/4 回合）。
/// Amount = 剩余回合数（在玩家回合结束时递减，归零自动移除）。
/// 期间每回合首次攻击后，对被攻击的敌人各施加 2 层水元素——
/// 触发逻辑由 <see cref="ElementSystemHostPower"/>（战斗钩子宿主）的 AfterAttack 实现（含"每回合首次"标志）。
/// </summary>
[RegisterPower]
public sealed class YuLianJianPower : ModPowerTemplate
{
    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    public override string? CustomIconPath => $"{Entry.ResPath}/images/powers/yu_lian_jian.png";

    // buff 悬停本身已显示 Power 描述，不再重复挂雨帘剑关键词弹窗（否则出现两条相同解释）；
    // 仅附带水元素关键词解释弹窗。
    protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
        [HuTaoHoverTips.Hydro];

    /// <summary>玩家回合结束时递减剩余回合（施加当回合即计入，与蝶引持续时间惯例一致）。</summary>
    public override async Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
    {
        if (side == CombatSide.Player && participants.Contains(Owner))
        {
            await PowerCmd.TickDownDuration(this);
        }
    }
}
