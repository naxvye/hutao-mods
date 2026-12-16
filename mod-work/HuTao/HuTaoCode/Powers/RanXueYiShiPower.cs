using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using HuTao;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace HuTao.Powers;

/// <summary>
/// 燃血仪式（能力「燃血仪式」的效果载体）：每回合开始时（玩家侧）失去 N 点生命，
/// 获得 1 点力量和 M 点攻击力（获取量受「买一送一」加成，四舍五入）。
/// 失血走 HuTaoCmd.LoseHpFromCard 统一入口——触发幽幽成长（2026-12-05 用户确认），
/// 无保底保护（可扣死）；失血致死则本回合不再发放增益。
/// Amount：1（基础：失血 3 / 攻击力 1）/ 2（升级：失血 2 / 攻击力 2），力量恒 1 点（2026-12-13 调整：3/2 失血，不再降费）。
/// 叠加（2026-12-16 用户确认）：去掉 Instanced，多张合并为单图标（Counter 层数=打出张数），
/// 数值字段累加——每张基础 失血3/力量1/攻击力1、升级 失血2/力量1/攻击力2，回合开始按累计值一次性结算。
/// </summary>
[RegisterPower]
public sealed class RanXueYiShiPower : ModPowerTemplate
{
    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    // 合并叠加（2026-12-16）：不再 Instanced，多张共用一个实例（Counter 层数=张数）。
    public override string? CustomIconPath => $"{Entry.ResPath}/images/powers/ran_xue_yi_shi.png";

    /// <summary>每回合失血总量（各张累加：基础每张 3、升级每张 2，打出时确定）。</summary>
    public int TotalHpLoss { get; set; }

    /// <summary>每回合力量总量（每张 1，打出时经买一送一加成）。</summary>
    public int TotalStrength { get; set; }

    /// <summary>每回合攻击力总量（基础每张 1、升级每张 2，打出时经买一送一加成）。</summary>
    public int TotalAtkGain { get; set; }

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new HpLossVar(),
        new AtkGainVar(),
        new StrengthVar()
    ];

    public override async Task AfterSideTurnStart(CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        if (side != CombatSide.Player || !participants.Contains(Owner) || !Owner.IsAlive || Owner.Player == null)
        {
            return;
        }

        // 失血（各张累加值），触发幽幽成长（走统一入口）；无保底，可扣死。
        await HuTaoCmd.LoseHpFromCard(new ThrowingPlayerChoiceContext(), Owner.Player, TotalHpLoss, null, null);
        if (!Owner.IsAlive)
        {
            return;
        }

        // 力量与攻击力为打出时经「买一送一」加成后的累计值。
        if (TotalStrength > 0)
        {
            await PowerCmd.Apply<StrengthPower>(new ThrowingPlayerChoiceContext(), Owner, TotalStrength, Owner, null);
        }

        if (TotalAtkGain > 0)
        {
            await PowerCmd.Apply<HuTaoAtkPower>(new ThrowingPlayerChoiceContext(), Owner, TotalAtkGain, Owner, null);
        }
    }

    /// <summary>回合开始失血量（各张累加），tooltip 双路径求值（同梅焰余生 MaxHpGainVar 模式）。</summary>
    private sealed class HpLossVar : DynamicVar
    {
        public HpLossVar() : base("HpLoss", 3m)
        {
        }

        private decimal LiveValue => _owner is RanXueYiShiPower power ? power.TotalHpLoss : BaseValue;

        public override string ToString()
        {
            return ((int)LiveValue).ToString();
        }

        protected override decimal GetBaseValueForIConvertible()
        {
            return LiveValue;
        }
    }

    /// <summary>回合开始攻击力获取量（各张累加），tooltip 双路径求值。</summary>
    private sealed class AtkGainVar : DynamicVar
    {
        public AtkGainVar() : base("AtkGain", 1m)
        {
        }

        private decimal LiveValue => _owner is RanXueYiShiPower power ? power.TotalAtkGain : BaseValue;

        public override string ToString()
        {
            return ((int)LiveValue).ToString();
        }

        protected override decimal GetBaseValueForIConvertible()
        {
            return LiveValue;
        }
    }

    /// <summary>回合开始力量获取量（各张累加），tooltip 双路径求值。</summary>
    private sealed class StrengthVar : DynamicVar
    {
        public StrengthVar() : base("Strength", 1m)
        {
        }

        private decimal LiveValue => _owner is RanXueYiShiPower power ? power.TotalStrength : BaseValue;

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
