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
/// 幽蝶替身（罕见技能，2026-12-08 调整：不再扣血）：获得 {BaseBlock} 点格挡，
/// 幽幽每有 2 点生命额外获得 {PerGroup} 点格挡（floor(幽幽当前生命/2) × PerGroup）。
/// 幽幽为灵体态（当前生命 0）或不存在时仅有基础格挡。
/// 卡面格挡实时预览（MeiXiangHuTi LiveBlockVar 同模式）；
/// 描述渲染双路径在图鉴等非战斗上下文按 0 生命计算，回退显示基础格挡（3）。
/// 升级：每 2 点生命额外格挡 1→2（基础 3 点不变）。
/// </summary>
[RegisterCard(typeof(HuTaoCardPool))]
public sealed class YouDieTiShen : ModCardTemplate
{
    private const int BaseEnergyCost = 1;
    private const decimal BaseBlock = 3m;
    private const decimal BasePerGroup = 1m;

    public override bool GainsBlock => true;

    public YouDieTiShen() : base(BaseEnergyCost, CardType.Skill, CardRarity.Uncommon, TargetType.Self, true)
    {
    }

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar("BaseBlock", BaseBlock),
        new DynamicVar("PerGroup", BasePerGroup),
        new LiveBlockVar(this)
    ];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        int block = (int)new LiveBlockVar(this).ComputeValue();
        if (block > 0)
        {
            await CreatureCmd.GainBlock(Owner.Creature, block, ValueProp.Move, cardPlay);
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars["PerGroup"].UpgradeValueBy(1m);
    }

    /// <summary>
    /// 实时格挡预览变量：预览值 = 基础格挡 + floor(幽幽当前生命/2) × 每 2 生命格挡，
    /// 再经官方 ModifyBlock 预览钩子（脆弱等减格挡减益生效）；
    /// 图鉴等非战斗上下文（CombatState == null）按幽幽 0 生命计算，回退显示基础格挡（3），不再显示 0。
    /// </summary>
    private sealed class LiveBlockVar : BlockVar
    {
        private readonly YouDieTiShen _card;

        public LiveBlockVar(YouDieTiShen card) : base("Block", BaseBlock, ValueProp.Move)
        {
            _card = card;
        }

        internal decimal ComputeValue()
        {
            decimal baseBlock = _card.DynamicVars["BaseBlock"].BaseValue;
            decimal perGroup = _card.DynamicVars["PerGroup"].BaseValue;
            Creature? youYou = _card.CombatState != null ? YouYouCmd.GetYouYou(_card.Owner) : null;
            int hp = youYou?.CurrentHp ?? 0;
            return baseBlock + hp / 2 * perGroup;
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
