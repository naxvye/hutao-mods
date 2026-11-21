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
/// 融化增幅：本回合内，火属性伤害触发【融化】时，倍率提升至 {Multiplier}（基础 3）。
/// 同回合多张打出取最大值不叠加。升级：倍率 3→4。
/// </summary>
[RegisterCard(typeof(HuTaoCardPool))]
public sealed class RongHuaZengFu : ModCardTemplate
{
    private const int BaseEnergyCost = 1;
    private const decimal BaseMultiplier = 3m;
    private const decimal UpgradeMultiplierBonus = 1m;

    public RongHuaZengFu() : base(BaseEnergyCost, CardType.Skill, CardRarity.Rare, TargetType.Self, true)
    {
    }

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar("Multiplier", BaseMultiplier)
    ];

    protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
        [HuTaoHoverTips.Melt];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        RongHuaZengFuPower? power = await PowerCmd.Apply<RongHuaZengFuPower>(
            choiceContext, Owner.Creature, 1, null, cardPlay.Card);
        if (power != null)
        {
            power.Multiplier = DynamicVars["Multiplier"].BaseValue;
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars["Multiplier"].UpgradeValueBy(UpgradeMultiplierBonus);
    }
}
