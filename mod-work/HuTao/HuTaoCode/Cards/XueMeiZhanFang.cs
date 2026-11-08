using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using HuTao.Characters;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace HuTao.Cards;

/// <summary>
/// 血梅绽放：立即触发 {TriggerCount} 次【血梅香】伤害，且不消耗【血梅香】层数。
/// 升级：触发次数 2→3（2026-11-08 调整）。
/// </summary>
[RegisterCard(typeof(HuTaoCardPool))]
public sealed class XueMeiZhanFang : ModCardTemplate
{
    private const int BaseEnergyCost = 1;
    private const decimal BaseTriggerCount = 2m;

    public XueMeiZhanFang() : base(BaseEnergyCost, CardType.Skill, CardRarity.Rare, TargetType.AnyEnemy, true)
    {
    }

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar("TriggerCount", BaseTriggerCount)
    ];

    public override CardAssetProfile AssetProfile => new(
        PortraitPath: $"{Entry.ResPath}/images/cards/{GetType().Name}.png");

    protected override IEnumerable<IHoverTip> AdditionalHoverTips => [HuTaoHoverTips.XueMei];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target, "cardPlay.Target");

        int times = (int)DynamicVars["TriggerCount"].BaseValue;
        await HuTaoCmd.TriggerXueMeiXiang(cardPlay.Target, times, consume: false);
    }

    protected override void OnUpgrade()
    {
        DynamicVars["TriggerCount"].UpgradeValueBy(1m);
    }
}
