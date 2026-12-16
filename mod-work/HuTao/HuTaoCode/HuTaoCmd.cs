using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using HuTao.Powers;

namespace HuTao;

/// <summary>
/// 胡桃模组战斗命令助手：攻击力读取 / 卡牌效果失血统一入口 / 血梅香触发。
/// </summary>
public static class HuTaoCmd
{
    /// <summary>
    /// 读取玩家当前总攻击力（HuTaoAtkPower 层数）。
    /// </summary>
    public static int GetAtk(Player player)
    {
        return player.Creature.GetPowerAmount<HuTaoAtkPower>();
    }

    /// <summary>
    /// 「买一送一」加成换算：卡牌打出时直接施加的攻击力/力量，乘以 (1 + Amount/100)，
    /// 四舍五入（AwayFromZero）。无买一送一时原值返回。
    /// 幽幽等非卡牌来源不经过本方法（用户口径：不加成）。
    /// </summary>
    public static int BoostCardGain(Creature creature, int amount)
    {
        MaiYiSongYiPower? power = creature.GetPower<MaiYiSongYiPower>();
        if (power == null || amount <= 0)
        {
            return amount;
        }
        return (int)Math.Round(amount * (1m + power.Amount / 100m), MidpointRounding.AwayFromZero);
    }

    /// <summary>
    /// 卡牌效果导致玩家失去生命（不经过格挡）。
    /// 统一入口：先完成失去生命结算，再触发幽幽成长
    /// （遗物公式使用失血后的玩家生命值：ceil(4+12×(1-当前生命/最大生命))）。
    /// </summary>
    public static async Task LoseHpFromCard(PlayerChoiceContext choiceContext, Player player, int amount, CardModel? source, CardPlay? cardPlay)
    {
        if (amount <= 0)
        {
            return;
        }
        await CreatureCmd.Damage(choiceContext, player.Creature, amount,
            ValueProp.Unblockable | ValueProp.Unpowered, source, cardPlay);
        await YouYouCmd.OnPlayerLostHpFromCard(choiceContext, player);
    }

    /// <summary>
    /// 对目标立即触发 N 次血梅香。
    /// </summary>
    /// <param name="consume">每次触发是否消耗 1 层（血梅绽放传 false）。</param>
    public static async Task TriggerXueMeiXiang(Creature target, int times, bool consume = true)
    {
        XueMeiXiangPower? power = target.GetPower<XueMeiXiangPower>();
        if (power == null)
        {
            return;
        }
        for (int i = 0; i < times; i++)
        {
            if (!target.IsAlive)
            {
                return;
            }
            await power.Trigger(consume: consume);
        }
    }

    /// <summary>
    /// 施加血梅香的统一入口：所有卡牌/效果施加血梅香都必须经过本方法，
    /// 以便「血梅回响」（施加血梅香时抽牌）等触发型能力统一生效。
    /// </summary>
    public static async Task ApplyXueMeiXiang(PlayerChoiceContext choiceContext, Player player, Creature target, int stacks, CardModel? source, CardPlay? cardPlay)
    {
        if (stacks <= 0 || !target.IsAlive)
        {
            return;
        }
        // 施加者/卡牌来源以 cardPlay 为准（官方不安之灯 UnsettlingLamp 等遗物要求
        // applier == 玩家生物 且 cardSource != null 才把本次施加记为"卡牌施加的负面状态"；
        // 旧实现依赖 source 参数，多数卡牌传 null 导致 applier=null，遗物检测不到、无法翻倍）。
        await PowerCmd.Apply<XueMeiXiangPower>(choiceContext, target, stacks,
            cardPlay?.Card != null ? player.Creature : null, cardPlay?.Card);
        // 血梅回响：每次施加动作按回响层数抽牌（打出两张回响 = 每次施加抽 2 张）。
        int drawCount = player.Creature.GetPower<XueMeiHuiXiangPower>()?.Amount ?? 0;
        if (drawCount > 0)
        {
            await CardPileCmd.Draw(choiceContext, drawCount, player);
        }
    }
}
