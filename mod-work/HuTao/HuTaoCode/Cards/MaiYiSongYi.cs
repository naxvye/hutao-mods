using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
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
/// 买一送一（远古能力）：获得【买一送一】——从卡牌中获得的攻击力与力量提高 50%（升级 100%）。
/// 仅影响卡牌打出时直接施加的攻击力/力量（焚身步法、虚空烈焰、蝶引来生；幽幽等非卡牌来源不放大）。
/// 远古卡不进入常规战斗奖励，经古卷遗物（DustyTome）等远古事件获得；
/// 卡池中存在远古卡也是远古遗民（Darv）事件古卷选项正常生成的前提。
/// </summary>
[RegisterCard(typeof(HuTaoCardPool))]
public sealed class MaiYiSongYi : ModCardTemplate
{
    private const int BaseEnergyCost = 1;
    private const decimal BaseBonusPercent = 50m;
    private const decimal UpgradeBonusBonus = 50m;

    public MaiYiSongYi() : base(BaseEnergyCost, CardType.Power, CardRarity.Ancient, TargetType.Self, true)
    {
    }

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar("BonusPercent", BaseBonusPercent)
    ];

    public override CardAssetProfile AssetProfile => new(
        PortraitPath: $"{Entry.ResPath}/images/cards/{GetType().Name}.png");

    // 自定义关键词（卡面悬停显示词条解释）。
    protected override IEnumerable<IHoverTip> AdditionalHoverTips => [HuTaoHoverTips.Atk];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<MaiYiSongYiPower>(
            choiceContext, Owner.Creature, (int)DynamicVars["BonusPercent"].BaseValue, Owner.Creature, cardPlay.Card);
    }

    protected override void OnUpgrade()
    {
        // 提升幅度 50% → 100%。
        DynamicVars["BonusPercent"].UpgradeValueBy(UpgradeBonusBonus);
    }
}
