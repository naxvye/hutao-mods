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
/// 血梅渗透（技能「血梅渗透」的载体，挂在玩家身上的临时 buff）：
/// 本战斗回合内【血梅香】伤害提高 Amount 点（Q6-B：「本回合」指战斗回合，
/// 同时覆盖玩家回合的手动引爆与该轮敌人回合开始的自动触发）。
/// 下一玩家回合开始时移除。Amount：1（基础）/ 2（升级）。
/// </summary>
[RegisterPower]
public sealed class XueMeiShenTouPower : ModPowerTemplate
{
    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    public override string? CustomIconPath => $"{Entry.ResPath}/images/powers/xue_mei_shen_tou.png";

    public override async Task AfterSideTurnStart(CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        if (side == CombatSide.Player && participants.Contains(Owner))
        {
            await PowerCmd.Remove(this);
        }
    }
}
