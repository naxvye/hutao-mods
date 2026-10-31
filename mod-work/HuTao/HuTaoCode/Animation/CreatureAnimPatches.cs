using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Combat;

namespace HuTao;

/// <summary>
/// 把官方动画触发转发到帧动画控制器（仅当实体没有 Spine 动画时）。
/// 官方 CreatureAnimator 只认 SpineSprite；HuTao 用 AnimatedSprite2D，
/// 需要在 NCreature 的触发入口上 postfix 转发。
/// </summary>
[HarmonyPatch]
internal static class CreatureAnimPatches
{
    /// <summary>
    /// Attack/Cast/PowerUp/Hit/Idle 触发都汇入 NCreature.SetAnimationTrigger
    /// （CreatureCmd.TriggerAnim → SetAnimationTrigger）；非 Spine 时原方法空转，postfix 转发无干扰。
    /// </summary>
    [HarmonyPatch(typeof(NCreature), nameof(NCreature.SetAnimationTrigger))]
    [HarmonyPostfix]
    private static void OnSetAnimationTrigger(NCreature __instance, string trigger)
    {
        Forward(__instance, trigger);
    }

    /// <summary>
    /// 玩家死亡分支包在 if (_spineAnimator != null) 内，非 Spine 时不会发 "Dead" 触发，
    /// 必须在 StartDeathAnim 上单独转发。
    /// </summary>
    [HarmonyPatch(typeof(NCreature), nameof(NCreature.StartDeathAnim))]
    [HarmonyPostfix]
    private static void OnStartDeathAnim(NCreature __instance)
    {
        Forward(__instance, "Dead");
    }

    private static void Forward(NCreature creature, string trigger)
    {
        NCreatureVisuals visuals = creature.Visuals;
        if (visuals == null || visuals.HasSpineAnimation)
        {
            return;
        }
        if (FindController(visuals) is { } controller)
        {
            controller.HandleTrigger(trigger);
        }
    }

    private static FrameAnimController? FindController(Node root)
    {
        if (root is FrameAnimController controller)
        {
            return controller;
        }
        foreach (Node child in root.GetChildren())
        {
            if (FindController(child) is { } found)
            {
                return found;
            }
        }
        return null;
    }
}
