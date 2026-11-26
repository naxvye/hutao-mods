using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using HuTao.Combat;
using HuTao.Characters;
using HuTao.Powers;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace HuTao.Cards;

/// <summary>
/// 血梅印（普通技能）：对所有敌人施加 1 层【血梅香】。若本回合触发过反应，抽 1 张牌并获得 1 点能量。
/// "本回合"= 战斗回合（玩家回合 + 该轮敌人回合，与血梅渗透 Q6 口径一致），
/// 任意元素反应（蒸发/融化/超载/冻结/结晶/扩散/燃烧）均计数，由 ElementCmd 全局追踪。
/// 本卡自身的施加不触发反应（血梅香不是元素附着），判断的是打出前本回合已触发过的反应。
/// 升级：费用 1→0。
/// </summary>
[RegisterCard(typeof(HuTaoCardPool))]
public sealed class XueMeiYin : ModCardTemplate
{
    private const int BaseEnergyCost = 1;
    private const int BaseStacks = 1;
    private const int BaseDrawCount = 1;
    private const int ReactionEnergyGain = 1;

    public XueMeiYin() : base(BaseEnergyCost, CardType.Skill, CardRarity.Common, TargetType.AllEnemies, true)
    {
    }

    protected override IEnumerable<IHoverTip> AdditionalHoverTips => [HuTaoHoverTips.XueMei];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        foreach (Creature opponent in Owner.Creature.CombatState!.GetOpponentsOf(Owner.Creature))
        {
            await HuTaoCmd.ApplyXueMeiXiang(choiceContext, Owner, opponent, BaseStacks, this, cardPlay);
        }

        // 若本回合触发过反应：抽 1 张牌 + 获得 1 点能量（结算顺序：施加 → 判定 → 奖励）。
        if (ElementCmd.HasReactionTriggeredThisTurn)
        {
            await CardPileCmd.Draw(choiceContext, BaseDrawCount, Owner);
            await PlayerCmd.GainEnergy(ReactionEnergyGain, Owner);
        }
    }

    protected override void OnUpgrade()
    {
        EnergyCost.UpgradeBy(-1);
    }
}
