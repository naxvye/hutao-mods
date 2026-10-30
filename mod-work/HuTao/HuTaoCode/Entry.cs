using System.Reflection;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Modding;
using STS2RitsuLib;
using STS2RitsuLib.Interop;
using Logger = MegaCrit.Sts2.Core.Logging.Logger;

namespace HuTao;

[ModInitializer(nameof(Initialize))]
public partial class Entry
{
    // ModId 需要和 HuTao.json 里的 id 保持一致。
    // res://HuTao/... 里的 HuTao 是 PCK 资源目录，不是 C# namespace。
    public const string ModId = "HuTao";
    public const string ResPath = $"res://{ModId}";

    public static Logger Logger { get; } = new(ModId, LogType.Generic);

    public static void Initialize()
    {
        var assembly = Assembly.GetExecutingAssembly();

        // 以下示例默认已经在 Entry.Initialize() 中调用了
        // RitsuLibFramework.EnsureGodotScriptsRegistered(...) 和
        // ModTypeDiscoveryHub.RegisterModAssembly(...)，否则自动注册不会生效。
        //
        // Godot C# 脚本注册只负责让 pck 中的脚本类型能被 Godot 找到。
        // 这一步和 RitsuLib 的内容自动注册不是同一件事，两个都需要保留。
        RitsuLibFramework.EnsureGodotScriptsRegistered(assembly, Logger);

        // 次级资源必须先于内容自动注册（卡牌构造时会引用资源定义）。
        HuTaoSecondaryResources.Register();

        // 自动注册扫描会读取当前程序集里的 RegisterCard/RegisterRelic 等 attribute。
        // 新增内容类后，只要 attribute 写对，通常不需要在入口里手动逐个注册。
        ModTypeDiscoveryHub.RegisterModAssembly(ModId, assembly);

        // 官方 ModManager 对带 ModInitializer 的 mod 不会自动 PatchAll，需自行应用 Harmony 补丁
        // （动画触发转发：NCreature.SetAnimationTrigger / StartDeathAnim → FrameAnimController）。
        var harmony = new HarmonyLib.Harmony($"{ModId}.anim");
        harmony.PatchAll(assembly);

        Logger.Info("HuTao initialized.");
    }
}
