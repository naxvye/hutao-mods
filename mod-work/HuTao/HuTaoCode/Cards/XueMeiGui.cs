using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using HuTao.Characters;
using HuTao.Powers;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace HuTao.Cards;

/// <summary>
/// 血梅归：移除所有敌人身上的全部【血梅香】（Q5-A），获得 总层数 × {BlockPerStack} 点格挡。
/// 卡面格挡预览实时计算（<see cref="LiveBlockVar"/>）：先按当前全场总层数求值，
/// 再走官方 ModifyBlock 预览钩子（脆弱等减格挡减益生效），层数或减益变化时牌面实时刷新。
/// 升级：每层格挡 5→8。
/// </summary>
[RegisterCard(typeof(HuTaoCardPool))]
public sealed class XueMeiGui : ModCardTemplate
{
    private const int BaseEnergyCost = 1;
    private const decimal BaseBlockPerStack = 5m;

    public override bool GainsBlock => true;

    public XueMeiGui() : base(BaseEnergyCost, CardType.Skill, CardRarity.Common, TargetType.Self, true)
    {
    }

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar("BlockPerStack", BaseBlockPerStack),
        new LiveBlockVar()
    ];

    public override CardAssetProfile AssetProfile => new(
        PortraitPath: $"{Entry.ResPath}/images/cards/{GetType().Name}.png");

    protected override IEnumerable<IHoverTip> AdditionalHoverTips => [HuTaoHoverTips.XueMei];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        IReadOnlyList<Creature> opponents = Owner.Creature.CombatState!.GetOpponentsOf(Owner.Creature);

        // 先统计全场总层数，再统一移除。
        int totalStacks = opponents.Sum(opponent => opponent.GetPower<XueMeiXiangPower>()?.Amount ?? 0);
        if (totalStacks <= 0)
        {
            return;
        }
        foreach (Creature opponent in opponents)
        {
            if (opponent.GetPower<XueMeiXiangPower>() != null)
            {
                await PowerCmd.Remove<XueMeiXiangPower>(opponent);
            }
        }

        await CreatureCmd.GainBlock(Owner.Creature, totalStacks * (int)DynamicVars["BlockPerStack"].BaseValue, ValueProp.Move, cardPlay);
    }

    protected override void OnUpgrade()
    {
        DynamicVars["BlockPerStack"].UpgradeValueBy(3m);
    }

    /// <summary>
    /// 实时格挡预览变量：预览值 = 全场血梅香总层数 × 每层格挡，
    /// 再经官方 ModifyBlock 预览钩子（脆弱等减格挡减益生效），随层数/减益实时刷新。
    /// </summary>
    private sealed class LiveBlockVar : BlockVar
    {
        public LiveBlockVar() : base("Block", 0m, ValueProp.Move)
        {
        }

        public override void UpdateCardPreview(CardModel card, CardPreviewMode previewMode, Creature? target, bool runGlobalHooks)
        {
            decimal perStack = card.DynamicVars["BlockPerStack"].PreviewValue;
            int totalStacks = card.CombatState?.GetOpponentsOf(card.Owner.Creature)
                .Sum(opponent => opponent.GetPower<XueMeiXiangPower>()?.Amount ?? 0) ?? 0;
            decimal block = totalStacks * perStack;
            if (runGlobalHooks)
            {
                block = Hook.ModifyBlock(card.CombatState, card.Owner.Creature, block, Props, card, null, out _);
            }
            PreviewValue = block;
        }
    }
}
