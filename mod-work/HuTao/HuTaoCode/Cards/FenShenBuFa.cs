using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;
using HuTao.Characters;
using HuTao.Powers;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace HuTao.Cards;

/// <summary>
/// 焚身步法：获得 {Block} 点格挡；
/// 若处于蝶引状态，获得 2 点攻击力（持续到战斗结束，蝶引结束不回收）。
/// </summary>
// [TEST-DISABLED] 测试新卡期间临时移出卡池，测试完恢复
// [RegisterCard(typeof(HuTaoCardPool))]
public sealed class FenShenBuFa : ModCardTemplate
{
    private const int BaseEnergyCost = 1;
    private const decimal BaseBlock = 6m;
    private const decimal UpgradeBlockBonus = 3m;
    private const decimal BaseDieYinAtkGain = 2m;
    private const decimal UpgradeAtkGainBonus = 1m;

    public override bool GainsBlock => true;

    public FenShenBuFa() : base(BaseEnergyCost, CardType.Skill, CardRarity.Common, TargetType.Self, true)
    {
    }

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new BlockVar(BaseBlock, ValueProp.Move),
        new DynamicVar("AtkGain", BaseDieYinAtkGain)
    ];

    public override CardAssetProfile AssetProfile => new(
        PortraitPath: $"{Entry.ResPath}/images/cards/{GetType().Name}.png");

    // 自定义关键词（卡面悬停显示词条解释）。
    protected override IEnumerable<IHoverTip> AdditionalHoverTips => [HuTaoHoverTips.DieYin, HuTaoHoverTips.Atk];

    protected override HashSet<CardTag> CanonicalTags => new() { CardTag.Defend };

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, cardPlay);
        if (Owner.Creature.GetPower<DieYinPower>() != null)
        {
            // 攻击力施加量受「买一送一」加成（四舍五入）。
            await PowerCmd.Apply<HuTaoAtkPower>(choiceContext, Owner.Creature,
                HuTaoCmd.BoostCardGain(Owner.Creature, (int)DynamicVars["AtkGain"].BaseValue), Owner.Creature, cardPlay.Card);
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Block.UpgradeValueBy(UpgradeBlockBonus);
        DynamicVars["AtkGain"].UpgradeValueBy(UpgradeAtkGainBonus);
    }
}
