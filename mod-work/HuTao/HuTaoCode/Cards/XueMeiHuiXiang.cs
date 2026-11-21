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
/// 血梅回响（能力）：施加【血梅香】时，按回响层数抽牌（可叠加，打出两张 = 每次施加抽 2 张）。
/// 触发逻辑在 HuTaoCmd.ApplyXueMeiXiang 统一施加入口内实现。
/// 升级：费用 1→0。
/// </summary>
// 恢复注册：商店固定生成 1 个能力栏位，卡池无能力牌会导致进商店抛异常卡死；
// 本能力仅在施加血梅香时抽牌，对反应组测试几乎无干扰。
[RegisterCard(typeof(HuTaoCardPool))]
public sealed class XueMeiHuiXiang : ModCardTemplate
{
    private const int BaseEnergyCost = 1;

    public XueMeiHuiXiang() : base(BaseEnergyCost, CardType.Power, CardRarity.Uncommon, TargetType.Self, true)
    {
    }

    protected override IEnumerable<IHoverTip> AdditionalHoverTips => [HuTaoHoverTips.XueMei];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<XueMeiHuiXiangPower>(choiceContext, Owner.Creature, 1, Owner.Creature, cardPlay.Card);
    }

    protected override void OnUpgrade()
    {
        EnergyCost.UpgradeBy(-1);
    }
}
