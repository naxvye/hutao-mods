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
/// 融化增幅（能力牌）：【融化】反应倍率增加 {Multiplier}（基础 +1），效果持续整场战斗。
/// 不限方向（2026-11-25 用户确认）：火打冰 2→3（升级 3.5）、冰打火 1.5→2.5（升级 3）。
/// 可叠加（2026-11-25 用户确认）：重复打出按自身提升量累加（+1→+2→+3→…）。
/// 2026-12-16 调整：技能→能力牌，不再限制本回合内。
/// </summary>
[RegisterCard(typeof(HuTaoCardPool))]
public sealed class RongHuaZengFu : ModCardTemplate
{
    private const int BaseEnergyCost = 1;
    private const decimal BaseBonus = 1m;
    private const decimal UpgradeBonusBy = 0.5m;

    public RongHuaZengFu() : base(BaseEnergyCost, CardType.Power, CardRarity.Rare, TargetType.Self, true)
    {
    }

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        // ZengFuCardVar：支持小数显示（官方 DynamicVar.ToString 截断为整数）。
        new ZengFuCardVar(BaseBonus)
    ];

    protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
        [HuTaoHoverTips.Melt];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        RongHuaZengFuPower? power = await PowerCmd.Apply<RongHuaZengFuPower>(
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
