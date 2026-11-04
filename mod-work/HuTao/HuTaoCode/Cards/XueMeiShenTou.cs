using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using HuTao.Characters;
using HuTao.Powers;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace HuTao.Cards;

/// <summary>
/// 血梅渗透：本战斗回合【血梅香】伤害+{Bonus}（Q6-B：同时覆盖玩家回合手动引爆与该轮敌人回合自动触发，
/// 下一玩家回合开始时失效）。
/// 升级：+1 → +2。
/// </summary>
[RegisterCard(typeof(HuTaoCardPool))]
public sealed class XueMeiShenTou : ModCardTemplate
{
    private const int BaseEnergyCost = 1;
    private const decimal BaseBonus = 1m;

    public XueMeiShenTou() : base(BaseEnergyCost, CardType.Skill, CardRarity.Uncommon, TargetType.Self, true)
    {
    }

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar("Bonus", BaseBonus)
    ];

    public override CardAssetProfile AssetProfile => new(
        PortraitPath: $"{Entry.ResPath}/images/cards/{GetType().Name}.png");

    protected override IEnumerable<IHoverTip> AdditionalHoverTips => [HuTaoHoverTips.XueMei];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<XueMeiShenTouPower>(
            choiceContext, Owner.Creature, (int)DynamicVars["Bonus"].BaseValue, Owner.Creature, cardPlay.Card);
    }

    protected override void OnUpgrade()
    {
        DynamicVars["Bonus"].UpgradeValueBy(1m);
    }
}
