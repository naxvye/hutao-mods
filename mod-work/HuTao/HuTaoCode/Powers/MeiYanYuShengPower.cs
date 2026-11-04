using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using HuTao;
using STS2RitsuLib.Combat.SecondaryResources;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace HuTao.Powers;

/// <summary>
/// 梅焰余生（技能「梅焰余生」的一次性效果载体，挂在玩家身上的临时 buff）：
/// 打出后生效一整个战斗回合窗口（含随后的敌人回合开始自动触发），
/// 若窗口内有敌人因【血梅香】伤害死亡，下一玩家回合开始时结算奖励；
/// 无论是否达成击杀，结算完即移除自身（技能效果不常驻能力栏）。
/// 击杀置位由 <see cref="XueMeiXiangPower.Trigger"/> 调用 <see cref="MarkKillThisRound"/>。
/// Amount：1（基础）/ 2（升级）——回复生命 = 2+2×Amount（4/6），回复能量 = Amount（1/2）。
/// </summary>
[RegisterPower]
public sealed class MeiYanYuShengPower : ModPowerTemplate
{
    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    public override string? CustomIconPath => $"{Entry.ResPath}/images/powers/mei_yan_yu_sheng.png";

    private bool _killThisRound;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new HealAmountVar(),
        new EnergyAmountVar()
    ];

    /// <summary>血梅香伤害击杀敌人时置位（由 XueMeiXiangPower.Trigger 调用）。</summary>
    public void MarkKillThisRound()
    {
        _killThisRound = true;
    }

    public override async Task AfterSideTurnStart(CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        if (side != CombatSide.Player || !participants.Contains(Owner))
        {
            return;
        }
        // 一次性技能效果：奖励窗口到下一玩家回合开始即结束，结算后无论成败都移除自身。
        if (_killThisRound)
        {
            _killThisRound = false;
            int heal = 2 + 2 * Amount;
            int energy = Amount;
            await CreatureCmd.Heal(Owner, heal);
            if (Owner.Player != null)
            {
                await PlayerCmd.GainEnergy(energy, Owner.Player);
                await SecondaryResourceCmd.Gain(Owner.Player, HuTaoSecondaryResources.ElementalEnergy.Id, 1, source: this);
                await CardPileCmd.Draw(new ThrowingPlayerChoiceContext(), 1, Owner.Player);
            }
        }
        await PowerCmd.Remove(this);
    }

    /// <summary>回复生命数（2+2×Amount → 4/6），tooltip 双路径求值（同血梅香 TotalDamageVar 模式）。</summary>
    private sealed class HealAmountVar : DynamicVar
    {
        public HealAmountVar() : base("HealAmount", 4m)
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

    /// <summary>回复能量数（Amount → 1/2），tooltip 双路径求值。</summary>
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
