using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace HuTao.Powers;

/// <summary>
/// 蝶引（玩家侧状态）。
/// Amount = 剩余回合数（在玩家回合结束时递减，归零自动移除）。
/// - 期间玩家的攻击牌按卡牌文本获得攻击力加成与火附着
///   （火附着由 <see cref="HuTao.Combat.ElementInfusionState"/> 武器附着栈管理，蝶引来生打出时压栈）。
/// - 移除时机分两类：
///   1) 玩家回合结束时自然到期：清除全部攻击力（蝶引 = 临时增益窗口）；
///   2) 战斗中重新打出蝶引来生刷新：保留攻击力，但蝶引自身份额以新快照替换（不叠加），直至自然到期统一清除。
/// </summary>
[RegisterPower]
public sealed class DieYinPower : ModPowerTemplate
{
    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    public override string? CustomIconPath => $"{Entry.ResPath}/images/powers/die_yin.png";

    // tooltip 附带火元素关键词解释弹窗（蝶引期间攻击附加火元素）
    protected override IEnumerable<IHoverTip> AdditionalHoverTips => [HuTaoHoverTips.Pyro];

    /// <summary>重新施放蝶引来生刷新蝶引时置位，使本次移除不清空攻击力。</summary>
    public bool SuppressAtkClearOnRemoval { get; set; }

    /// <summary>本次蝶引自身贡献的攻击力份额（重复施放时用于替换而非叠加）。</summary>
    public decimal GrantedAtk { get; set; }

    /// <summary>
    /// 玩家回合结束时递减剩余回合（与原版 Vulnerable 的持续时间惯例一致：施加当回合即计入）。
    /// </summary>
    public override async Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
    {
        if (side == CombatSide.Player && participants.Contains(Owner))
        {
            await PowerCmd.TickDownDuration(this);
        }
    }

    public override async Task AfterRemoved(Creature oldOwner)
    {
        // 战斗结束时的正常清除不做任何事；重新施放刷新（SuppressAtkClearOnRemoval）时保留攻击力。
        if (!CombatManager.Instance.IsInProgress || SuppressAtkClearOnRemoval)
        {
            return;
        }

        // 玩家回合结束时自然到期：清除全部攻击力（含蝶引期间通过其他卡牌获得的）。
        HuTaoAtkPower? atkPower = oldOwner.GetPower<HuTaoAtkPower>();
        if (atkPower != null && atkPower.Amount > 0)
        {
            await PowerCmd.Remove(atkPower);
        }
    }
}
