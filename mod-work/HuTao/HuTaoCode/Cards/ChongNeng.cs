using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using HuTao.Characters;
using STS2RitsuLib.Combat.SecondaryResources;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace HuTao.Cards;

/// <summary>
/// 充能：获得 1 点元素能量，抽 2 张牌。消耗。
/// 升级：费用 1→0（2026-12-13 调整：基础抽牌 1→2，升级只降费）。
/// </summary>
[RegisterCard(typeof(HuTaoCardPool))]
public sealed class ChongNeng : ModCardTemplate
{
    private const int BaseEnergyCost = 1;
    private const int DrawCount = 2;

    public ChongNeng() : base(BaseEnergyCost, CardType.Skill, CardRarity.Common, TargetType.Self, true)
    {
    }

    // 消耗：打出后进入消耗堆（官方 GetResultLocationForCardPlay 检查该关键词）。
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    // 自定义关键词（卡面悬停显示词条解释）。
    protected override IEnumerable<IHoverTip> AdditionalHoverTips => [HuTaoHoverTips.ElementalEnergy];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await SecondaryResourceCmd.Gain(Owner, HuTaoSecondaryResources.ElementalEnergy.Id, 1, source: this);
        await CardPileCmd.Draw(choiceContext, DrawCount, Owner);
    }

    protected override void OnUpgrade()
    {
        EnergyCost.UpgradeBy(-1);
    }
}
