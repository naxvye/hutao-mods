using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using HuTao.Characters;
using HuTao.Powers;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace HuTao.Cards;

/// <summary>
/// 控梅术（罕见能力）：血梅香不再自动触发；每次对敌人造成伤害时附加全场血梅香总层数的伤害。
/// 效果载体为 KongMeiShuPower（ModifyDamageAdditive 接入伤害管线，牌面实时显示加成；
/// 血梅香的禁自动触发在 XueMeiXiangPower.AfterSideTurnStart 内检查）。
/// 立即触发类效果（血梅绽放等）不受影响（2026-11-23 用户确认）。
/// 升级：费用 2→1。
/// </summary>
[RegisterCard(typeof(HuTaoCardPool))]
public sealed class KongMeiShu : ModCardTemplate
{
    private const int BaseEnergyCost = 2;

    public KongMeiShu() : base(BaseEnergyCost, CardType.Power, CardRarity.Uncommon, TargetType.Self, true)
    {
    }

    // 自定义关键词（卡面悬停显示词条解释）。
    protected override IEnumerable<IHoverTip> AdditionalHoverTips => [HuTaoHoverTips.XueMei];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<KongMeiShuPower>(choiceContext, Owner.Creature, 1, Owner.Creature, cardPlay.Card);
    }

    protected override void OnUpgrade()
    {
        EnergyCost.UpgradeBy(-1);
    }
}
