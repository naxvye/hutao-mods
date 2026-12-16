using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using HuTao.Characters;
using HuTao.Combat;
using HuTao.Powers;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace HuTao.Cards;

/// <summary>
/// 水附魔：攻击的每段伤害附加1层水附着（2026-12-13 费用 1→0）。
/// 后触发的附着覆盖先触发的；来源到期后自动恢复先前附着（ElementInfusionState 双向覆盖栈）。
/// 升级：2 回合 → 3 回合。
/// </summary>
[RegisterCard(typeof(HuTaoCardPool))]
public sealed class ShuiFuMo : ModCardTemplate
{
    private const int BaseEnergyCost = 0;
    private const decimal BaseDuration = 2m;
    private const decimal UpgradeDurationBonus = 1m;

    public ShuiFuMo() : base(BaseEnergyCost, CardType.Skill, CardRarity.Uncommon, TargetType.Self, true)
    {
    }

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar("Duration", BaseDuration)
    ];

    protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
        [HuTaoHoverTips.Hydro];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<ShuiFuMoPower>(choiceContext, Owner.Creature,
            DynamicVars["Duration"].BaseValue, null, cardPlay.Card);
        // 武器附着栈：水附魔触发 → 水附着（覆盖先前的火附着；到期后自动回落）。
        // Power.Apply 在已有实例时只刷新层数不触发 AfterApplied，故在卡牌侧显式压栈保证覆盖顺序。
        ElementInfusionState.PushShuiFuMo();
    }

    protected override void OnUpgrade()
    {
        DynamicVars["Duration"].UpgradeValueBy(UpgradeDurationBonus);
    }
}
