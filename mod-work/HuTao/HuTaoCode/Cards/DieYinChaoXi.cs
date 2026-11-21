using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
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
/// 蝶引潮汐：抽 {DrawCount} 张牌，对所有敌人各消耗 1 层【水元素】（直接移除不触发反应，没有水元素也能抽牌）。
/// 升级：抽牌 1→2。
/// </summary>
[RegisterCard(typeof(HuTaoCardPool))]
public sealed class DieYinChaoXi : ModCardTemplate
{
    private const int BaseEnergyCost = 0;
    private const decimal BaseDrawCount = 1m;
    private const decimal UpgradeDrawBonus = 1m;

    public DieYinChaoXi() : base(BaseEnergyCost, CardType.Skill, CardRarity.Common, TargetType.Self, true)
    {
    }

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar("DrawCount", BaseDrawCount)
    ];

    protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
        [HuTaoHoverTips.Hydro];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        // 群体直接移除 1 层水元素（不触发反应）；遍历集合先快照（项目已知坑）。
        foreach (Creature enemy in Owner.Creature.CombatState!.GetOpponentsOf(Owner.Creature).ToList())
        {
            HydroPower? hydro = enemy.GetPower<HydroPower>();
            if (hydro != null && hydro.Amount > 0)
            {
                await PowerCmd.Decrement(hydro);
            }
        }
        await CardPileCmd.Draw(choiceContext, (int)DynamicVars["DrawCount"].BaseValue, Owner);
    }

    protected override void OnUpgrade()
    {
        DynamicVars["DrawCount"].UpgradeValueBy(UpgradeDrawBonus);
    }
}
