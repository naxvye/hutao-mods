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
/// 梅焰余生：若本战斗回合有敌人因【血梅香】伤害死亡，下回合回复 {HealAmount} 点生命、
/// {EnergyAmount} 点能量、1 点元素能量，抽 1 张牌（Q9-A：手动引爆与敌人回合自动触发均计）。
/// 击杀追踪与奖励结算在 MeiYanYuShengPower 内。
/// 升级：回复生命 4→6，回复能量 1→2。
/// </summary>
[RegisterCard(typeof(HuTaoCardPool))]
public sealed class MeiYanYuSheng : ModCardTemplate
{
    private const int BaseEnergyCost = 1;
    private const decimal BaseHealAmount = 4m;

    public MeiYanYuSheng() : base(BaseEnergyCost, CardType.Skill, CardRarity.Uncommon, TargetType.Self, true)
    {
    }

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar("HealAmount", BaseHealAmount),
        // EnergyVar：供 {EnergyAmount:energyIcons()} 渲染能量图标（1/2 个图标），PreviewValue 随升级跟随 BaseValue。
        new EnergyVar("EnergyAmount", 1)
    ];

    public override CardAssetProfile AssetProfile => new(
        PortraitPath: $"{Entry.ResPath}/images/cards/{GetType().Name}.png");

    protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
        [HuTaoHoverTips.XueMei, HuTaoHoverTips.ElementalEnergy];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        // Power Amount：1（基础）/ 2（升级）；回复生命 = 2+2×Amount，回复能量 = Amount。
        int amount = CurrentUpgradeLevel > 0 ? 2 : 1;
        await PowerCmd.Apply<MeiYanYuShengPower>(choiceContext, Owner.Creature, amount, Owner.Creature, cardPlay.Card);
    }

    protected override void OnUpgrade()
    {
        DynamicVars["HealAmount"].UpgradeValueBy(2m);
        DynamicVars["EnergyAmount"].UpgradeValueBy(1m);
    }
}
