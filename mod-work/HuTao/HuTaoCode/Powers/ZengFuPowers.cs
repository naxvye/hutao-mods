using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace HuTao.Powers;

/// <summary>增幅倍率提升量动态变量：实时显示 Power 当前累计提升量（如 +0.5 / +1 / +1.5）。
/// 双路径求值（ToString + GetBaseValueForIConvertible），缺一会退化为 BaseValue（血梅香组已知坑）。</summary>
public sealed class ZengFuMultiplierVar : DynamicVar
{
    public ZengFuMultiplierVar(decimal baseValue) : base("Multiplier", baseValue)
    {
    }

    private decimal LiveValue => _owner is ZengFuMultiplierProvider provider ? provider.Bonus : BaseValue;

    public override string ToString() => ZengFuMultiplierProvider.Format(LiveValue);

    protected override decimal GetBaseValueForIConvertible() => LiveValue;
}

/// <summary>增幅倍率提供者接口（供动态变量读取）。</summary>
public interface ZengFuMultiplierProvider
{
    /// <summary>当前累计的倍率提升量（在基础倍率之上做加法，可叠加）。</summary>
    decimal Bonus { get; }

    static string Format(decimal value)
    {
        return value == Math.Floor(value) ? ((int)value).ToString() : value.ToString("0.#");
    }
}

/// <summary>
/// 卡面用增幅提升量变量：支持小数显示（官方 DynamicVar.ToString() 返回 IntValue 会把 0.5 截断成 0）。
/// 用于增幅卡卡面的 {Multiplier}（显示本卡的提升量，如 0.5 / 1）。
/// </summary>
public sealed class ZengFuCardVar : DynamicVar
{
    public ZengFuCardVar(decimal baseValue) : base("Multiplier", baseValue)
    {
    }

    public override string ToString() => ZengFuMultiplierProvider.Format(BaseValue);
}

/// <summary>
/// 蒸发增幅（玩家侧，本回合）：蒸发反应倍率增加 Bonus（基础 +0.5，升级 +1）。
/// 不限方向、可叠加（2026-11-25 用户确认）：每张按自身提升量累加（+0.5→+1→+1.5→…），
/// 由 ElementCmd.GetBoostedMultiplier 以"基础倍率 + 累计提升量"结算。
/// 实际倍率应用在 ElementCmd 结算反应时写入，本 Power 仅作为数值载体。
/// </summary>
[RegisterPower]
public sealed class ZhengFaZengFuPower : ModPowerTemplate, ZengFuMultiplierProvider
{
    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    public override string? CustomIconPath => $"{Entry.ResPath}/images/powers/zheng_fa_zeng_fu.png";

    /// <summary>蒸发倍率提升量累计值（初始 0，由蒸发增幅卡打出时累加本卡提升量）。</summary>
    public decimal Bonus { get; set; } = 0m;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new ZengFuMultiplierVar(2m)
    ];

    /// <summary>本回合生效：玩家回合结束时移除整个 Power（叠加后 Counter 有多层，不能用 TickDownDuration，否则会持续多回合）。</summary>
    public override async Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
    {
        if (side == CombatSide.Player && participants.Contains(Owner))
        {
            await PowerCmd.Remove(this);
        }
    }
}

/// <summary>
/// 融化增幅（玩家侧，本回合）：融化反应倍率增加 Bonus（基础 +1，升级 +1.5）。
/// 不限方向、可叠加（2026-11-25 用户确认）：每张按自身提升量累加（+1→+2→+3→…）。
/// </summary>
[RegisterPower]
public sealed class RongHuaZengFuPower : ModPowerTemplate, ZengFuMultiplierProvider
{
    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    public override string? CustomIconPath => $"{Entry.ResPath}/images/powers/rong_hua_zeng_fu.png";

    /// <summary>融化倍率提升量累计值（初始 0，由融化增幅卡打出时累加本卡提升量）。</summary>
    public decimal Bonus { get; set; } = 0m;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new ZengFuMultiplierVar(3m)
    ];

    /// <summary>本回合生效：玩家回合结束时移除整个 Power（叠加后 Counter 有多层，不能用 TickDownDuration，否则会持续多回合）。</summary>
    public override async Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
    {
        if (side == CombatSide.Player && participants.Contains(Owner))
        {
            await PowerCmd.Remove(this);
        }
    }
}
