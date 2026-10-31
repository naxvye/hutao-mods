using Godot;
using HuTao.Combat;
using HuTao.Characters;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Nodes.Combat;
using STS2RitsuLib;
using STS2RitsuLib.Combat.SecondaryResources;
using STS2RitsuLib.Scaffolding.Godot.NodeAttachments;

namespace HuTao;

/// <summary>
/// 胡桃的次级战斗资源：元素能量。
/// - 初始 1 点，上限 2 点，回合间保留（不随回合重置）。
/// - 获取途径见 HuTaoRelic：每打出 5 张攻击牌 +1、每击杀一个敌人 +1。
/// - 安神秘法以 2 点元素能量代替普通能量作为费用。
/// </summary>
public static class HuTaoSecondaryResources
{
    public const string ElementalEnergyLocalId = "elemental_energy";

    public const string ElementalEnergyTitleKey = "HU_TAO_ELEMENTAL_ENERGY.title";
    public const string ElementalEnergyDescriptionKey = "HU_TAO_ELEMENTAL_ENERGY.description";

    /// <summary>注册后的完整资源定义；其他 API 一律使用 ElementalEnergy.Id。</summary>
    public static SecondaryResourceDefinition ElementalEnergy { get; private set; } = null!;

    // 必须在内容自动注册（卡牌实例化）之前调用。
    public static void Register()
    {
        ModSecondaryResourceRegistry registry = RitsuLibFramework.GetSecondaryResourceRegistry(Entry.ModId);
        ElementalEnergy = registry.Register(ElementalEnergyLocalId, new SecondaryResourceDefinition(
            defaultAmount: 1,
            baseMaxAmount: 2,
            turnStartPolicy: SecondaryResourceTurnStartPolicy.None,
            persistencePolicy: SecondaryResourcePersistencePolicy.Combat,
            smallIconPath: $"{Entry.ResPath}/images/ui/elemental_energy_small.png",
            largeIconPath: $"{Entry.ResPath}/images/ui/elemental_energy_large.png",
            titleKey: ElementalEnergyTitleKey,
            descriptionKey: ElementalEnergyDescriptionKey)
        {
            ClampToMaxAmount = true
        });

        // 胡桃的战斗界面始终显示元素能量（即使处于默认数量）。
        registry.AlwaysShowInCombatUiForCharacter<HuTaoCharacter>(ElementalEnergy.Id, 0);

        // 在游戏原生能量计数器容器（NCombatUi.%EnergyCounterContainer）旁挂一个
        // 三状态指示器（无/1/2 点元素能量各一张图，不显示数字）。
        // 整体向右偏移 120px，避免与原生能量球重叠。
        const float uiHorizontalOffset = 120f;
        registry.RegisterCombatUi<ElementalEnergyStateView>(
            "elemental_energy_counter",
            factory: _ =>
            {
                ElementalEnergyStateView view = new()
                {
                    Position = new Vector2(uiHorizontalOffset, 0f),
                };
                return view;
            },
            update: ctx =>
            {
                Player? player = ctx.Player;
                bool isHuTao = player?.Character is HuTaoCharacter;
                ctx.Node.Visible = isHuTao;
                if (!isHuTao || player == null)
                {
                    return;
                }

                SecondaryResourceState state = SecondaryResourceStateStore.Get(player);
                ctx.Node.ShowState(state.Get(ElementalEnergy.Id));
                ctx.Node.Position = new Vector2(uiHorizontalOffset, ctx.Node.Position.Y);
            },
            options: new NodeAttachmentOptions
            {
                Name = "HuTaoElementalEnergyCounter",
                Order = 10,
                AttachParentSelector = parent => parent.FindChild("EnergyCounterContainer", recursive: true, owned: false) ?? parent
            });
    }
}
