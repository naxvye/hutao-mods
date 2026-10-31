using System.Collections.Generic;
using Godot;

namespace HuTao;

/// <summary>
/// 帧动画视觉节点（AnimatedSprite2D），替代原 Sprite2D 占位。
/// 自动扫描 res://HuTao/images/characters/anim/<动画名>/ 下的帧 PNG 构建 SpriteFrames；
/// 某动画帧图缺失时回退到占位单帧，保证任意触发不崩。
/// 动画目录约定：
///   anim/idle_loop/  anim/attack/  anim/hurt/  anim/die/  anim/cast/  anim/relaxed_loop/
/// 帧文件按文件名排序依次播放，目标 12fps。
/// 触发转发来自 Harmony patch（见 CreatureAnimPatches）。
/// </summary>
public partial class FrameAnimController : AnimatedSprite2D
{
    private const string AnimResBase = "res://HuTao/images/characters/anim";
    private const float TargetFps = 12.0f;
    private const int MaxFramesPerAnim = 64;

    private static readonly Dictionary<string, string> TriggerToAnim = new()
    {
        ["Idle"] = "idle_loop",
        ["Attack"] = "attack",
        ["Cast"] = "cast",
        ["PowerUp"] = "cast",
        ["Hit"] = "hurt",
        ["Dead"] = "die",
    };

    private static readonly (string Name, bool Loop, float Fps)[] AnimDefinitions =
    {
        ("idle_loop", true, 5f),      // 16帧≈3.2s/循环，接近源视频呼吸节奏
        ("attack", false, 8f),        // 突刺干脆
        ("hurt", false, 10f),         // 受击快速反应
        ("die", false, 4f),           // 缓缓倒下
        ("cast", false, 8f),
        ("relaxed_loop", true, 5f),
    };

    public override void _Ready()
    {
        SpriteFrames = BuildSpriteFrames();
        AnimationFinished += OnAnimationFinished;
        Play("idle_loop");
    }

    /// <summary>处理官方动画触发器（由 Harmony postfix 调用）。</summary>
    public void HandleTrigger(string trigger)
    {
        if (SpriteFrames == null)
        {
            return;
        }
        if (trigger == "Revive")
        {
            Play("idle_loop");
            return;
        }
        if (TriggerToAnim.TryGetValue(trigger, out string anim) && SpriteFrames.HasAnimation(anim))
        {
            Play(anim);
        }
    }

    private void OnAnimationFinished()
    {
        // 对齐官方 CreatureAnimator 语义：单次动作播完回落 idle_loop；die 停在尾帧
        if (Animation == "die")
        {
            return;
        }
        Play("idle_loop");
    }

    private SpriteFrames BuildSpriteFrames()
    {
        var frames = new SpriteFrames();
        frames.RemoveAnimation("default");

        Texture2D? placeholder = GD.Load<Texture2D>("res://HuTao/images/characters/HuTao_character_select.png");

        foreach ((string name, bool loop, float fps) in AnimDefinitions)
        {
            frames.AddAnimation(name);
            frames.SetAnimationLoop(name, loop);
            frames.SetAnimationSpeed(name, fps);

            List<string> framePaths = ScanFramePaths(name);
            GD.Print($"[HuTao] anim '{name}': {framePaths.Count} frame(s) found");
            if (framePaths.Count == 0)
            {
                if (placeholder != null)
                {
                    frames.AddFrame(name, placeholder);
                }
                continue;
            }
            foreach (string path in framePaths)
            {
                Texture2D? texture = GD.Load<Texture2D>(path);
                if (texture != null)
                {
                    frames.AddFrame(name, texture);
                }
            }
        }
        return frames;
    }

    private static List<string> ScanFramePaths(string animName)
    {
        var result = new List<string>();
        string dirPath = $"{AnimResBase}/{animName}";
        // 注意：DirAccess 目录列举在导出 PCK 中不可靠（res:// 打包后列不出文件），
        // 必须用 ResourceLoader.Exists 逐帧探测——它走 remap 缓存，与场景加载 PNG 同机制。
        // 帧文件要求按 frame_00.png、frame_01.png… 连续命名，遇到第一个缺失即停止。
        for (int i = 0; i < MaxFramesPerAnim; i++)
        {
            string path = $"{dirPath}/frame_{i:00}.png";
            if (!ResourceLoader.Exists(path, nameof(Texture2D)))
            {
                break;
            }
            result.Add(path);
        }
        return result;
    }
}
