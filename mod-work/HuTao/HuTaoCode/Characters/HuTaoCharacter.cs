using Godot;
using MegaCrit.Sts2.Core.Entities.Characters;
using MegaCrit.Sts2.Core.Nodes.Combat;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Characters;
using STS2RitsuLib.Scaffolding.Godot;

namespace HuTao.Characters;

[RegisterCharacter]
public sealed class HuTaoCharacter : ModCharacterTemplate<HuTaoCardPool, HuTaoRelicPool, HuTaoPotionPool>
{
    public static readonly Color ThemeColor = new(0.42f, 0.65f, 0.72f);

    private const string SceneRoot = $"{Entry.ResPath}/scenes/characters";
    private const string ImageRoot = $"{Entry.ResPath}/images/characters";
    private const string CharacterScenePath = $"{SceneRoot}/HuTao_character.tscn";
    private const string EnergyCounterScenePath = $"{SceneRoot}/HuTao_energy_counter.tscn";
    private const string MerchantScenePath = $"{SceneRoot}/HuTao_merchant.tscn";
    private const string RestSiteScenePath = $"{SceneRoot}/HuTao_rest_site.tscn";
    private const string CharacterSelectBgScenePath = $"{SceneRoot}/HuTao_character_select_bg.tscn";
    private const string IconScenePath = $"{SceneRoot}/HuTao_character_icon.tscn";

    // 角色名称颜色。
    public override Color NameColor => ThemeColor;
    // 能量图标轮廓颜色。
    public override Color EnergyLabelOutlineColor => new(0.08f, 0.18f, 0.24f);
    // 地图绘制颜色。
    public override Color MapDrawingColor => ThemeColor;

    // 人物性别（男女中立）。
    public override CharacterGender Gender => CharacterGender.Neutral;

    // 初始血量和金币。
    public override int StartingHp => 75;
    public override int StartingGold => 99;

    // CharacterAssetProfile 按类别拆分。你只写需要替换的部分，其他字段会保留回退。
    // AssetProfile 只指定模板自带的静态占位资源；没有复制的音频、拖尾、转场等资源继续从占位角色回退。
    public override CharacterAssetProfile AssetProfile => new(
        Scenes: new CharacterSceneAssetSet(
            // 人物模型 tscn 路径。
            VisualsPath: CharacterScenePath,
            // 能量表盘 tscn 路径。
            EnergyCounterPath: EnergyCounterScenePath,
            // 商店人物场景。
            MerchantAnimPath: MerchantScenePath,
            // 篝火休息场景。
            RestSiteAnimPath: RestSiteScenePath),
        Ui: new CharacterUiAssetSet(
            // 人物头像路径。
            IconTexturePath: $"{ImageRoot}/HuTao_character_icon.png",
            // 人物顶栏头像图标场景（血条旁方框，官方按场景实例化节点）。
            IconPath: IconScenePath,
            // 人物头像轮廓。
            IconOutlineTexturePath: $"{ImageRoot}/HuTao_character_icon_outline.png",
            // 人物选择背景。
            CharacterSelectBgPath: CharacterSelectBgScenePath,
            // 人物选择图标。
            CharacterSelectIconPath: $"{ImageRoot}/HuTao_character_select.png",
            // 人物选择图标-锁定状态。
            CharacterSelectLockedIconPath: $"{ImageRoot}/HuTao_character_select_locked.png"));
            // 地图标记与表情轮盘头像：不指定，回退官方默认红指针。

    // 某个字段没写时，RitsuLib 会从占位角色配置里补齐。
    public override string? PlaceholderCharacterId => "ironclad";
    // 如果你的人物不需要时间线小故事，加上这句。
    public override bool RequiresEpochAndTimeline => false;
    // 攻击和施法动画延迟，以对齐动画。静态占位资源不需要延迟。
    public override float AttackAnimDelay => 0f;
    public override float CastAnimDelay => 0f;

    // 让 RitsuLib 把普通 Godot 场景转换成游戏需要的 NCreatureVisuals。
    // 自动转换人物场景，让你不需要手动挂脚本。复制即可。
    // 注意：场景内不能引用 C# script（mod dll 不走 Godot 导出脚本映射，
    // ext_resource 指向 .cs 会导致整个场景实例化失败、回退官方模板视觉）。
    // 动画节点在这里以纯代码注入。
    protected override NCreatureVisuals? TryCreateCreatureVisuals()
    {
        NCreatureVisuals? visuals = RitsuGodotNodeFactories.CreateFromScenePath<NCreatureVisuals>(
            CharacterScenePath);
        if (visuals == null)
        {
            return null;
        }
        Node? placeholder = FindNode(visuals, "Visuals");
        if (placeholder is Node2D bodyNode)
        {
            // 注意：不能 QueueFree 占位节点！NCreatureVisuals._Ready 在场景实例化时已把
            // %Visuals 缓存到 _body（NCreatureVisuals.Body），原版 SurroundedPower（转向/被围困）
            // 翻转的就是这个引用——释放它会指向已释放节点，打出指向性卡牌时抛
            // ObjectDisposedException 导致游戏卡死（实测 2026-11-07）。
            // 方案：占位节点保留为"翻转容器"，仅清空其绘制内容；动画控制器挂为子节点，
            // 原版翻转 body.Scale 时整体镜像生效。
            Vector2 offset = placeholder switch
            {
                Sprite2D s => s.Offset,
                AnimatedSprite2D a => a.Offset,
                _ => Vector2.Zero,
            };
            switch (placeholder)
            {
                case AnimatedSprite2D a:
                    a.SpriteFrames = null;
                    break;
                case Sprite2D s:
                    s.Texture = null;
                    break;
            }
            var controller = new FrameAnimController
            {
                Name = "VisualsAnim",
                // 相对占位节点归零：Position/Scale 继承占位（占位保留 tscn 中的定位与缩放）。
                Position = Vector2.Zero,
                Offset = offset,
            };
            bodyNode.AddChild(controller);
        }
        return visuals;
    }

    private static Node? FindNode(Node root, string name)
    {
        if (root.Name == name)
        {
            return root;
        }
        foreach (Node child in root.GetChildren())
        {
            Node? found = FindNode(child, name);
            if (found != null)
            {
                return found;
            }
        }
        return null;
    }

    // 攻击建筑师的攻击特效列表。
    public override List<string> GetArchitectAttackVfx()
    {
        return
        [
            "vfx/vfx_attack_blunt",
            "vfx/vfx_heavy_blunt",
            "vfx/vfx_attack_slash",
            "vfx/vfx_bloody_impact",
            "vfx/vfx_rock_shatter"
        ];
    }
}
