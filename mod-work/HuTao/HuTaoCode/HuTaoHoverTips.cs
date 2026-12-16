using System.Collections.Generic;
using Godot;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;

namespace HuTao;

/// <summary>
/// 自定义关键词的卡面悬停提示（static_hover_tips 表）。
/// 卡牌通过重写 ModCardTemplate.AdditionalHoverTips 引用本类的单例提示。
/// 有对应 buff 图标的关键词会在弹窗中显示图标（与 buff 栏悬停框一致）。
/// </summary>
public static class HuTaoHoverTips
{
    private static readonly Dictionary<string, HoverTip> Cache = new();

    /// <summary>攻击力（专属战斗属性）。</summary>
    public static HoverTip Atk => Get("HU_TAO_KEYWORD_ATK", "images/powers/elemental_icon.png");

    /// <summary>血梅香（层数型 debuff）。</summary>
    public static HoverTip XueMei => Get("HU_TAO_KEYWORD_XUE_MEI", "images/powers/xue_mei_xiang.png");

    /// <summary>斩杀（造成击杀伤害，无图标）。</summary>
    public static HoverTip ZhanSha => Get("HU_TAO_KEYWORD_ZHAN_SHA");

    /// <summary>蝶引（特殊状态）。</summary>
    public static HoverTip DieYin => Get("HU_TAO_KEYWORD_DIE_YIN", "images/powers/die_yin.png");

    /// <summary>元素能量（次级资源）。</summary>
    public static HoverTip ElementalEnergy => Get("HU_TAO_ELEMENTAL_ENERGY");

    // ---- 元素（反应组） ----

    /// <summary>火元素（可附着）。</summary>
    public static HoverTip Pyro => Get("HU_TAO_KEYWORD_PYRO", "images/powers/pyro_element.png");

    /// <summary>水元素（可附着）。</summary>
    public static HoverTip Hydro => Get("HU_TAO_KEYWORD_HYDRO", "images/powers/hydro_element.png");

    /// <summary>雷元素（可附着）。</summary>
    public static HoverTip Electro => Get("HU_TAO_KEYWORD_ELECTRO", "images/powers/electro_element.png");

    /// <summary>冰元素（可附着）。</summary>
    public static HoverTip Cryo => Get("HU_TAO_KEYWORD_CRYO", "images/powers/cryo_element.png");

    /// <summary>草元素（可附着）。</summary>
    public static HoverTip Dendro => Get("HU_TAO_KEYWORD_DENDRO", "images/powers/dendro_element.png");

    /// <summary>岩元素（不附着，仅后手触发结晶）。</summary>
    public static HoverTip Geo => Get("HU_TAO_KEYWORD_GEO", "images/powers/geo_element.png");

    /// <summary>风元素（不附着，仅后手触发扩散）。</summary>
    public static HoverTip Anemo => Get("HU_TAO_KEYWORD_ANEMO", "images/powers/anemo_element.png");

    /// <summary>雨帘剑（玩家侧 buff）。</summary>
    public static HoverTip YuLianJian => Get("HU_TAO_KEYWORD_YU_LIAN_JIAN", "images/powers/yu_lian_jian.png");

    // ---- 倍率反应（增幅卡卡面引用） ----

    /// <summary>蒸发（火×水）。</summary>
    public static HoverTip Vaporize => Get("HU_TAO_KEYWORD_VAPORIZE");

    /// <summary>融化（火×冰）。</summary>
    public static HoverTip Melt => Get("HU_TAO_KEYWORD_MELT");

    /// <summary>
    /// 取关键词提示（懒加载缓存）。iconPath 非空时附带 buff 图标；
    /// 资源未就绪（Exists 失败）时本次不缓存，下次访问重试，避免启动早期加载失败被永久缓存为无图标。
    /// </summary>
    private static HoverTip Get(string key, string? iconPath = null)
    {
        if (Cache.TryGetValue(key, out HoverTip tip) && (iconPath == null || tip.Icon != null))
        {
            return tip;
        }

        Texture2D? icon = null;
        if (iconPath != null)
        {
            string path = $"{Entry.ResPath}/{iconPath}";
            if (ResourceLoader.Exists(path))
            {
                icon = ResourceLoader.Load<Texture2D>(path);
            }
        }

        tip = new HoverTip(
            new LocString("static_hover_tips", key + ".title"),
            new LocString("static_hover_tips", key + ".description"),
            icon);

        if (iconPath == null || icon != null)
        {
            Cache[key] = tip;
        }
        return tip;
    }
}
