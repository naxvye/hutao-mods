using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models.Powers;
using HuTao;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace HuTao.Powers;

/// <summary>
/// 梅魂循环（能力「梅魂循环」的载体，挂在玩家身上的常驻 buff）：
/// 触发【血梅香】时，下回合回复 1 点能量（每战斗回合最多 1 次）。
/// 由 <see cref="XueMeiXiangPower.Trigger"/> 在每次触发后调用 <see cref="OnXueMeiXiangTriggered"/>。
/// </summary>
[RegisterPower]
public sealed class MeiHunXunHuanPower : ModPowerTemplate
{
    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    public override string? CustomIconPath => $"{Entry.ResPath}/images/powers/mei_hun_xun_huan.png";

    private bool _grantedThisRound;

    public override Task AfterSideTurnStart(CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        // 每个战斗回合（玩家回合开始时）重置一次判定窗口，
        // 使「每回合 1 次」覆盖玩家回合 + 该轮敌人回合内的全部血梅香触发。
        if (side == CombatSide.Player && participants.Contains(Owner))
        {
            _grantedThisRound = false;
        }
        return Task.CompletedTask;
    }

    /// <summary>血梅香触发回调：本回合首个触发给「下回合 +1 能量」。</summary>
    public async Task OnXueMeiXiangTriggered()
    {
        if (_grantedThisRound)
        {
            return;
        }
        _grantedThisRound = true;
        await PowerCmd.Apply<EnergyNextTurnPower>(new ThrowingPlayerChoiceContext(), Owner, 1, Owner, null);
    }
}
