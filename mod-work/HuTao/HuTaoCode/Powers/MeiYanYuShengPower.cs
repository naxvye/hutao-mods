using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Rooms;
using HuTao;
using STS2RitsuLib.Combat.SecondaryResources;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace HuTao.Powers;

/// <summary>
/// 梅焰余生（技能「梅焰余生」的一次性效果载体，挂在玩家身上的临时 buff）：
/// 打出后生效一个战斗回合窗口（含随后的敌人回合开始自动触发），
/// 窗口内有敌人因【血梅香】伤害死亡时结算奖励：
/// 获得 {MaxHpGain} 点生命上限（跨战斗持久）、下一回合 +{EnergyAmount} 能量
/// （官方 <see cref="EnergyNextTurnPower"/>，经 AfterEnergyReset 钩子发放，不受回合开始能量重置影响）、
/// 1 点元素能量并抽 1 张牌。
/// 2026-11-05 调整：最后一击（战斗即将结束）时后续命令会被回合结束流程取消，实测奖励丢失——
/// 改为只置标记（纯字段写入，不可被取消），在 <see cref="AfterCombatEnd"/> 战斗结束钩子内补发生命上限与元素能量
/// （下回合能量与抽牌在战斗结束时无意义，省略）。
/// 窗口结束后（下一玩家回合开始）移除自身，技能效果不常驻能力栏。
/// 击杀回调由 <see cref="XueMeiXiangPower.Trigger"/> 调用 <see cref="OnXueMeiXiangKill"/>。
/// Amount：1（基础）/ 2（升级）——生命上限 = 2+2×Amount（4/6），能量 = Amount（1/2）。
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
        new MaxHpGainVar(),
        new EnergyAmountVar()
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
        int maxHpGain = 2 + 2 * Amount;
        await CreatureCmd.GainMaxHp(Owner, maxHpGain);
        if (Owner.Player == null)
        {
            return;
        }
        await SecondaryResourceCmd.Gain(Owner.Player, HuTaoSecondaryResources.ElementalEnergy.Id, 1, source: this);
        await PowerCmd.Apply<EnergyNextTurnPower>(new ThrowingPlayerChoiceContext(), Owner, Amount, Owner, null);
        // 抽牌可能触发洗牌，洗牌会唤起原版策略（Stratagem）等需要打开选牌 UI 的钩子。
        // 敌人回合内（血梅香在敌方回合开始时跳伤击杀）无法打开玩家选牌 UI，
        // ThrowingPlayerChoiceContext 会抛 NotImplementedException 导致回合循环死亡、战斗卡死
        // （2026-11-07 实测：血梅香连杀两怪后卡死，堆栈为 StratagemPower.AfterShuffle →
        // ThrowingPlayerChoiceContext.SignalPlayerChoiceBegun）。因此非玩家回合改为挂
        // DrawCardsNextTurnPower 延迟到下回合开始抽。
        if (Owner.CombatState?.CurrentSide == CombatSide.Player)
        {
            await CardPileCmd.Draw(new ThrowingPlayerChoiceContext(), 1, Owner.Player);
        }
        else
        {
            await PowerCmd.Apply<DrawCardsNextTurnPower>(new ThrowingPlayerChoiceContext(), Owner, 1, Owner, null);
        }
    }

    /// <summary>
    /// 最后一击结束战斗的补发结算：生命上限（跨战斗持久）与元素能量。下回合能量与抽牌在战斗结束时无意义。
    /// </summary>
    public override async Task AfterCombatEnd(CombatRoom room)
    {
        if (!_pendingLastKillReward)
        {
            return;
        }
        _pendingLastKillReward = false;
        await CreatureCmd.GainMaxHp(Owner, 2 + 2 * Amount);
        if (Owner.Player != null)
        {
            await SecondaryResourceCmd.Gain(Owner.Player, HuTaoSecondaryResources.ElementalEnergy.Id, 1, source: this);
        }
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

    /// <summary>生命上限获取量（2+2×Amount → 4/6），tooltip 双路径求值（同血梅香 TotalDamageVar 模式）。</summary>
    private sealed class MaxHpGainVar : DynamicVar
    {
        public MaxHpGainVar() : base("MaxHpGain", 4m)
        {
        }

        private decimal LiveValue => _owner is MeiYanYuShengPower power ? 2 + 2 * power.Amount : BaseValue;

        public override string ToString()
        {
            return ((int)LiveValue).ToString();
        }

        protected override decimal GetBaseValueForIConvertible()
        {
            return LiveValue;
        }
    }

    /// <summary>下一回合能量数（Amount → 1/2），tooltip 双路径求值。</summary>
    private sealed class EnergyAmountVar : DynamicVar
    {
        public EnergyAmountVar() : base("EnergyAmount", 1m)
        {
        }

        private decimal LiveValue => _owner is MeiYanYuShengPower power ? power.Amount : BaseValue;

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
