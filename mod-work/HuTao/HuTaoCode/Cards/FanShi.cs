using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;
using HuTao.Characters;
using HuTao.Powers;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace HuTao.Cards;

/// <summary>
/// 反噬：失去 {HpLoss} 点生命，获得 1 点能量；
/// 若处于蝶引状态，额外抽 1 张牌。
/// 失血走 HuTaoCmd.LoseHpFromCard 统一入口（自动触发幽幽成长）。
/// </summary>
// [TEST-DISABLED] 测试新卡期间临时移出卡池，测试完恢复
// [RegisterCard(typeof(HuTaoCardPool))]
public sealed class FanShi : ModCardTemplate
{
    private const int BaseEnergyCost = 0;
    private const decimal BaseHpLoss = 3m;
    private const decimal UpgradeHpLossDelta = -2m;
    private const decimal BaseDieYinDraw = 1m;
    private const decimal UpgradeDieYinDrawBonus = 1m;
    private const int EnergyGain = 1;

    public FanShi() : base(BaseEnergyCost, CardType.Skill, CardRarity.Common, TargetType.Self, true)
    {
    }

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar("HpLoss", BaseHpLoss),
        new DynamicVar("DieYinDraw", BaseDieYinDraw)
    ];

    public override CardAssetProfile AssetProfile => new(
        PortraitPath: $"{Entry.ResPath}/images/cards/{GetType().Name}.png");

    // 自定义关键词（卡面悬停显示词条解释）。
    protected override IEnumerable<IHoverTip> AdditionalHoverTips => [HuTaoHoverTips.DieYin];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await HuTaoCmd.LoseHpFromCard(choiceContext, Owner, (int)DynamicVars["HpLoss"].BaseValue, this, cardPlay);
        await PlayerCmd.GainEnergy(EnergyGain, Owner);
        if (Owner.Creature.GetPower<DieYinPower>() != null)
        {
            await CardPileCmd.Draw(choiceContext, (int)DynamicVars["DieYinDraw"].BaseValue, Owner);
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars["HpLoss"].UpgradeValueBy(UpgradeHpLossDelta);
        DynamicVars["DieYinDraw"].UpgradeValueBy(UpgradeDieYinDrawBonus);
    }
}
