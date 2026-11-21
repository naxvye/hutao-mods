using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models;
using HuTao.Powers;

namespace HuTao.Combat;

/// <summary>
/// 元素类型。火/水/雷/冰/草可附着在敌人身上（以 Power 层数显示）；
/// 岩/风不附着，仅作为后手触发结晶/扩散。
/// </summary>
public enum ElementType
{
    None,
    Pyro,
    Hydro,
    Electro,
    Cryo,
    Geo,
    Anemo,
    Dendro,
}

public static class ElementTypes
{
    /// <summary>可附着元素的共存反应优先级：火 &gt; 水 &gt; 雷 &gt; 冰 &gt; 草（用户确认口径）。</summary>
    public static readonly ElementType[] AttachablePriority =
    [
        ElementType.Pyro,
        ElementType.Hydro,
        ElementType.Electro,
        ElementType.Cryo,
        ElementType.Dendro,
    ];

    public static bool IsAttachable(this ElementType element) =>
        element is ElementType.Pyro or ElementType.Hydro or ElementType.Electro
            or ElementType.Cryo or ElementType.Dendro;

    /// <summary>读取目标身上某元素的附着层数（未附着返回 0）。</summary>
    public static int GetAttachAmount(this Creature creature, ElementType element) =>
        GetAttachPower(creature, element)?.Amount ?? 0;

    /// <summary>读取目标身上某元素的附着 Power（未附着返回 null）。</summary>
    public static PowerModel? GetAttachPower(this Creature creature, ElementType element) => element switch
    {
        ElementType.Pyro => creature.GetPower<PyroPower>(),
        ElementType.Hydro => creature.GetPower<HydroPower>(),
        ElementType.Electro => creature.GetPower<ElectroPower>(),
        ElementType.Cryo => creature.GetPower<CryoPower>(),
        ElementType.Dendro => creature.GetPower<DendroPower>(),
        _ => null,
    };
}
