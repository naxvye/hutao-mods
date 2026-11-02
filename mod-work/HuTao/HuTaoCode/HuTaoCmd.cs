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
    public static async Task TriggerXueMeiXiang(Creature target, int times)
    {
        XueMeiXiangPower? power = target.GetPower<XueMeiXiangPower>();
        if (power == null)
        {
            return;
        }
        for (int i = 0; i < times; i++)
        {
            await power.Trigger();
        }
    }
}
