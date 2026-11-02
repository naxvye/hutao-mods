using MegaCrit.Sts2.Core.Entities.Powers;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace HuTao.Powers;

/// <summary>
/// 买一送一（能力「买一送一」的载体，挂在玩家身上的可见 buff）：
/// 从卡牌中获得的攻击力（HuTaoAtkPower）与力量（StrengthPower）提高 {Amount}%。
/// 仅作用于卡牌打出时直接施加的数值（HuTaoCmd.BoostCardGain），幽幽等非卡牌来源不放大。
/// Amount = 提升百分比（基础 50，升级 100）。
/// </summary>
[RegisterPower]
public sealed class MaiYiSongYiPower : ModPowerTemplate
{
    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    // buff 图标：images/powers/mai_yi_song_yi.png（用户提供的买一送一能力图标）。
    public override string? CustomIconPath => $"{Entry.ResPath}/images/powers/mai_yi_song_yi.png";
}
