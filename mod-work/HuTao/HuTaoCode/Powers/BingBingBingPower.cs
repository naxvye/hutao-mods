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
/// 冰冰冰 buff（玩家侧，3 回合）：每次攻击后，对被攻击的敌人各施加 2 层冰元素。
/// 触发逻辑由 <see cref="ElementSystemHostPower"/>（战斗钩子宿主）的 AfterAttack 实现。
/// Amount = 剩余回合数（在玩家回合结束时递减，归零自动移除）。
/// </summary>
[RegisterPower]
public sealed class BingBingBingPower : ModPowerTemplate
{
    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    public override string? CustomIconPath => $"{Entry.ResPath}/images/powers/bing_bing_bing.png";

    // tooltip 附带冰元素关键词解释弹窗
    protected override IEnumerable<IHoverTip> AdditionalHoverTips => [HuTaoHoverTips.Cryo];

    /// <summary>玩家回合结束时递减剩余回合。</summary>
    public override async Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
    {
        if (side == CombatSide.Player && participants.Contains(Owner))
        {
            await PowerCmd.TickDownDuration(this);
        }
    }
}
