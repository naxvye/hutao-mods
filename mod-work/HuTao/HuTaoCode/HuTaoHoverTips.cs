using System.Collections.Generic;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;

namespace HuTao;

/// <summary>
/// 自定义关键词的卡面悬停提示（static_hover_tips 表）。
/// 卡牌通过重写 ModCardTemplate.AdditionalHoverTips 引用本类的单例提示。
/// </summary>
public static class HuTaoHoverTips
{
    private static readonly Dictionary<string, HoverTip> Cache = new();

    /// <summary>攻击力（专属战斗属性）。</summary>
    public static HoverTip Atk => Get("HU_TAO_KEYWORD_ATK");

    /// <summary>血梅香（层数型 debuff）。</summary>
    public static HoverTip XueMei => Get("HU_TAO_KEYWORD_XUE_MEI");

    /// <summary>蝶引（特殊状态）。</summary>
    public static HoverTip DieYin => Get("HU_TAO_KEYWORD_DIE_YIN");

    /// <summary>元素能量（次级资源）。</summary>
    public static HoverTip ElementalEnergy => Get("HU_TAO_ELEMENTAL_ENERGY");

    private static HoverTip Get(string key)
    {
        if (!Cache.TryGetValue(key, out HoverTip tip))
        {
            tip = new HoverTip(
                new LocString("static_hover_tips", key + ".title"),
                new LocString("static_hover_tips", key + ".description"));
            Cache[key] = tip;
        }

        return tip;
    }
}
