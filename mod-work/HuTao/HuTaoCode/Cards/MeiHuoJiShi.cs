using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using HuTao.Characters;
using HuTao.Powers;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace HuTao.Cards;

/// <summary>
/// 梅火积势（能力，2 费）：当目标【血梅香】层数大于 {Threshold} 时，【血梅香】伤害+{Bonus}%
/// （Q7：与渗透叠加公式 ceil(层数×(2+渗透)×(1+增伤%))，向上取整）。
/// 升级：阈值 >6 → >4，增伤 +50% → +100%。
/// </summary>
[RegisterCard(typeof(HuTaoCardPool))]
public sealed class MeiHuoJiShi : ModCardTemplate
{
    private const int BaseEnergyCost = 2;
    private const decimal BaseThreshold = 6m;
    private const decimal BaseBonusPercent = 50m;

    public MeiHuoJiShi() : base(BaseEnergyCost, CardType.Power, CardRarity.Rare, TargetType.Self, true)
    {
    }

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar("Threshold", BaseThreshold),
        new DynamicVar("Bonus", BaseBonusPercent)
    ];

    public override CardAssetProfile AssetProfile => new(
        PortraitPath: $"{Entry.ResPath}/images/cards/{GetType().Name}.png");

    protected override IEnumerable<IHoverTip> AdditionalHoverTips => [HuTaoHoverTips.XueMei];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<MeiHuoJiShiPower>(
            choiceContext, Owner.Creature, (int)DynamicVars["Threshold"].BaseValue, Owner.Creature, cardPlay.Card);
        // 增伤百分比不在 Power 叠加量内，按打出时的升级状态写入（重复打出以最后一次为准）。
        MeiHuoJiShiPower? power = Owner.Creature.GetPower<MeiHuoJiShiPower>();
        if (power != null)
        {
            power.DamageBonusPercent = (int)DynamicVars["Bonus"].BaseValue;
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars["Threshold"].UpgradeValueBy(-2m);
        DynamicVars["Bonus"].UpgradeValueBy(50m);
    }
}
