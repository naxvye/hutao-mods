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
/// 梅香护体（罕见技能，2026-12-08 调整：基础格挡 5→3、升级 7→5）：
/// 获得 {BaseBlock} 点格挡；场上每有 2 层血梅香额外获得 {PerGroup} 点格挡。
/// 全场求和口径（同残花终焰 Q4-A）：额外格挡 = floor(总层数/2) × PerGroup（例：5 层 → 额外 4 点）。
/// 卡面格挡实时预览（XueMeiGui LiveBlockVar 模式）：随层数/减益实时刷新。
/// </summary>
[RegisterCard(typeof(HuTaoCardPool))]
public sealed class MeiXiangHuTi : ModCardTemplate
{
    private const int BaseEnergyCost = 1;
    private const decimal BaseBlock = 3m;
    private const decimal BasePerGroup = 2m;

    public override bool GainsBlock => true;

    public MeiXiangHuTi() : base(BaseEnergyCost, CardType.Skill, CardRarity.Uncommon, TargetType.Self, true)
    {
    }

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar("BaseBlock", BaseBlock),
        new DynamicVar("PerGroup", BasePerGroup),
        new LiveBlockVar(this)
    ];

    protected override IEnumerable<IHoverTip> AdditionalHoverTips => [HuTaoHoverTips.XueMei];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        int totalStacks = GetTotalXueMeiStacks();
        int block = (int)DynamicVars["BaseBlock"].BaseValue
            + totalStacks / 2 * (int)DynamicVars["PerGroup"].BaseValue;
        if (block > 0)
        {
            await CreatureCmd.GainBlock(Owner.Creature, block, ValueProp.Move, cardPlay);
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars["BaseBlock"].UpgradeValueBy(2m);
        DynamicVars["PerGroup"].UpgradeValueBy(1m);
        // 同步实时变量的 BaseValue：图鉴卡 RunState/CombatState 均为 null 时 UpdateDynamicVarPreview
        // 直接 return，PreviewValue 恒等于构造时的 BaseValue，因此升级后需手动同步（图鉴升级卡显示 5）。
        // 必须走 UpgradeValueBy（而非直接赋 BaseValue）：直接赋值会经 ResetToBase 把 PreviewValue 与
        // EnchantedValue 拉平且不带 WasJustUpgraded 标记，升级预览不会绿色高亮。
        ((LiveBlockVar)DynamicVars["Block"]).UpgradeValueBy(2m);
    }

    private int GetTotalXueMeiStacks()
    {
        return Owner.Creature.CombatState!
            .GetOpponentsOf(Owner.Creature)
            .Sum(opponent => opponent.GetPower<XueMeiXiangPower>()?.Amount ?? 0);
    }

    /// <summary>
    /// 实时格挡预览变量：预览值 = 基础格挡 + floor(全场总层数/2) × 每 2 层格挡，
    /// 再经官方 ModifyBlock 预览钩子（脆弱等减格挡减益生效），层数变化时牌面实时刷新。
    /// 描述渲染双路径（ToString/GetBaseValueForIConvertible）同样直接按公式求值：
    /// 图鉴等非战斗上下文（CombatState == null）按 0 层计算，回退显示基础格挡（5/7），不再显示 0。
    /// </summary>
    private sealed class LiveBlockVar : BlockVar
    {
        private readonly MeiXiangHuTi _card;

        public LiveBlockVar(MeiXiangHuTi card) : base("Block", BaseBlock, ValueProp.Move)
        {
            _card = card;
        }

        private decimal ComputeValue()
        {
            decimal baseBlock = _card.DynamicVars["BaseBlock"].BaseValue;
            decimal perGroup = _card.DynamicVars["PerGroup"].BaseValue;
            int totalStacks = _card.CombatState?.GetOpponentsOf(_card.Owner.Creature)
                .Sum(opponent => opponent.GetPower<XueMeiXiangPower>()?.Amount ?? 0) ?? 0;
            return baseBlock + totalStacks / 2 * perGroup;
        }

        public override string ToString()
        {
            return ((int)ComputeValue()).ToString();
        }

        protected override decimal GetBaseValueForIConvertible()
        {
            return ComputeValue();
        }

        public override void UpdateCardPreview(CardModel card, CardPreviewMode previewMode, Creature? target, bool runGlobalHooks)
        {
            decimal block = ComputeValue();
            if (runGlobalHooks)
            {
                block = Hook.ModifyBlock(card.CombatState, card.Owner.Creature, block, Props, card, null, out _);
            }
            PreviewValue = block;
        }
    }
}
