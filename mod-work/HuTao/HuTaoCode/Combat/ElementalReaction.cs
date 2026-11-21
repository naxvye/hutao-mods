namespace HuTao.Combat;

/// <summary>元素反应类型。</summary>
public enum ElementalReactionType
{
    /// <summary>暂不反应。</summary>
    None,
    /// <summary>共存（如火草燃烧共存，附加时不消耗、不结算，燃烧在敌人回合末结算）。</summary>
    Coexist,
    /// <summary>蒸发（火×水）。</summary>
    Vaporize,
    /// <summary>融化（火×冰）。</summary>
    Melt,
    /// <summary>超载（火×雷）。</summary>
    Overload,
    /// <summary>冻结（水×冰）。</summary>
    Frozen,
    /// <summary>结晶（岩附加）。</summary>
    Crystallize,
    /// <summary>扩散（风附加）。</summary>
    Swirl,
}

/// <summary>
/// 元素反应表（数据来源：卡牌技能数据表.xlsx 反应矩阵，行 = 敌人身上已有元素，列 = 将要附加的元素）。
/// 反应术语：蒸发/融化（倍率反应）、超载/冻结/结晶/扩散（效果反应）、燃烧（火草共存，回合末结算）。
/// </summary>
public static class ElementalReactionTable
{
    /// <summary>查询反应：attached = 敌人身上已有元素，applied = 将要附加的元素。</summary>
    public static ElementalReactionType Get(ElementType attached, ElementType applied) => (attached, applied) switch
    {
        (ElementType.Pyro, ElementType.Hydro) or (ElementType.Hydro, ElementType.Pyro) => ElementalReactionType.Vaporize,
        (ElementType.Pyro, ElementType.Cryo) or (ElementType.Cryo, ElementType.Pyro) => ElementalReactionType.Melt,
        (ElementType.Pyro, ElementType.Electro) or (ElementType.Electro, ElementType.Pyro) => ElementalReactionType.Overload,
        (ElementType.Hydro, ElementType.Cryo) or (ElementType.Cryo, ElementType.Hydro) => ElementalReactionType.Frozen,
        (ElementType.Pyro or ElementType.Hydro or ElementType.Electro or ElementType.Cryo, ElementType.Geo) => ElementalReactionType.Crystallize,
        (ElementType.Pyro or ElementType.Hydro or ElementType.Electro or ElementType.Cryo, ElementType.Anemo) => ElementalReactionType.Swirl,
        (ElementType.Pyro, ElementType.Dendro) or (ElementType.Dendro, ElementType.Pyro) => ElementalReactionType.Coexist,
        _ => ElementalReactionType.None,
    };

    /// <summary>
    /// 基础倍率（仅蒸发/融化按方向区分；其他反应返回 1）。
    /// 水打火（身上火，附加水）2 倍；火打水（身上水，附加火）1.5 倍；
    /// 火打冰（身上冰，附加火）2 倍；冰打火（身上火，附加冰）1.5 倍。
    /// </summary>
    public static decimal GetBaseMultiplier(ElementType attached, ElementType applied) => (attached, applied) switch
    {
        (ElementType.Pyro, ElementType.Hydro) => 2m,
        (ElementType.Hydro, ElementType.Pyro) => 1.5m,
        (ElementType.Cryo, ElementType.Pyro) => 2m,
        (ElementType.Pyro, ElementType.Cryo) => 1.5m,
        _ => 1m,
    };

    /// <summary>每个反应单位消耗的附着层数（2 倍方向消耗 2 层附着；冻结各耗 2 层；其余 1:1）。</summary>
    public static int GetAttachedCost(ElementalReactionType reaction, ElementType attached) => (reaction, attached) switch
    {
        (ElementalReactionType.Vaporize, ElementType.Pyro) => 2,   // 水打火：耗 1 水 + 2 火
        (ElementalReactionType.Melt, ElementType.Cryo) => 2,       // 火打冰：耗 1 火 + 2 冰
        (ElementalReactionType.Frozen, _) => 2,                    // 冻结：各耗 2 层
        _ => 1,
    };

    /// <summary>每个反应单位消耗的附加层数（冻结各耗 2 层，其余每单位消耗 1 层附加）。</summary>
    public static int GetAppliedCost(ElementalReactionType reaction) => reaction switch
    {
        ElementalReactionType.Frozen => 2,
        _ => 1,
    };
}
