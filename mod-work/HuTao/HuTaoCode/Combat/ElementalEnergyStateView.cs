using Godot;
using STS2RitsuLib.Combat.SecondaryResources;

namespace HuTao.Combat;

/// <summary>
/// 元素能量三状态指示器：0/1/2 点分别显示对应状态图，不显示数字。
/// 悬停提示由透明代理层 NSecondaryResourceIcon 提供（复用资源定义的本地化标题/描述）。
/// </summary>
public sealed partial class ElementalEnergyStateView : Control
{
    private const float ViewSize = 72f;

    private TextureRect? _state0;
    private TextureRect? _state1;
    private TextureRect? _state2;
    private NSecondaryResourceIcon? _hoverProxy;

    public override void _Ready()
    {
        CustomMinimumSize = new Vector2(ViewSize, ViewSize);
        Size = new Vector2(ViewSize, ViewSize);
        _state0 = MakeSlot($"{Entry.ResPath}/images/ui/elemental_energy_state_0.png");
        _state1 = MakeSlot($"{Entry.ResPath}/images/ui/elemental_energy_state_1.png");
        _state2 = MakeSlot($"{Entry.ResPath}/images/ui/elemental_energy_state_2.png");
        MakeHoverProxy();
        ShowState(1);
    }

    private TextureRect MakeSlot(string path)
    {
        TextureRect rect = new()
        {
            Texture = GD.Load<Texture2D>(path),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            Position = Vector2.Zero,
            Size = new Vector2(ViewSize, ViewSize),
            MouseFilter = MouseFilterEnum.Ignore,
        };
        AddChild(rect);
        return rect;
    }

    private void MakeHoverProxy()
    {
        // 完全透明的 NSecondaryResourceIcon：仅作为悬停区域，展示资源的标题/描述提示框。
        NSecondaryResourceIcon proxy = NSecondaryResourceIcon.Create(HuTaoSecondaryResources.ElementalEnergy);
        proxy.Modulate = new Color(1f, 1f, 1f, 0f);
        proxy.Position = Vector2.Zero;
        proxy.Size = new Vector2(ViewSize, ViewSize);
        proxy.MouseFilter = MouseFilterEnum.Stop;
        AddChild(proxy);
        _hoverProxy = proxy;
    }

    /// <summary>按当前能量值切换显示：≤0 → 空状态图，1 → 一点，≥2 → 满状态。</summary>
    public void ShowState(int amount)
    {
        if (_state0 == null || _state1 == null || _state2 == null)
        {
            return;
        }

        int idx = amount switch
        {
            <= 0 => 0,
            1 => 1,
            _ => 2,
        };
        _state0.Visible = idx == 0;
        _state1.Visible = idx == 1;
        _state2.Visible = idx == 2;
        _hoverProxy?.SetAmount(amount, HuTaoSecondaryResources.ElementalEnergy.BaseMaxAmount);
    }
}
