using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.UI;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Monsters;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using HuTao.Monsters;
using HuTao.Powers;

namespace HuTao;

/// <summary>
/// 幽幽相关战斗命令：召唤 / 查询 / 实体化成长。
/// 幽幽状态语义：不存在或死亡驻留 = 灵体态；存活 = 实体态。
/// </summary>
public static class YouYouCmd
{
    /// <summary>找到玩家的幽幽（无论生死），不存在返回 null。</summary>
    public static Creature? GetYouYou(Player player)
    {
        return player.Creature.CombatState!.Allies
            .FirstOrDefault(c => c.Monster is YouYou);
    }

    /// <summary>幽幽是否处于灵体态（已召唤但死亡驻留）。</summary>
    public static bool IsSpirit(Player player)
    {
        Creature? youYou = GetYouYou(player);
        return youYou != null && youYou.IsDead;
    }

    /// <summary>本回合是否已触发过"打牌扣血→幽幽成长"（遗物描述"每回合一次"）。</summary>
    private static bool _growthTriggeredThisTurn;

    /// <summary>玩家回合开始时调用（遗物钩子）：重置幽幽成长触发标记。</summary>
    public static void NotifyPlayerTurnStart()
    {
        _growthTriggeredThisTurn = false;
    }

    /// <summary>
    /// 召唤幽幽（战斗开始时由遗物调用）。已存在（含灵体态）时不重复召唤。
    /// 灵体态 = 创建后立即把生命与上限设为 0（死亡驻留，由 YouYouGuardPower 保证不被移出战场）。
    /// </summary>
    public static async Task Summon(PlayerChoiceContext choiceContext, Player player, AbstractModel? source)
    {
        if (GetYouYou(player) != null)
        {
            return;
        }
        Creature pet = await PlayerCmd.AddPet<YouYou>(player);
        await PowerCmd.Apply<YouYouGuardPower>(choiceContext, pet, 1m, null, source as CardModel);
        await CreatureCmd.SetMaxHp(pet, 0m);
        await CreatureCmd.SetCurrentHp(pet, 0m);
    }

    /// <summary>
    /// 卡牌效果导致玩家失去生命后，幽幽的成长结算（遗物描述公式，每回合最多触发一次）：
    /// 幽幽获得 ceil(玩家最大生命 × (A + A × (1 - 玩家当前生命/玩家最大生命))) 点生命上限，
    /// 当前生命值增加等量数值。比例 A 按遗物区分：升级遗物「幽幽」为 12%（满血 12%、空血 24%），
    /// 基础「护法幽灵」为 10%（满血 10%、空血 20%）（2026-11-05/11-23 调整）。
    /// 公式使用失血后的玩家生命值（调用方应先完成失去生命结算）。
    /// 注意：卡牌直接增加幽幽生命值的效果不走此入口，不受每回合一次限制。
    /// 灵体态（死亡驻留）时该结算同时使其复活（实体化：切实体贴图 + 恢复血条显示）。
    /// </summary>
    public static async Task OnPlayerLostHpFromCard(PlayerChoiceContext choiceContext, Player player)
    {
        Creature? youYou = GetYouYou(player);
        if (youYou == null)
        {
            return;
        }
        if (_growthTriggeredThisTurn)
        {
            return;
        }
        _growthTriggeredThisTurn = true;
        // 升级遗物「幽幽」将成长比例由 10% 提高至 12%。
        decimal rate = player.Relics.Any(relic => relic is Relics.YouYouRelic) ? 0.12m : 0.10m;
        decimal playerMax = player.Creature.MaxHp;
        decimal ratio = playerMax > 0 ? (decimal)player.Creature.CurrentHp / playerMax : 0m;
        int gain = (int)Math.Ceiling(playerMax * (rate + rate * (1m - ratio)));

        bool wasAlive = youYou.IsAlive;
        if (!wasAlive)
        {
            // 遗物描述：幽幽退回灵体状态时其最大生命值清零。
            // 在复活成长前显式重置（此处是正常命令上下文，非死亡结算内，安全），
            // 保证 GainMaxHp 的结果恰好等于公式值。
            await CreatureCmd.SetMaxHp(youYou, 0m);
        }
        // GainMaxHp 内部自带等额 Heal（上限+X 且当前生命+X），即描述的
        // "获得 X 点生命上限，当前生命值增加等量数值"——不要再额外调 Heal（会二次回血至满）。
        await CreatureCmd.GainMaxHp(youYou, gain);

        if (!wasAlive)
        {
            Monsters.YouYou.SetVisualState(youYou, alive: true);
            NCombatRoom.Instance?.GetCreatureNode(youYou)?.StartReviveAnim();

            // StartReviveAnim→AnimEnableUi 只补间血条 modulate，不覆盖 Visible/position 状态；
            // 幽幽死亡驻留期间血条可能处于任意隐藏组合，直接调 AnimateIn(FromHidden) 一次性恢复全部三层。
            NCreature? node = NCombatRoom.Instance?.GetCreatureNode(youYou);
            node?.GetNodeOrNull<NCreatureStateDisplay>("%HealthBar")?.AnimateIn(HealthBarAnimMode.FromHidden);
        }
    }
}
