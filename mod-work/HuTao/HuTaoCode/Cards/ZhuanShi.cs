using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using HuTao.Characters;
using HuTao.Powers;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace HuTao.Cards;

/// <summary>
/// 转世：获得【转世】能力——每回合首次造成伤害时，将伤害转为格挡（伤害照常生效，额外获得等量格挡）。
/// 升级后：能量消耗 -1。
/// 能力效果由 power RebirthPower 承载（能力卡打出后离开牌堆，power 持续到战斗结束）。
/// 注意：PowerCmd.Apply 的 amount 为 0 时会直接跳过，故固定施加 1 层。
/// </summary>
// [TEST-DISABLED] 测试新卡期间临时移出卡池，测试完恢复
// [RegisterCard(typeof(HuTaoCardPool))]
public sealed class ZhuanShi : ModCardTemplate
{
    private const int BaseEnergyCost = 1;

    public ZhuanShi() : base(BaseEnergyCost, CardType.Power, CardRarity.Rare, TargetType.Self, true)
    {
    }

    public override CardAssetProfile AssetProfile => new(
        PortraitPath: $"{Entry.ResPath}/images/cards/{GetType().Name}.png");

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<RebirthPower>(choiceContext, Owner.Creature, 1, Owner.Creature, cardPlay.Card);
    }

    protected override void OnUpgrade()
    {
        EnergyCost.UpgradeBy(-1);
    }
}
