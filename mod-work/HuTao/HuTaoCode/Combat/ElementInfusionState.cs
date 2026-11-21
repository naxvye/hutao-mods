using MegaCrit.Sts2.Core.Entities.Creatures;
using HuTao.Powers;

namespace HuTao.Combat;

/// <summary>
/// 玩家武器附着状态（蝶引 = 火附着 / 水附魔 = 水附着）。
/// 覆盖规则为双向（用户确认）：后触发的覆盖先触发的——
/// 先蝶引（火）→ 后水附魔：水覆盖火；水附魔到期后蝶引仍在 → 火恢复；反向同理。
/// 实现：每次触发新附着时移除同来源旧条目并压栈；查询时自栈顶向下找第一个
/// 来源仍存活的条目。来源存活 = 对应 Power（蝶引 / 水附魔）仍存在，到期自动回落，无需事件驱动。
/// </summary>
public static class ElementInfusionState
{
    private enum InfusionSource
    {
        DieYin,
        ShuiFuMo,
    }

    private sealed record Entry(ElementType Element, InfusionSource Source);

    private static readonly List<Entry> Stack = new();

    /// <summary>战斗开始时清空（跨战斗隔离）。</summary>
    public static void Clear() => Stack.Clear();

    /// <summary>蝶引触发：武器火附着（复用现有蝶引图标，不新增）。</summary>
    public static void PushDieYin() => Push(ElementType.Pyro, InfusionSource.DieYin);

    /// <summary>水附魔触发：武器水附着。</summary>
    public static void PushShuiFuMo() => Push(ElementType.Hydro, InfusionSource.ShuiFuMo);

    /// <summary>当前生效的武器附着元素（无则返回 null）。</summary>
    public static ElementType? GetActive(Creature player)
    {
        for (int i = Stack.Count - 1; i >= 0; i--)
        {
            if (!IsSourceAlive(player, Stack[i].Source))
            {
                continue;
            }
            return Stack[i].Element;
        }
        return null;
    }

    private static void Push(ElementType element, InfusionSource source)
    {
        Stack.RemoveAll(e => e.Source == source);
        Stack.Add(new Entry(element, source));
    }

    private static bool IsSourceAlive(Creature player, InfusionSource source) => source switch
    {
        InfusionSource.DieYin => player.GetPower<DieYinPower>() != null,
        InfusionSource.ShuiFuMo => player.GetPower<ShuiFuMoPower>() != null,
        _ => false,
    };
}
