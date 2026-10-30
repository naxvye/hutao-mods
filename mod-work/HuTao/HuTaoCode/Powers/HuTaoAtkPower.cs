using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Models;
using HuTao;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace HuTao.Powers;

/// <summary>
/// 攻击力（胡桃自定义战斗属性）。
/// 独立于原版「力量」：只有卡牌文本显式引用攻击力时才生效（经 HuTaoCmd.GetAtk 读取）。
/// Amount = 当前总攻击力；蝶引等效果通过增减本 power 的层数来改变攻击力。
/// </summary>
[RegisterPower]
public sealed class HuTaoAtkPower : ModPowerTemplate
{
    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    public override string? CustomIconPath => $"{Entry.ResPath}/images/powers/elemental_icon.png";
}
