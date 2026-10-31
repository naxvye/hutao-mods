using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;
using HuTao;

namespace HuTao.Monsters;

/// <summary>
/// 幽幽：胡桃的护法幽灵（自定义召唤物）。
/// - 召唤时即处于灵体态（死亡驻留：生命上限 0，不可被选中，留在战场上），帧动画 anim/youyou_idle/。
/// - 实体化后成为真实战斗实体（承伤逻辑见 YouYouGuardPower），帧动画切换为 anim/youyou_entity_idle/。
/// - 帧缺失时回退静态贴图 youyou.png / youyou_entity.png；幽幽不行动：移动状态机为空转状态。
/// </summary>
[RegisterMonster]
public sealed partial class YouYou : ModMonsterTemplate
{
    public override int MinInitialHp => 1;

    public override int MaxInitialHp => 1;

    public override bool ShouldShowInCompendium => false;

    // 灵体态死亡后不淡出，保持可见。
    public override bool ShouldFadeAfterDeath => false;

    /// <summary>幽幽待机帧动画：预载帧序列按 fps 轮换贴图；帧不足 2 张时保持静态不动。</summary>
    private sealed partial class IdleAnimator : Node
    {
        private const float Fps = 5f;

        private readonly List<Texture2D> _frames = new();
        private Sprite2D? _body;
        private double _accumulator;
        private int _index;

        public void Setup(Sprite2D body, string animDir)
        {
            _body = body;
            LoadFrames(animDir);
        }

        public void SwitchAnimDir(string animDir)
        {
            _frames.Clear();
            _index = 0;
            _accumulator = 0f;
            LoadFrames(animDir);
            if (_body != null && _frames.Count > 0)
            {
                _body.Texture = _frames[0];
            }
        }

        private void LoadFrames(string animDir)
        {
            for (int i = 0; i < 64; i++)
            {
                string path = $"{Entry.ResPath}/images/monsters/anim/{animDir}/frame_{i:D2}.png";
                if (!ResourceLoader.Exists(path))
                {
                    break;
                }
                if (ResourceLoader.Load<Texture2D>(path) is { } frame)
                {
                    _frames.Add(frame);
                }
            }
        }

        public override void _Process(double delta)
        {
            if (_body == null || _frames.Count < 2)
            {
                return;
            }
            _accumulator += delta;
            if (_accumulator < 1f / Fps)
            {
                return;
            }
            _accumulator = 0f;
            _index = (_index + 1) % _frames.Count;
            _body.Texture = _frames[_index];
        }
    }

    // 读取帧动画第一帧；无帧时返回 null。
    private static Texture2D? LoadFirstFrame(string animDir)
    {
        string path = $"{Entry.ResPath}/images/monsters/anim/{animDir}/frame_00.png";
        return ResourceLoader.Exists(path) ? ResourceLoader.Load<Texture2D>(path) : null;
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        List<MonsterState> states = new();
        MoveState idle = new("IDLE", (IReadOnlyList<Creature> _) => Task.CompletedTask, new HiddenIntent());
        idle.FollowUpState = idle;
        states.Add(idle);
        return new MonsterMoveStateMachine(states, idle);
    }

    // 幽幽视觉整体向右偏移 120px，避免与角色立绘重叠。
    private const float HorizontalOffset = 120f;

    // 按贴图尺寸重算视觉节点布局（body/bounds/centerPos/intentPos），并换贴图。
    private static void ApplyTexture(NCreatureVisuals visuals, Texture2D texture)
    {
        Sprite2D? body = visuals.GetNodeOrNull<Sprite2D>("%Visuals");
        Control? bounds = visuals.GetNodeOrNull<Control>("%Bounds");
        Marker2D? centerPos = visuals.GetNodeOrNull<Marker2D>("%CenterPos");
        Marker2D? intentPos = visuals.GetNodeOrNull<Marker2D>("%IntentPos");
        if (body == null || bounds == null || centerPos == null || intentPos == null)
        {
            return;
        }
        body.Texture = texture;
        body.Position = new Vector2(HorizontalOffset, -texture.GetHeight() / 2f);
        bounds.Position = new Vector2(HorizontalOffset - texture.GetWidth() / 2f, -texture.GetHeight());
        bounds.Size = new Vector2(texture.GetWidth(), texture.GetHeight());
        centerPos.Position = new Vector2(HorizontalOffset, -texture.GetHeight() / 2f);
        intentPos.Position = new Vector2(HorizontalOffset, -texture.GetHeight() - 30f);
    }

    /// <summary>切换幽幽的灵体/实体帧动画（true = 实体 youyou_entity_idle，false = 灵体 youyou_idle）。</summary>
    public static void SetVisualState(Creature youYou, bool alive)
    {
        NCreature? node = NCombatRoom.Instance?.GetCreatureNode(youYou);
        if (node?.Visuals is not NCreatureVisuals visuals)
        {
            return;
        }
        string animDir = alive ? "youyou_entity_idle" : "youyou_idle";
        Texture2D texture = LoadFirstFrame(animDir)
            ?? ResourceLoader.Load<Texture2D>($"{Entry.ResPath}/images/monsters/{(alive ? "youyou_entity" : "youyou")}.png");
        ApplyTexture(visuals, texture);
        visuals.GetNodeOrNull<IdleAnimator>("IdleAnim")?.SwitchAnimDir(animDir);
    }

    // 复刻官方 creature_visuals/fallback.tscn 的最小合法结构：
    // NCreatureVisuals._Ready 会以唯一名称查找 %Visuals/%Bounds/%CenterPos/%IntentPos，
    // NCreature.UpdateBounds 还会以普通路径查找根节点的直接子节点 "IntentPos"，
    // 缺任何一个都会在入场时抛 NullReferenceException 并卡死整场战斗的回合循环。
    protected override NCreatureVisuals TryCreateCreatureVisuals()
    {
        // 待机帧动画第一帧（存在则用帧图布局，否则回退静态占位图）。
        Texture2D texture = LoadFirstFrame("youyou_idle")
            ?? ResourceLoader.Load<Texture2D>($"{Entry.ResPath}/images/monsters/youyou.png");
        var visuals = new NCreatureVisuals();

        var body = new Sprite2D
        {
            Name = "Visuals",
            Texture = texture,
            Position = new Vector2(HorizontalOffset, -texture.GetHeight() / 2f)
        };
        visuals.AddChild(body);

        // 帧动画控制器（帧存在时轮换贴图，布局不变）。
        var animator = new IdleAnimator { Name = "IdleAnim" };
        visuals.AddChild(animator);
        animator.Setup(body, "youyou_idle");

        var bounds = new Control
        {
            Name = "Bounds",
            MouseFilter = Control.MouseFilterEnum.Ignore,
            Position = new Vector2(HorizontalOffset - texture.GetWidth() / 2f, -texture.GetHeight()),
            Size = new Vector2(texture.GetWidth(), texture.GetHeight())
        };
        visuals.AddChild(bounds);

        var centerPos = new Marker2D
        {
            Name = "CenterPos",
            Position = new Vector2(HorizontalOffset, -texture.GetHeight() / 2f)
        };
        visuals.AddChild(centerPos);

        var intentPos = new Marker2D
        {
            Name = "IntentPos",
            Position = new Vector2(HorizontalOffset, -texture.GetHeight() - 30f)
        };
        visuals.AddChild(intentPos);

        foreach (Node child in new Node[] { body, bounds, centerPos, intentPos })
        {
            child.UniqueNameInOwner = true;
            child.Owner = visuals;
        }
        return visuals;
    }

    // 幽幽被击杀（生命降至 0）时退回灵体贴图。
    // 注意：AfterDeath 处于死亡结算流程内，绝不能再调用 CreatureCmd 命令（会重入命令管线导致死锁），
    // "最大生命值清零"改由 YouYouCmd.OnPlayerLostHpFromCard 在复活成长前执行。
    public override async Task AfterDeath(PlayerChoiceContext choiceContext, Creature creature, bool wasRemovalPrevented, float deathAnimLength)
    {
        if (creature == Creature)
        {
            SetVisualState(creature, alive: false);
        }
        await base.AfterDeath(choiceContext, creature, wasRemovalPrevented, deathAnimLength);
    }
}
