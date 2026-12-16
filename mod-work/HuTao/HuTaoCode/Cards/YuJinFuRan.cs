using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using HuTao.Characters;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace HuTao.Cards;

/// <summary>
/// 余烬复燃（稀有技能）：将消耗牌堆顶部的牌加入手牌（最近消耗的 1 张牌，2026-12-05 用户确认）。
/// 官方消耗卡入堆使用 CardPilePosition.Bottom（= 列表末尾），故最近消耗的牌位于
/// ExhaustPile.Cards 末尾（Cards[^1]）；消耗堆为空时无效果。与「余烬」卡无机制联动（仅命名呼应）。
/// 升级：费用 1→0。
/// </summary>
[RegisterCard(typeof(HuTaoCardPool))]
public sealed class YuJinFuRan : ModCardTemplate
{
    private const int BaseEnergyCost = 1;

    public YuJinFuRan() : base(BaseEnergyCost, CardType.Skill, CardRarity.Rare, TargetType.Self, true)
    {
    }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        CardPile exhaustPile = Owner.PlayerCombatState.ExhaustPile;
        if (exhaustPile.Cards.Count == 0)
        {
            return;
        }

        // 最近消耗的一张牌（消耗按 Bottom 入堆 = 列表末尾）。
        CardModel topCard = exhaustPile.Cards[^1];
        await CardPileCmd.Add(topCard, PileType.Hand);
    }

    protected override void OnUpgrade()
    {
        EnergyCost.UpgradeBy(-1);
    }
}
