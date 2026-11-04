using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using HuTao.Characters;
using HuTao.Powers;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace HuTao.Cards;

/// <summary>
/// 梅落终局：立即触发所有敌人的全部【血梅香】（Q8-A：每个敌人触发次数 = 其身上层数）。
/// 本体无直接伤害，按用户确认做成技能牌（表格原标注"攻击"）。
/// 升级：费用 2→1。
/// </summary>
[RegisterCard(typeof(HuTaoCardPool))]
public sealed class MeiLuoZhongJu : ModCardTemplate
{
    private const int BaseEnergyCost = 2;

    public MeiLuoZhongJu() : base(BaseEnergyCost, CardType.Skill, CardRarity.Uncommon, TargetType.AllEnemies, true)
    {
    }

    public override CardAssetProfile AssetProfile => new(
        PortraitPath: $"{Entry.ResPath}/images/cards/{GetType().Name}.png");

    protected override IEnumerable<IHoverTip> AdditionalHoverTips => [HuTaoHoverTips.XueMei];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        // 快照敌人列表：触发血梅香可能击杀敌人（改动战斗集合），直接遍历会抛
        // "Collection was modified" 异常导致卡牌动作中断、卡面卡在屏幕中间。
        List<Creature> opponents = Owner.Creature.CombatState!.GetOpponentsOf(Owner.Creature).ToList();
        foreach (Creature opponent in opponents)
        {
            if (!opponent.IsAlive)
            {
                continue;
            }
            int stacks = opponent.GetPower<XueMeiXiangPower>()?.Amount ?? 0;
            if (stacks > 0)
            {
                await HuTaoCmd.TriggerXueMeiXiang(opponent, stacks);
            }
        }
    }

    protected override void OnUpgrade()
    {
        EnergyCost.UpgradeBy(-1);
    }
}
