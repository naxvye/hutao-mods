using Godot;
using MegaCrit.Sts2.Core.Nodes.Cards;
using STS2RitsuLib.Combat.SecondaryResources;

namespace HuTao.Combat;

/// <summary>
/// 元素能量卡面费用图标（官方"储君"星费同款位置）：
/// - 位置：对齐卡面左上角的官方星费槽（card.tscn 的 StarIcon 节点）；
/// - 形态：单张"满能量"状态图（images/ui/elemental_energy_state_2.png，与战斗界面能量指示器的
///   满状态同一张图，不显示数字）——费用固定为上限 2 点，满状态图即代表费用；
/// - 费用数据：从 <see cref="SecondaryResourceCardUiContext{TParent,TNode}.Plan"/> 的支付行读取（含运行时费用修改），
///   无该资源费用时整体隐藏；费用不足时图标变红提示。
/// 注意：必须手动沿父级链累加局部坐标（不能用 GlobalPosition 换算）——
/// 卡牌悬停缩放等变换只作用于渲染层，局部坐标累加不受时序影响。
/// </summary>
public sealed partial class ElementalEnergyCardCostUi : Control
{
    /// <summary>图标尺寸（官方星费槽 58，用户定稿 65）。</summary>
    private const float IconSize = 65f;

    /// <summary>满能量状态图路径（战斗界面三状态指示器的"2 点"图）。</summary>
    private const string FullStateTexturePath = $"{Entry.ResPath}/images/ui/elemental_energy_state_2.png";

    /// <summary>费用不足时的红色提示色调。</summary>
    private static readonly Color UnaffordableTint = new(1f, 0.5f, 0.5f);

    private readonly TextureRect _icon = new();

    public ElementalEnergyCardCostUi()
    {
        _icon.Texture = GD.Load<Texture2D>(FullStateTexturePath);
        _icon.ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize;
        _icon.StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered;
        _icon.Size = new Vector2(IconSize, IconSize);
        _icon.MouseFilter = MouseFilterEnum.Ignore;
    }

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        AddChild(_icon);
        Visible = false;
    }

    public void Refresh(SecondaryResourceCardUiContext<NCard, ElementalEnergyCardCostUi> ctx)
    {
        // 找到本资源的支付行（无费用 → 隐藏）。
        SecondaryResourcePaymentLine? line = null;
        foreach (SecondaryResourcePaymentLine candidate in ctx.Plan.Lines)
        {
            if (candidate.ResourceId == HuTaoSecondaryResources.ElementalEnergy.Id)
            {
                line = candidate;
                break;
            }
        }

        if (line == null || (line.Cost <= 0 && !line.CostsX))
        {
            Visible = false;
            return;
        }

        Modulate = line.IsAffordable ? Colors.White : UnaffordableTint;
        Position = GetStarSlotLocalPosition(ctx.Parent);
        Visible = true;
    }

    /// <summary>
    /// 官方星费槽（StarIcon 节点）相对于 <paramref name="cardRoot"/> 的局部位置：
    /// 沿 StarIcon 的父级链向上累加各 Control 的 Position，直到抵达卡牌根节点。
    /// 找不到 StarIcon（异常卡面场景）时返回零，回退到卡面左上角原点。
    /// </summary>
    private Vector2 GetStarSlotLocalPosition(NCard cardRoot)
    {
        if (cardRoot.FindChild("StarIcon", recursive: true, owned: false) is not Control star
            || !IsAncestorOf(cardRoot, star))
        {
            return Vector2.Zero;
        }
        Vector2 position = Vector2.Zero;
        for (Node? node = star; node is Control control && node != cardRoot; node = node.GetParent())
        {
            position += control.Position;
        }
        return position;
    }

    private static bool IsAncestorOf(Node ancestor, Node node)
    {
        for (Node? current = node.GetParent(); current != null; current = current.GetParent())
        {
            if (current == ancestor)
            {
                return true;
            }
        }
        return false;
    }
}
