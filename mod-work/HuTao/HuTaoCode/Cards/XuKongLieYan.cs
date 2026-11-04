using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using HuTao.Characters;
using HuTao.Powers;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace HuTao.Cards;

/// <summary>
/// 虚空烈焰：获得 {Strength} 点力量（官方 StrengthPower，攻击牌伤害 +1/点）；
/// 若处于蝶引状态，额外获得 4 点攻击力。
/// 升级：力量 2→3，费用 2→1。
/// </summary>
// [TEST-DISABLED] 测试新卡期间临时移出卡池，测试完恢复
// [RegisterCard(typeof(HuTaoCardPool))]
public sealed class XuKongLieYan : ModCardTemplate
{
    private const int BaseEnergyCost = 2;
    private const decimal BaseStrength = 2m;
    private const int DieYinAtkGain = 4;

    public XuKongLieYan() : base(BaseEnergyCost, CardType.Power, CardRarity.Rare, TargetType.Self, true)
    {
    }

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar("Strength", BaseStrength)
    ];

    public override CardAssetProfile AssetProfile => new(
        PortraitPath: $"{Entry.ResPath}/images/cards/{GetType().Name}.png");

    // 自定义关键词（卡面悬停显示词条解释）。
    protected override IEnumerable<IHoverTip> AdditionalHoverTips => [HuTaoHoverTips.DieYin, HuTaoHoverTips.Atk];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        Creature creature = Owner.Creature;
        // 力量与攻击力施加量受「买一送一」加成（四舍五入）。
        int strength = HuTaoCmd.BoostCardGain(creature, (int)DynamicVars["Strength"].BaseValue);
        await PowerCmd.Apply<StrengthPower>(choiceContext, creature, strength, creature, cardPlay.Card);
        if (creature.GetPower<DieYinPower>() != null)
        {
            await PowerCmd.Apply<HuTaoAtkPower>(choiceContext, creature, HuTaoCmd.BoostCardGain(creature, DieYinAtkGain), creature, cardPlay.Card);
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars["Strength"].UpgradeValueBy(1m);
        EnergyCost.UpgradeBy(-1);
    }
}
