using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using HuTao.Characters;
using HuTao.Powers;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace HuTao.Cards;

/// <summary>
/// 二碑半价（罕见能力）：本回合内，打出第二张相同的牌时，其费用减少 50%（向下取整）。
/// 效果载体为 ErBeiBanJiaPower（官方 TryModifyEnergyCostInCombat 钩子，BorrowedTimePower 先例）。
/// 口径（2026-12-05 用户确认）：按"本回合内该卡名打出次数"计数，不跨回合；本次打出为
/// 第 2/4/6…张（此前已打出奇数次）时触发减免。
/// 叠加（2026-12-16 用户确认）：多张合并为单图标按层数叠加——费用减少 50%×层数，上限 100%
/// （两张=100%，三张及以上仍 100%，不会 150%）；1 层：1费→0、2费→1、3费→1。
/// 升级：能力费用 1→0。
/// </summary>
[RegisterCard(typeof(HuTaoCardPool))]
public sealed class ErBeiBanJia : ModCardTemplate
{
    private const int BaseEnergyCost = 1;

    public ErBeiBanJia() : base(BaseEnergyCost, CardType.Power, CardRarity.Uncommon, TargetType.Self, true)
    {
    }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<ErBeiBanJiaPower>(choiceContext, Owner.Creature, 1, Owner.Creature, cardPlay.Card);
    }

    protected override void OnUpgrade()
    {
        EnergyCost.UpgradeBy(-1);
    }
}
