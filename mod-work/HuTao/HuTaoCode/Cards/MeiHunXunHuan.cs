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
/// 梅魂循环（能力）：触发【血梅香】时，下回合回复 1 点能量（每战斗回合 1 次）。
/// 触发逻辑在 MeiHunXunHuanPower 内（由 XueMeiXiangPower.Trigger 回调）。
/// 升级：费用 1→0。
/// </summary>
[RegisterCard(typeof(HuTaoCardPool))]
public sealed class MeiHunXunHuan : ModCardTemplate
{
    private const int BaseEnergyCost = 1;

    public MeiHunXunHuan() : base(BaseEnergyCost, CardType.Power, CardRarity.Uncommon, TargetType.Self, true)
    {
    }

    public override CardAssetProfile AssetProfile => new(
        PortraitPath: $"{Entry.ResPath}/images/cards/{GetType().Name}.png");

    protected override IEnumerable<IHoverTip> AdditionalHoverTips => [HuTaoHoverTips.XueMei];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<MeiHunXunHuanPower>(choiceContext, Owner.Creature, 1, Owner.Creature, cardPlay.Card);
    }

    protected override void OnUpgrade()
    {
        EnergyCost.UpgradeBy(-1);
    }
}
