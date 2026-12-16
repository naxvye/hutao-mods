using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using HuTao.Powers;

namespace HuTao.Combat;

/// <summary>
/// 元素系统统一入口：施加元素（附着 + 反应结算）/ 清除元素 / 敌方回合末（燃烧 + 自然衰减）。
/// 反应规则（用户确认口径）：
/// - 层数不够消耗时反应照样触发（倍率/效果不减），剩余附加量附着到敌人身上；
/// - 附加元素与多个共存附着元素反应时，按 火&gt;水&gt;雷&gt;冰&gt;草 优先级逐个结算，剩余附加量继续参与后续反应；
/// - 倍率反应每次伤害实例只应用一次（同一目标首次记录生效，口径 D1）；
/// - 超载/结晶/扩散按单位次数独立结算（口径 D2）；
/// - 燃烧在敌人回合末先结算后衰减：火层减半（向下取整），水/雷/冰/草各 -1。
/// </summary>
public static class ElementCmd
{
    /// <summary>超载固定伤害（可被格挡，不吃伤害加成与反应倍率）。</summary>
    public const decimal OverloadDamage = 3m;

    /// <summary>结晶每消耗 1 层玩家获得的格挡。</summary>
    public const decimal CrystallizeBlockPerStack = 5m;

    /// <summary>扩散对所有敌人施加的该元素层数。</summary>
    public const int SwirlAppliedStacks = 2;

    // ---------------------------------------------------------------- 施加元素统一入口

    /// <summary>
    /// 对目标施加元素：先按共存反应优先级逐个结算反应，剩余附加量附着到目标身上。
    /// 岩/风不附着，仅作为后手结算结晶/扩散。倍率反应的倍率记入 <see cref="ReactionContext"/>（绑定 cardPlay）。
    /// </summary>
    /// <param name="swirlDamageBase">
    /// 扩散伤害基数（风！专用）：风元素触发扩散时，对其余敌人各造成一次
    /// ceil(基数×倍率) 点固定伤害（触发蒸发/融化时倍率放大，每只敌人只结算一次）。
    /// </param>
    public static async Task ApplyElement(PlayerChoiceContext choiceContext, Creature player, Creature target,
        ElementType element, int stacks, CardModel? cardSource, CardPlay? cardPlay, decimal? swirlDamageBase = null)
    {
        if (stacks <= 0 || element == ElementType.None || !target.IsAlive)
        {
            return;
        }
        int remaining = await ResolveReactions(choiceContext, player, target, element, stacks, cardSource, cardPlay, swirlDamageBase);
        if (element.IsAttachable() && remaining > 0 && target.IsAlive)
        {
            await AddStacks(choiceContext, target, element, remaining, player, cardPlay?.Card);
        }
    }

    /// <summary>按 火&gt;水&gt;雷&gt;冰&gt;草 优先级遍历目标共存附着元素，逐个结算反应，返回剩余附加量。</summary>
    private static async Task<int> ResolveReactions(PlayerChoiceContext choiceContext, Creature player,
        Creature target, ElementType applied, int stacks, CardModel? cardSource, CardPlay? cardPlay,
        decimal? swirlDamageBase = null)
    {
        int remaining = stacks;
        foreach (ElementType attached in ElementTypes.AttachablePriority)
        {
            // 遍历体内反应可能造成伤害/击杀，每步检查目标存活（项目已知坑）
            if (remaining <= 0 || !target.IsAlive)
            {
                break;
            }
            if (attached == applied)
            {
                continue; // 同元素附加直接叠加，无反应（自然衰减由回合末统一处理）
            }
            ElementalReactionType reaction = ElementalReactionTable.Get(attached, applied);
            if (reaction is ElementalReactionType.None or ElementalReactionType.Coexist)
            {
                continue;
            }

            int attachedCost = ElementalReactionTable.GetAttachedCost(reaction, attached);
            int appliedCost = ElementalReactionTable.GetAppliedCost(reaction);
            bool multiplierRecorded = false;
            // 每个反应单位独立结算（口径 D2）；层数不够消耗也照常触发
            while (remaining > 0 && target.IsAlive && target.GetAttachAmount(attached) > 0)
            {
                int consumeAttached = Math.Min(attachedCost, target.GetAttachAmount(attached));
                int consumeApplied = Math.Min(appliedCost, remaining);
                await ConsumeAttached(choiceContext, target, attached, consumeAttached);
                remaining -= consumeApplied;

                // 血梅印联动：本战斗回合内触发过任意反应即置位（超载/冻结/结晶/扩散/蒸发/融化）。
                MarkReactionTriggered();

                // 倍率反应：首单位记录倍率（同一 ApplyElement 调用内首次生效，口径 D1）
                if ((reaction == ElementalReactionType.Vaporize || reaction == ElementalReactionType.Melt) && !multiplierRecorded)
                {
                    multiplierRecorded = true;
                    ReactionContext.Record(target, GetBoostedMultiplier(player, attached, applied, reaction), cardPlay);
                }
                await ResolveReactionEffect(choiceContext, player, target, attached, reaction, cardSource, cardPlay, swirlDamageBase);
            }
        }
        return remaining;
    }

    /// <summary>
    /// 查询反应倍率（含增幅卡加成）。**不限方向**（2026-11-25 用户确认）：无论附加元素是火/水/冰，
    /// 触发对应反应均吃增幅。结算倍率 = 基础倍率 + Power.Bonus 累计提升量
    /// （基础倍率：水打火 2 / 火打水 1.5 / 火打冰 2 / 冰打火 1.5；
    /// 蒸发增幅每张 +0.5 起、融化增幅每张 +1 起，升级版各 +0.5）。
    /// </summary>
    public static decimal GetBoostedMultiplier(Creature player, ElementType attached, ElementType applied,
        ElementalReactionType reaction)
    {
        decimal baseMultiplier = ElementalReactionTable.GetBaseMultiplier(attached, applied);
        if (reaction == ElementalReactionType.Vaporize)
        {
            ZhengFaZengFuPower? zhengFa = player.GetPower<ZhengFaZengFuPower>();
            if (zhengFa != null)
            {
                return baseMultiplier + zhengFa.Bonus;
            }
        }
        else if (reaction == ElementalReactionType.Melt)
        {
            RongHuaZengFuPower? rongHua = player.GetPower<RongHuaZengFuPower>();
            if (rongHua != null)
            {
                return baseMultiplier + rongHua.Bonus;
            }
        }
        return baseMultiplier;
    }

    /// <summary>单个反应单位的效果结算。</summary>
    private static async Task ResolveReactionEffect(PlayerChoiceContext choiceContext, Creature player,
        Creature target, ElementType attached, ElementalReactionType reaction, CardModel? cardSource, CardPlay? cardPlay,
        decimal? swirlDamageBase = null)
    {
        switch (reaction)
        {
            case ElementalReactionType.Overload:
            {
                // 超载：先造成固定伤害（可被格挡）→ 结算后判断：仍有格挡 → 清除格挡；无格挡 → 眩晕 1 回合。
                // 固定伤害不吃反应倍率（口径 D6）：抑制倍率查询，且不传 cardPlay。
                using (ReactionContext.Suppress())
                {
                    await CreatureCmd.Damage(choiceContext, target, OverloadDamage, ValueProp.Unpowered, player, cardSource, null);
                }
                if (target.IsAlive)
                {
                    if (target.Block > 0)
                    {
                        await CreatureCmd.LoseBlock(choiceContext, target, target.Block, player);
                    }
                    else
                    {
                        // 眩晕不叠加：已眩晕的敌人重复眩晕无额外效果（口径 D5）
                        await CreatureCmd.Stun(target);
                    }
                }
                break;
            }
            case ElementalReactionType.Frozen:
                // 冻结：眩晕 1 回合（口径 D5：与超载眩晕不叠加）
                if (target.IsAlive)
                {
                    await CreatureCmd.Stun(target);
                }
                break;
            case ElementalReactionType.Crystallize:
                // 结晶：每消耗 1 层岩，玩家获得 5 点格挡
                if (player.IsAlive)
                {
                    await CreatureCmd.GainBlock(player, CrystallizeBlockPerStack, (ValueProp)0, cardPlay);
                }
                break;
            case ElementalReactionType.Swirl:
            {
                // 扩散（风！口径）：相当于对其余敌人各"打出一张 基数伤害 并附加 2 层该附着元素"的卡——
                // - 只对其余敌人施加（排除本次附加目标：被风直接攻击的怪不再触发，控制强度）；
                // - 每只敌人只结算一次伤害：触发蒸发/融化时为 ceil(基数×倍率)，否则为基数（固定伤害，可被格挡）；
                // - 施加过程照常走反应管线（超载/冻结/结晶等自带效果自然生效）；
                // - 扩散施加的是火/水/雷/冰而非风，不会二次扩散，递归深度天然受限。
                ICombatState? combatState = player.CombatState;
                if (combatState == null)
                {
                    break;
                }
                foreach (Creature enemy in combatState.GetOpponentsOf(player).ToList())
                {
                    if (!enemy.IsAlive || enemy == target)
                    {
                        continue;
                    }
                    if (swirlDamageBase.HasValue)
                    {
                        // 扩散对该敌人施加 SwirlAppliedStacks 层，预览按同样的附加量模拟消耗
                        decimal? multiplier = TryPreviewReactionMultiplier(player, enemy, attached, SwirlAppliedStacks);
                        int damage = (int)Math.Ceiling(swirlDamageBase.Value * (multiplier ?? 1m));
                        if (damage > 0)
                        {
                            using (ReactionContext.Suppress())
                            {
                                await CreatureCmd.Damage(choiceContext, enemy, damage, ValueProp.Unpowered, player, cardSource, null);
                            }
                        }
                    }
                    if (enemy.IsAlive)
                    {
                        await ApplyElement(choiceContext, player, enemy, attached, SwirlAppliedStacks, cardSource, cardPlay);
                    }
                }
                break;
            }
        }
    }

    /// <summary>
    /// 卡面预览：模拟"现在用武器附着攻击该目标"会触发的首个倍率反应（口径更新：预览实时显示反应增伤）。
    /// 返回 null 表示不会触发蒸发/融化（倍率保持 1）。
    /// </summary>
    public static decimal? TryPreviewReactionMultiplier(Creature player, Creature target)
    {
        return TryPreviewReactionMultiplier(player, target, ElementInfusionState.GetActive(player));
    }

    /// <summary>模拟以 applied 元素附加到 target（身上已有附着）会触发的首个蒸发/融化倍率；无则返回 null。</summary>
    /// <remarks>
    /// 与 <see cref="ResolveReactions"/> 结算口径一致：按 火&gt;水&gt;雷&gt;冰&gt;草 优先级逐个模拟反应单位的
    /// 附加量消耗——排在前面的超载/冻结等效果反应会先消耗附加量，附加量耗尽后不会再触发后续倍率反应
    /// （例如敌人身上有雷+冰、附加 1 层火：超载先耗掉这 1 层火，融化不触发，预览不应显示 2 倍）。
    /// </remarks>
    /// <param name="appliedStacks">模拟的附加层数：武器攻击附加 1 层（默认）；风！扩散对其余敌人施加 2 层。</param>
    public static decimal? TryPreviewReactionMultiplier(Creature player, Creature target, ElementType? applied, int appliedStacks = 1)
    {
        if (applied == null)
        {
            return null;
        }
        int remaining = appliedStacks;
        foreach (ElementType attached in ElementTypes.AttachablePriority)
        {
            if (remaining <= 0)
            {
                return null; // 附加量已被前面的效果反应耗尽，不再有倍率反应
            }
            if (attached == applied)
            {
                continue; // 同元素叠加，无反应
            }
            int attachedRemaining = target.GetAttachAmount(attached);
            if (attachedRemaining <= 0)
            {
                continue; // 目标身上没有该附着
            }
            ElementalReactionType reaction = ElementalReactionTable.Get(attached, applied.Value);
            if (reaction is ElementalReactionType.None or ElementalReactionType.Coexist)
            {
                continue;
            }
            if (reaction is ElementalReactionType.Vaporize or ElementalReactionType.Melt)
            {
                // 首个倍率反应单位即生效（口径 D1），其倍率就是预览值
                return GetBoostedMultiplier(player, attached, applied.Value, reaction);
            }
            // 效果反应（超载/冻结/结晶/扩散）：逐单位模拟消耗（层数不足照样触发一个单位，与结算循环一致）
            while (remaining > 0 && attachedRemaining > 0)
            {
                remaining -= Math.Min(ElementalReactionTable.GetAppliedCost(reaction), remaining);
                attachedRemaining -= Math.Min(ElementalReactionTable.GetAttachedCost(reaction, attached), attachedRemaining);
            }
        }
        return null;
    }

    /// <summary>
    /// 逐段武器附着倍率模拟（2026-12-13 改版）：武器附着改为「每段伤害附加 1 层」，每段伤害前判定该段
    /// 是否触发蒸发/融化（倍率只作用于该段伤害），伤害结算后再附着。
    /// 按「逐段附加 1 层」的口径模拟 hitCount 段的倍率序列——每段附加量只有 1 层，最多结算一个反应单位
    /// （冻结等附加消耗 2 层的反应：层数不足照样触发，1 层附加量全额消耗）。
    /// 各段消耗在本地副本上累计，与 AfterAttack 逐段补加 1 层的实际结算轨迹一致。
    /// </summary>
    public static List<decimal> SimulateInfusionSequence(Creature player, Creature target, ElementType applied, int hitCount)
    {
        var multipliers = new List<decimal>();
        if (applied == ElementType.None || !applied.IsAttachable() || hitCount <= 0)
        {
            for (int i = 0; i < Math.Max(0, hitCount); i++)
            {
                multipliers.Add(1m);
            }
            return multipliers;
        }

        // 附着层数本地副本：各段消耗累计（同元素附加直接叠加无反应，不占附加量）。
        Dictionary<ElementType, int> attachedRemaining = new();
        foreach (ElementType element in ElementTypes.AttachablePriority)
        {
            attachedRemaining[element] = target.GetAttachAmount(element);
        }

        for (int hit = 0; hit < hitCount; hit++)
        {
            decimal multiplier = 1m;
            foreach (ElementType attached in ElementTypes.AttachablePriority)
            {
                if (attachedRemaining[attached] <= 0 || attached == applied)
                {
                    continue;
                }
                ElementalReactionType reaction = ElementalReactionTable.Get(attached, applied);
                if (reaction is ElementalReactionType.None or ElementalReactionType.Coexist)
                {
                    continue;
                }
                int consumeAttached = Math.Min(ElementalReactionTable.GetAttachedCost(reaction, attached), attachedRemaining[attached]);
                attachedRemaining[attached] -= consumeAttached;
                if ((reaction is ElementalReactionType.Vaporize or ElementalReactionType.Melt) && multiplier == 1m)
                {
                    multiplier = GetBoostedMultiplier(player, attached, applied, reaction);
                }
                break; // 1 层附加量只结算一个反应单位（与 ApplyElement(…, 1) 一致）
            }
            multipliers.Add(multiplier);
        }
        return multipliers;
    }

    // ---------------------------------------------------------------- 附着层数操作

    /// <summary>为目标叠加元素附着层数（无则注册对应 Power）。</summary>
    /// <remarks>
    /// applier/cardSource 用于官方遗物管线（不安之灯 UnsettlingLamp 翻倍"首次由卡牌施加的负面状态"：
    /// 要求 applier == 玩家生物 且 cardSource != null，否则施加动作对遗物不可见）。非卡牌来源（血梅香
    /// 触发时附带元素、武器附加等）保持 null，不参与遗物判定。
    /// </remarks>
    public static async Task AddStacks(PlayerChoiceContext choiceContext, Creature target, ElementType element, int stacks,
        Creature? applier = null, CardModel? cardSource = null)
    {
        if (!element.IsAttachable() || stacks <= 0 || !target.IsAlive)
        {
            return;
        }
        switch (element)
        {
            case ElementType.Pyro:
                await PowerCmd.Apply<PyroPower>(choiceContext, target, stacks, applier, cardSource);
                break;
            case ElementType.Hydro:
                await PowerCmd.Apply<HydroPower>(choiceContext, target, stacks, applier, cardSource);
                break;
            case ElementType.Electro:
                await PowerCmd.Apply<ElectroPower>(choiceContext, target, stacks, applier, cardSource);
                break;
            case ElementType.Cryo:
                await PowerCmd.Apply<CryoPower>(choiceContext, target, stacks, applier, cardSource);
                break;
            case ElementType.Dendro:
                await PowerCmd.Apply<DendroPower>(choiceContext, target, stacks, applier, cardSource);
                break;
        }
    }

    /// <summary>消耗目标身上某元素的附着层数（层数归 0 自动移除 Power）。</summary>
    private static async Task ConsumeAttached(PlayerChoiceContext choiceContext, Creature target, ElementType element, int amount)
    {
        if (amount <= 0)
        {
            return;
        }
        PowerModel? power = target.GetAttachPower(element);
        if (power != null)
        {
            await PowerCmd.ModifyAmount(choiceContext, power, -amount, null, null);
        }
    }

    /// <summary>直接移除目标身上的所有可附着元素（冰！专用：不触发反应）。</summary>
    public static async Task ClearAllElements(PlayerChoiceContext choiceContext, Creature target)
    {
        foreach (ElementType element in ElementTypes.AttachablePriority)
        {
            PowerModel? power = target.GetAttachPower(element);
            if (power != null)
            {
                await PowerCmd.Remove(power);
            }
        }
    }

    // ---------------------------------------------------------------- 敌方回合末结算

    /// <summary>
    /// 敌人回合末结算：先燃烧（火层×草层×2 点固定伤害，可被格挡），后自然衰减
    /// （火层数减半向下取整，水/雷/冰/草各 -1；层数归 0 移除 Power）。
    /// </summary>
    public static async Task OnEnemyTurnEnd(PlayerChoiceContext choiceContext, Creature enemy, Creature player)
    {
        if (!enemy.IsAlive)
        {
            return;
        }

        // 燃烧：火草共存时，敌人回合末造成 火层×草层×2 点伤害（固定值不吃加成/倍率，口径 D6）
        int pyroStacks = enemy.GetAttachAmount(ElementType.Pyro);
        int dendroStacks = enemy.GetAttachAmount(ElementType.Dendro);
        if (pyroStacks > 0 && dendroStacks > 0)
        {
            MarkReactionTriggered(); // 血梅印联动：燃烧也算"触发过反应"
            using (ReactionContext.Suppress())
            {
                await CreatureCmd.Damage(choiceContext, enemy, pyroStacks * dendroStacks * 2, ValueProp.Unpowered, player, null, null);
            }
        }
        if (!enemy.IsAlive)
        {
            return;
        }

        // 自然衰减：火减半（向下取整），其余 -1
        foreach (ElementType element in ElementTypes.AttachablePriority)
        {
            PowerModel? power = enemy.GetAttachPower(element);
            if (power == null)
            {
                continue;
            }
            if (element == ElementType.Pyro)
            {
                int halved = power.Amount / 2;
                int offset = halved - power.Amount;
                if (offset != 0)
                {
                    await PowerCmd.ModifyAmount(choiceContext, power, offset, null, null);
                }
            }
            else
            {
                await PowerCmd.Decrement(power);
            }
        }
    }

    // ---------------------------------------------------------------- 战斗生命周期

    /// <summary>战斗开始：清空跨战斗静态状态（反应上下文 / 武器附着栈）。</summary>
    public static void OnCombatStart()
    {
        ReactionContext.Clear();
        ElementInfusionState.Clear();
        ResetReactionTracker();
    }

    // ---------------------------------------------------------------- 反应触发追踪（血梅印）

    /// <summary>本战斗回合内是否触发过任意元素反应（血梅印"若本回合触发过反应"的条件）。</summary>
    private static bool _reactionTriggeredThisTurn;

    public static bool HasReactionTriggeredThisTurn => _reactionTriggeredThisTurn;

    /// <summary>置位"本回合触发过反应"（任意反应，含燃烧）。</summary>
    private static void MarkReactionTriggered() => _reactionTriggeredThisTurn = true;

    /// <summary>重置追踪（战斗开始 / 玩家回合开始——与 Q6 口径一致，"本回合"= 战斗回合）。</summary>
    public static void ResetReactionTracker() => _reactionTriggeredThisTurn = false;
}
