using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace HuTao.Powers;

/// <summary>
/// 二碑半价（能力「二碑半价」的效果载体）：本回合内，打出第二张相同的牌时，其费用减少 50%×层数（上限 100%）。
/// 计数按卡牌 C# 类型（同名卡升级前后同类型）在本回合内的打出次数，玩家回合开始时清零（不跨回合）。
/// 本次打出前已打出奇数次（即本次为第 2/4/6…张）时按层数减免：floor(费用 - 50%×min(层数,2)×费用)
/// ——1 层：1费→0、2费→1、3费→1；2 层：减 100%（→0）；3 层及以上仍为 100% 上限（2026-12-16 用户确认）。
/// 合并叠加（2026-12-16）：去掉 Instanced，多张合并为单图标（Counter 层数=张数），按层数提高减免比例。
/// </summary>
[RegisterPower]
public sealed class ErBeiBanJiaPower : ModPowerTemplate
{
    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    public override string? CustomIconPath => $"{Entry.ResPath}/images/powers/er_bei_ban_jia.png";

    /// <summary>本回合内各卡牌类型（同名卡）已打出的次数，玩家回合开始清零。</summary>
    private readonly Dictionary<Type, int> _playedCountsThisTurn = new();

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DiscountVar()
    ];

    public override bool TryModifyEnergyCostInCombat(CardModel card, decimal originalCost, out decimal modifiedCost)
    {
        modifiedCost = originalCost;
        if (card.Owner?.Creature != Owner || originalCost <= 0m)
        {
            return false;
        }

        // 本次打出前已打出奇数次 → 本次为第 2/4/6…张 → 费用减少 50%×min(层数,2)（上限 100%，向下取整）。
        if (_playedCountsThisTurn.TryGetValue(card.GetType(), out int count) && count % 2 == 1)
        {
            decimal discountRate = 0.5m * Math.Min(Amount, 2);
            modifiedCost = Math.Floor(originalCost * (1m - discountRate));
            if (modifiedCost >= originalCost)
            {
                return false;
            }
            return true;
        }

        return false;
    }

    /// <summary>费用减免百分比（tooltip 动态显示：50%×min(层数,2)，同燃血仪式 LiveValue 模式）。</summary>
    private sealed class DiscountVar : DynamicVar
    {
        public DiscountVar() : base("Discount", 50m)
        {
        }

        private decimal LiveValue => _owner is ErBeiBanJiaPower power ? 50m * Math.Min(power.Amount, 2) : BaseValue;

        public override string ToString()
        {
            return ((int)LiveValue).ToString();
        }

        protected override decimal GetBaseValueForIConvertible()
        {
            return LiveValue;
        }
    }

    public override Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (cardPlay.Card?.Owner?.Creature == Owner)
        {
            Type cardType = cardPlay.Card.GetType();
            _playedCountsThisTurn[cardType] = _playedCountsThisTurn.GetValueOrDefault(cardType) + 1;
        }
        return Task.CompletedTask;
    }

    public override Task AfterSideTurnStart(CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        // 不跨回合：玩家回合开始清零计数。
        if (side == CombatSide.Player && participants.Contains(Owner))
        {
            _playedCountsThisTurn.Clear();
        }
        return Task.CompletedTask;
    }
}
