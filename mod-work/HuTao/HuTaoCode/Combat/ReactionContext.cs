using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;

namespace HuTao.Combat;

/// <summary>
/// 元素反应倍率上下文：记录"本次附加为某目标记录的伤害倍率"。
/// - 卡牌攻击管线：倍率绑定 cardPlay（BeforeAttack 附加时记录，宿主 ModifyDamageMultiplicative 校验匹配后应用，
///   AfterAttack 清理）——超载/燃烧等固定伤害不传 cardPlay，校验失败不会误吃倍率（口径 D6）；
/// - 血梅香等自行结算的固定伤害：以 null 为作用域记录，触发方读取后立即移除（<see cref="Take"/>）。
/// 固定反应伤害（超载 8 点/燃烧）结算期间通过 <see cref="Suppress"/> 抑制倍率查询，避免误吃 null 作用域倍率。
/// </summary>
public static class ReactionContext
{
    private sealed class Entry
    {
        public decimal Multiplier;
        public CardPlay? Scope;
    }

    private static readonly Dictionary<Creature, Entry> Map = new();
    private static int _suppressDepth;

    public static bool IsSuppressed => _suppressDepth > 0;

    /// <summary>清空全部上下文（战斗开始 / 每次攻击入口防御性清空 / AfterAttack 常规清理）。</summary>
    public static void Clear() => Map.Clear();

    /// <summary>为目标记录倍率。同一目标首次记录生效（口径 D1：倍率每次伤害实例只应用一次）。</summary>
    public static void Record(Creature target, decimal multiplier, CardPlay? scope)
    {
        if (multiplier <= 1m || Map.ContainsKey(target))
        {
            return;
        }
        Map[target] = new Entry { Multiplier = multiplier, Scope = scope };
    }

    /// <summary>读取并移除目标倍率（血梅香等自行结算伤害的场景）。作用域不匹配视为无倍率。</summary>
    public static decimal Take(Creature target, CardPlay? scope)
    {
        if (!Map.Remove(target, out Entry? entry) || entry.Scope != scope)
        {
            return 1m;
        }
        return entry.Multiplier;
    }

    /// <summary>读取目标倍率（不移除，供 ModifyDamage 管线逐 hit 使用）。作用域不匹配视为无倍率。</summary>
    public static decimal Peek(Creature target, CardPlay? scope)
    {
        if (!Map.TryGetValue(target, out Entry? entry) || entry.Scope != scope)
        {
            return 1m;
        }
        return entry.Multiplier;
    }

    /// <summary>抑制倍率查询（超载/燃烧等固定伤害结算期间），返回值 Dispose 后恢复。</summary>
    public static IDisposable Suppress() => new SuppressionToken();

    private sealed class SuppressionToken : IDisposable
    {
        public SuppressionToken() => _suppressDepth++;

        public void Dispose() => _suppressDepth--;
    }
}
