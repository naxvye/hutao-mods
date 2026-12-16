using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Rooms;
using HuTao;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace HuTao.Powers;

/// <summary>
/// 梅焰余生（技能「梅焰余生」的一次性效果载体，挂在玩家身上的临时 buff）：
/// 打出后生效一个战斗回合窗口（含随后的敌人回合开始自动触发），
/// 窗口内[gold]血梅香[/gold]造成斩杀（击杀敌人）时结算奖励：永久获得 {MaxHpGain} 点生命上限。
/// （2026-12-13 全量改版：删除能量/元素能量/抽牌奖励，只保留生命上限。）
/// 2026-11-05 调整：最后一击（战斗即将结束）时后续命令会被回合结束流程取消，实测奖励丢失——
/// 改为只置标记（纯字段写入，不可被取消），在 <see cref="AfterCombatEnd"/> 战斗结束钩子内补发生命上限。
/// 窗口结束后（下一玩家回合开始）移除自身，技能效果不常驻能力栏。
/// 击杀回调由 <see cref="XueMeiXiangPower.Trigger"/> 调用 <see cref="OnXueMeiXiangKill"/>。
/// Amount：1（基础：生命上限 6）/ 2（升级：10）。
/// 可叠加（2026-11-07）：Instanced 模式，每次打出生成独立实例、各发一份奖励；
/// 叠加只增加奖励份数，不会把层数顶成升级数值。
/// </summary>
[RegisterPower]
public sealed class MeiYanYuShengPower : ModPowerTemplate
{
    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    // 独立实例叠加：每次打出生成一个新实例（Amount 1/2），奖励按实例各结算一份。
    public override PowerInstanceType InstanceType => PowerInstanceType.Instanced;

    public override string? CustomIconPath => $"{Entry.ResPath}/images/powers/mei_yan_yu_sheng.png";

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new MaxHpGainVar()
    ];

    /// <summary>最后一击待结算标记：战斗即将结束时命令会被取消，仅置标记，战斗结束钩子内补发。</summary>
    private bool _pendingLastKillReward;

    /// <summary>由 <see cref="XueMeiXiangPower.Trigger"/> 在"击杀的是最后一只敌人"时调用（纯置位，无命令，不可被取消）。</summary>
    internal void MarkPendingLastKillReward()
    {
        _pendingLastKillReward = true;
    }

    /// <summary>
    /// 血梅香伤害击杀敌人且战斗仍继续时立即结算奖励（由 <see cref="XueMeiXiangPower.Trigger"/> 调用）。
    /// </summary>
    public async Task OnXueMeiXiangKill()
    {
        int maxHpGain = Amount >= 2 ? 10 : 6;
        await CreatureCmd.GainMaxHp(Owner, maxHpGain);
    }

    /// <summary>
    /// 最后一击结束战斗的补发结算：永久生命上限（跨战斗持久）。
    /// </summary>
    public override async Task AfterCombatEnd(CombatRoom room)
    {
        if (!_pendingLastKillReward)
        {
            return;
        }
        _pendingLastKillReward = false;
        await CreatureCmd.GainMaxHp(Owner, Amount >= 2 ? 10 : 6);
        // 保险清理：确保 Power 不残留到下一场战斗（击杀结束战斗时窗口移除钩子不会触发）。
        if (Owner.GetPower<MeiYanYuShengPower>() != null)
        {
            await PowerCmd.Remove(this);
        }
    }

    public override Task AfterSideTurnStart(CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        // 一次性技能效果：奖励窗口到下一玩家回合开始即结束，移除自身（奖励已在击杀时即时发放）。
        if (side == CombatSide.Player && participants.Contains(Owner))
        {
            return PowerCmd.Remove(this);
        }
        return Task.CompletedTask;
    }

    /// <summary>生命上限获取量（Amount → 6/10，2026-12-13 改版），tooltip 双路径求值（同血梅香 TotalDamageVar 模式）。</summary>
    private sealed class MaxHpGainVar : DynamicVar
    {
        public MaxHpGainVar() : base("MaxHpGain", 6m)
        {
        }

        private decimal LiveValue => _owner is MeiYanYuShengPower power ? (power.Amount >= 2 ? 10m : 6m) : BaseValue;

        public override string ToString()
        {
            return ((int)LiveValue).ToString();
        }

        protected override decimal GetBaseValueForIConvertible()
        {
            return LiveValue;
        }
    }
}
