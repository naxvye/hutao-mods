using System;
using HarmonyLib;
using MegaCrit.Sts2.Core.Models.Powers;

namespace HuTao.Patches;

/// <summary>
/// 原版 bug 防御补丁（2026-11-07）：
/// 原版 SurroundedPower（被围困/转向机制，火药水类效果授予）在打出指向性卡牌时，
/// FlipScale 会读取已释放的 Godot.AnimatedSprite2D（背后敌人死亡后精灵被释放），
/// 抛 ObjectDisposedException 导致 PlayCardAction 中断、游戏卡死。
/// 实测日志：PlayCardAction card: HU_TAO_CARD_XUE_MEI_CI_JI completed with exception
/// → SurroundedPower.FlipScale → ObjectDisposedException。
/// 本 Finalizer 仅吞掉 ObjectDisposedException（跳过本次朝向翻转，纯表现层面），
/// 让卡牌正常结算，不影响其他异常的传播。
/// </summary>
[HarmonyPatch(typeof(SurroundedPower), nameof(SurroundedPower.BeforeCardPlayed))]
internal static class SurroundedPowerBeforeCardPlayedSafePatch
{
    // 返回 null 表示吞掉异常；非 ObjectDisposedException 的异常原样继续抛出。
    private static Exception? Finalizer(Exception? __exception) =>
        __exception is ObjectDisposedException ? null : __exception;
}
