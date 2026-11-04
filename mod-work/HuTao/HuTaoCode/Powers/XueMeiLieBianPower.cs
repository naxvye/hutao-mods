using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using HuTao;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace HuTao.Powers;

/// <summary>
/// 血梅裂变（技能「血梅裂变」的载体，挂在玩家身上的临时 buff）：
/// 本战斗回合内【血梅香】每次触发时额外触发一次（额外触发同样消耗 1 层，Q3-B）。
/// 触发逻辑在 <see cref="XueMeiXiangPower.Trigger"/> 内实现，本类仅承载状态与到期清理。
/// 下一玩家回合开始时移除。
/// </summary>
[RegisterPower]
public sealed class XueMeiLieBianPower : ModPowerTemplate
{
    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    public override string? CustomIconPath => $"{Entry.ResPath}/images/powers/xue_mei_lie_bian.png";

    public override async Task AfterSideTurnStart(CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        if (side == CombatSide.Player && participants.Contains(Owner))
        {
            await PowerCmd.Remove(this);
        }
    }
}
