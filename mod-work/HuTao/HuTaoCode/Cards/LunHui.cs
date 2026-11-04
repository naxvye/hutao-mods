using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using HuTao.Characters;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace HuTao.Cards;

/// <summary>
/// 轮回：丢弃所有手牌，然后抽相同数量的牌。升级后费用 1→0。
/// </summary>
// [TEST-DISABLED] 测试新卡期间临时移出卡池，测试完恢复
// [RegisterCard(typeof(HuTaoCardPool))]
public sealed class LunHui : ModCardTemplate
{
    private const int BaseEnergyCost = 1;

    public LunHui() : base(BaseEnergyCost, CardType.Skill, CardRarity.Uncommon, TargetType.Self, true)
    {
    }

    public override CardAssetProfile AssetProfile => new(
        PortraitPath: $"{Entry.ResPath}/images/cards/{GetType().Name}.png");

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        // 本牌已离开手牌（打出中），丢弃其余全部手牌再抽回相同数量。
        IReadOnlyList<CardModel> hand = Owner.PlayerCombatState!.Hand.Cards;
        int count = hand.Count;
        await CardCmd.DiscardAndDraw(choiceContext, hand, count);
    }

    protected override void OnUpgrade()
    {
        EnergyCost.UpgradeBy(-1);
    }
}
