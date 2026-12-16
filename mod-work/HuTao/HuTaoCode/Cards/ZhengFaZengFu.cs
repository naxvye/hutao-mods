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
/// 蒸发增幅（能力牌）：【蒸发】反应倍率增加 {Multiplier}（基础 +0.5），效果持续整场战斗。
/// 不限方向（2026-11-25 用户确认）：水打火 2→2.5（升级 3）、火打水 1.5→2（升级 2.5）。
/// 可叠加（2026-11-25 用户确认）：重复打出按自身提升量累加（+0.5→+1→+1.5→…）。
/// 2026-12-16 调整：技能→能力牌，不再限制本回合内。
/// </summary>
[RegisterCard(typeof(HuTaoCardPool))]
public sealed class ZhengFaZengFu : ModCardTemplate
{
    private const int BaseEnergyCost = 1;
    private const decimal BaseBonus = 0.5m;
    private const decimal UpgradeBonusBy = 0.5m;

    public ZhengFaZengFu() : base(BaseEnergyCost, CardType.Power, CardRarity.Rare, TargetType.Self, true)
    {
    }

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        // ZengFuCardVar：支持小数显示（官方 DynamicVar.ToString 截断为整数）。
        new ZengFuCardVar(BaseBonus)
    ];

    protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
        [HuTaoHoverTips.Vaporize];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ZhengFaZengFuPower? power = await PowerCmd.Apply<ZhengFaZengFuPower>(
            choiceContext, Owner.Creature, 1, null, cardPlay.Card);
        if (power != null)
        {
            // 可叠加：累加本卡的倍率提升量（2026-11-25 用户确认，取代旧的"取最大值"口径 D3）。
            power.Bonus += DynamicVars["Multiplier"].BaseValue;
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars["Multiplier"].UpgradeValueBy(UpgradeBonusBy);
    }
}
