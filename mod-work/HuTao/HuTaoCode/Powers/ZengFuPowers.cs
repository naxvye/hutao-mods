using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace HuTao.Powers;

/// <summary>增幅倍率动态变量：实时显示 Power 当前倍率（2 / 2.5 / 3 / 4）。
/// 双路径求值（ToString + GetBaseValueForIConvertible），缺一会退化为 BaseValue（血梅香组已知坑）。</summary>
public sealed class ZengFuMultiplierVar : DynamicVar
{
    public ZengFuMultiplierVar(decimal baseValue) : base("Multiplier", baseValue)
    {
    }

    private decimal LiveValue => _owner is ZengFuMultiplierProvider provider ? provider.Multiplier : BaseValue;

    public override string ToString() => ZengFuMultiplierProvider.Format(LiveValue);

    protected override decimal GetBaseValueForIConvertible() => LiveValue;
}

/// <summary>增幅倍率提供者接口（供动态变量读取）。</summary>
public interface ZengFuMultiplierProvider
{
    decimal Multiplier { get; }

    static string Format(decimal value)
    {
        return value == Math.Floor(value) ? ((int)value).ToString() : value.ToString("0.#");
    }
}

/// <summary>
/// 蒸发增幅（玩家侧，本回合）：火属性伤害触发蒸发时倍率提升至 Multiplier（基础 2，升级 2.5）。
/// 同回合多张打出取最大值不叠加（口径 D3）——由 ElementCmd.GetBoostedMultiplier 取 Max 实现。
/// 实际倍率应用在 ElementCmd 结算反应时写入，本 Power 仅作为数值载体。
/// </summary>
[RegisterPower]
public sealed class ZhengFaZengFuPower : ModPowerTemplate, ZengFuMultiplierProvider
{
    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    public override string? CustomIconPath => $"{Entry.ResPath}/images/powers/zheng_fa_zeng_fu.png";

    /// <summary>蒸发倍率（由蒸发增幅卡在施加时按升级状态写入）。</summary>
    public decimal Multiplier { get; set; } = 2m;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new ZengFuMultiplierVar(2m)
    ];

    /// <summary>本回合生效：玩家回合结束时移除。</summary>
    public override async Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
    {
        if (side == CombatSide.Player && participants.Contains(Owner))
        {
            await PowerCmd.TickDownDuration(this);
        }
    }
}

/// <summary>
/// 融化增幅（玩家侧，本回合）：火属性伤害触发融化时倍率提升至 Multiplier（基础 3，升级 4）。
/// 同回合多张打出取最大值不叠加（口径 D3）。
/// </summary>
[RegisterPower]
public sealed class RongHuaZengFuPower : ModPowerTemplate, ZengFuMultiplierProvider
{
    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    public override string? CustomIconPath => $"{Entry.ResPath}/images/powers/rong_hua_zeng_fu.png";

    /// <summary>融化倍率（由融化增幅卡在施加时按升级状态写入）。</summary>
    public decimal Multiplier { get; set; } = 3m;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new ZengFuMultiplierVar(3m)
    ];

    /// <summary>本回合生效：玩家回合结束时移除。</summary>
    public override async Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
    {
        if (side == CombatSide.Player && participants.Contains(Owner))
        {
            await PowerCmd.TickDownDuration(this);
        }
    }
}
