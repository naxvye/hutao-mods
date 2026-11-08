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
/// 血梅裂变（能力）：每当【血梅香】触发时，额外触发一次；打出多张可叠加（2026-11-07）
/// （Q3-B：额外触发与正常触发相同，也消耗 1 层；触发逻辑在 XueMeiXiangPower.Trigger 内）。
/// 2026-11-05：去掉本回合限制（整场战斗有效），类型由技能改为能力。
/// 升级：费用 2→1。
/// </summary>
[RegisterCard(typeof(HuTaoCardPool))]
public sealed class XueMeiLieBian : ModCardTemplate
{
    private const int BaseEnergyCost = 2;

    public XueMeiLieBian() : base(BaseEnergyCost, CardType.Power, CardRarity.Rare, TargetType.Self, true)
    {
    }

    public override CardAssetProfile AssetProfile => new(
        PortraitPath: $"{Entry.ResPath}/images/cards/{GetType().Name}.png");

    protected override IEnumerable<IHoverTip> AdditionalHoverTips => [HuTaoHoverTips.XueMei];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<XueMeiLieBianPower>(choiceContext, Owner.Creature, 1, Owner.Creature, cardPlay.Card);
    }

    protected override void OnUpgrade()
    {
        EnergyCost.UpgradeBy(-1);
    }
}
