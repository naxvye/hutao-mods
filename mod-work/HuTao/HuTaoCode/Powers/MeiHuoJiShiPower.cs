using HuTao;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace HuTao.Powers;

/// <summary>
/// 梅火积势（能力「梅火积势」的载体，挂在玩家身上的常驻 buff）：
/// 当目标【血梅香】层数大于 Amount（阈值）时，该次血梅香伤害 +<see cref="DamageBonusPercent"/>%
/// （Q7：与渗透叠加后向上取整）。判定与结算在 <see cref="XueMeiXiangPower.ComputeDamage"/> 内实现。
/// Amount：阈值 6（基础）/ 4（升级）；DamageBonusPercent：50（基础）/ 100（升级），由卡牌打出后按升级状态写入。
/// </summary>
[RegisterPower]
public sealed class MeiHuoJiShiPower : ModPowerTemplate
{
    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    public override string? CustomIconPath => $"{Entry.ResPath}/images/powers/mei_huo_ji_shi.png";

    /// <summary>增伤百分比：50（基础）/ 100（升级）。由「梅火积势」卡牌 OnPlay 按升级状态设置。</summary>
    internal int DamageBonusPercent { get; set; } = 50;

    /// <summary>实际乘区：1 + 增伤%（×1.5 / ×2.0）。</summary>
    public decimal DamageMultiplier => 1m + DamageBonusPercent / 100m;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new BonusPercentVar()
    ];

    /// <summary>增伤百分比 tooltip 变量（50/100），双路径求值（同梅焰余生模式）。</summary>
    private sealed class BonusPercentVar : DynamicVar
    {
        public BonusPercentVar() : base("BonusPercent", 50m)
        {
        }

        private decimal LiveValue => _owner is MeiHuoJiShiPower power ? power.DamageBonusPercent : BaseValue;

        public override string ToString()
        {
            return ((int)LiveValue).ToString();
        }

        protected override decimal GetBaseValueForIConvertible()
        {
            return LiveValue;
        }
    }
}
