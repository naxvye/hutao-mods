using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace HuTao.Powers;

/// <summary>
/// 转世（能力「转世」的载体，挂在玩家身上的可见 buff）：
/// 每回合玩家首次造成伤害时，额外获得 等量×层数 格挡（伤害照常生效）。
/// 可叠加（2026-11-30 用户确认）：层数为倍数，首次伤害一次性按全部层数转化——
/// 两层转世 → 首次 7 点伤害获得 14 点格挡，而非分两次各转一层。
/// 仅统计玩家自己造成的伤害（dealer == Owner），血梅香反弹、幽幽相关等不计；
/// 对自己（target == Owner）的伤害不计入"首次造成伤害"（2026-12-13 用户确认，如腐化附魔自伤）。
/// </summary>
[RegisterPower]
public sealed class RebirthPower : ModPowerTemplate
{
    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    // buff 图标：images/powers/zhuan_shi.png（当前为占位图，待替换正式美术资源）。
    public override string? CustomIconPath => $"{Entry.ResPath}/images/powers/zhuan_shi.png";

    private bool _usedThisTurn;

    public override Task AfterSideTurnStart(CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        if (side == CombatSide.Player && participants.Contains(Owner))
        {
            _usedThisTurn = false;
        }
        return Task.CompletedTask;
    }

    public override async Task AfterDamageGiven(PlayerChoiceContext choiceContext, Creature? dealer, DamageResult results, ValueProp props, Creature target, CardModel? cardSource)
    {
        if (_usedThisTurn || dealer == null || dealer != Owner || target == Owner)
        {
            return;
        }
        int totalDamage = results.TotalDamage;
        if (totalDamage <= 0)
        {
            return;
        }
        _usedThisTurn = true;
        await CreatureCmd.GainBlock(Owner, totalDamage * Amount, ValueProp.Move, null);
    }
}
