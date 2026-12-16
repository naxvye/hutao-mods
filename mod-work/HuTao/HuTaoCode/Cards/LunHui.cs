using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using HuTao.Characters;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace HuTao.Cards;

/// <summary>
/// 轮回：消耗所有手牌，然后抽相同数量的牌。升级后费用 1→0。（2026-12-13 调整：丢弃→消耗）
/// 本牌自身不消耗，"消耗"作用对象是手牌——按官方燃火契约（BurningPact）模式
/// 用 HoverTipFactory.FromKeyword 挂官方消耗词条解释框。
/// </summary>
[RegisterCard(typeof(HuTaoCardPool))]
public sealed class LunHui : ModCardTemplate
{
    private const int BaseEnergyCost = 1;

    public LunHui() : base(BaseEnergyCost, CardType.Skill, CardRarity.Uncommon, TargetType.Self, true)
    {
    }

    // 官方消耗词条解释框（卡面悬停弹出）。
    protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
        [HoverTipFactory.FromKeyword(CardKeyword.Exhaust)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        // 本牌已离开手牌（打出中），消耗其余全部手牌再抽回相同数量。
        IReadOnlyList<CardModel> hand = Owner.PlayerCombatState!.Hand.Cards;
        int count = hand.Count;
        foreach (CardModel card in hand.ToList())
        {
            await CardCmd.Exhaust(choiceContext, card);
        }
        if (count > 0)
        {
            await CardPileCmd.Draw(choiceContext, count, Owner);
        }
    }

    protected override void OnUpgrade()
    {
        EnergyCost.UpgradeBy(-1);
    }
}
