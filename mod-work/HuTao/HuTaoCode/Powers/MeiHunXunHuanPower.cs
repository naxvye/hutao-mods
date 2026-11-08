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
/// 梅魂循环（能力「梅魂循环」的载体，挂在玩家身上的常驻 buff，可叠加）：
/// 触发【血梅香】时，下回合回复能量（每战斗回合最多结算 1 次，每层回复 1 点）。
/// 由 <see cref="XueMeiXiangPower.Trigger"/> 在每次触发后调用 <see cref="OnXueMeiXiangTriggered"/>。
/// </summary>
[RegisterPower]
public sealed class MeiHunXunHuanPower : ModPowerTemplate
{
    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    // 单实例叠加：打出多张时层数 +1，而不是生成多个独立实例。
    public override PowerInstanceType InstanceType => PowerInstanceType.None;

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

    /// <summary>血梅香触发回调：本回合首个触发给「下回合 +Amount 能量」（每层 1 点）。</summary>
    public async Task OnXueMeiXiangTriggered()
    {
        if (_grantedThisRound || Amount <= 0)
        {
            return;
        }
        _grantedThisRound = true;
        await PowerCmd.Apply<EnergyNextTurnPower>(new ThrowingPlayerChoiceContext(), Owner, Amount, Owner, null);
    }
}
