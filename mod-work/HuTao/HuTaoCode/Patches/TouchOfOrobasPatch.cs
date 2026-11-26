using HarmonyLib;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;
using HuTao.Relics;

namespace HuTao.Patches;

/// <summary>
/// 欧洛巴斯之触（官方初始遗物升级道具，Ancient 稀有度）映射补丁：
/// 官方 RefinementUpgrades 字典只认识原版五角色的初始遗物，
/// 不认识时 GetUpgradedStarterRelic 会退化为 Circlet（光环）。
/// 此处把胡桃的初始遗物「护法幽灵」映射为升级版「幽幽」——
/// 获得欧洛巴斯之触时自动替换（表格口径：欧洛巴斯之触将护法幽灵替换为幽幽）。
/// </summary>
[HarmonyPatch(typeof(TouchOfOrobas), nameof(TouchOfOrobas.GetUpgradedStarterRelic))]
internal static class TouchOfOrobasGetUpgradedRelicPatch
{
    private static void Postfix(RelicModel starterRelic, ref RelicModel __result)
    {
        if (starterRelic is HuTaoRelic)
        {
            __result = ModelDb.Relic<YouYouRelic>();
        }
    }
}
