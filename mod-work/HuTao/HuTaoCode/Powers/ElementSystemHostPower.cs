using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using HuTao.Combat;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace HuTao.Powers;

/// <summary>
/// 元素系统战斗钩子宿主（隐藏 Power，战斗开始时挂玩家侧，无图标不显示）。
/// 统一承载：
/// - 攻击管线：武器附着逐段附加（2026-12-13 改版：每段伤害附加 1 层）——
///   ModifyAttackHitCount 记录本次攻击的段数与附着元素 →
///   ModifyDamageMultiplicative 逐段判定蒸发/融化（倍率只作用于该段伤害，按 ElementCmd.SimulateInfusionSequence 模拟序列）→
///   AfterAttack 伤害结算后按实际受击段数逐段补加 1 层附着（反应统一在攻击结束后结算）；
/// - 自带元素攻击牌（ISelfElementAttack）不走武器附着，仍走 ReactionContext（OnPlay 攻击前附加 + 首记录倍率）；
/// - 回合钩子：AfterSideTurnStart 重置雨帘剑"首次攻击"标志；AfterSideTurnEnd（敌方）燃烧 + 自然衰减。
/// </summary>
[RegisterPower]
public sealed class ElementSystemHostPower : ModPowerTemplate
{
    /// <summary>雨帘剑：本回合是否已触发过"首次攻击后施水"。</summary>
    private bool _yuLianJianTriggeredThisTurn;

    /// <summary>
    /// 本次攻击的逐段附着计划（ModifyAttackHitCount 记录，ModifyDamageMultiplicative 逐段消费倍率，
    /// AfterAttack 按实际受击段数补加附着后清空）。
    /// </summary>
    private sealed class PendingInfusion
    {
        public required CardPlay CardPlay;
        public required Creature Attacker;
        public required ElementType Element;
        public required int HitCount;
        public Dictionary<Creature, List<decimal>> Sequences = new();
        public Dictionary<Creature, int> HitIndex = new();

        /// <summary>
        /// 取该目标当前段的倍率（惰性构建倍率序列：首段伤害计算时按当时附着状态模拟整段序列）。
        /// </summary>
        public decimal GetMultiplier(Creature target)
        {
            if (!Sequences.TryGetValue(target, out List<decimal>? sequence))
            {
                sequence = ElementCmd.SimulateInfusionSequence(Attacker, target, Element, HitCount);
                Sequences[target] = sequence;
            }
            int index = HitIndex.TryGetValue(target, out int value) ? value : 0;
            HitIndex[target] = index + 1;
            return index < sequence.Count ? sequence[index] : 1m;
        }
    }

    private PendingInfusion? _pendingInfusion;

    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Single;

    /// <summary>隐藏：仅作为钩子载体，不在状态栏显示。</summary>
    protected override bool IsVisibleInternal => false;

    public override Task BeforeCombatStart()
    {
        // 防御性清空跨战斗静态状态（正常路径由初始遗物在 BeforeCombatStart 调用 ElementCmd.OnCombatStart）。
        ElementCmd.OnCombatStart();
        return Task.CompletedTask;
    }

    // ---------------------------------------------------------------- 攻击管线

    /// <summary>
    /// 每次攻击命令恰好一次：记录逐段武器附着计划（段数取本钩子收敛后的最终值）。
    /// 倍率与附着动作分别在 ModifyDamageMultiplicative / AfterAttack 处理。
    /// </summary>
    public override int ModifyAttackHitCount(AttackCommand attack, int hitCount)
    {
        Creature? attacker = attack.Attacker;
        if (attack.CardPlay == null || attacker == null || attacker.Side != CombatSide.Player || attack.IsRandomlyTargeted)
        {
            return hitCount;
        }
        // 自带元素攻击牌（ISelfElementAttack）自带附加逻辑，不走武器附着。
        if (attack.CardPlay.Card is ISelfElementAttack)
        {
            return hitCount;
        }
        ElementType? infusion = ElementInfusionState.GetActive(attacker);
        if (infusion == null)
        {
            return hitCount;
        }
        _pendingInfusion = new PendingInfusion
        {
            CardPlay = attack.CardPlay,
            Attacker = attacker,
            Element = infusion.Value,
            HitCount = hitCount,
        };
        return hitCount;
    }

    /// <summary>
    /// 武器附着附加已从攻击前整体施加改为逐段（每段伤害 1 层），此处仅保留上下文防御性清理与
    /// 自带元素攻击牌的上下文保留（其 OnPlay 已在攻击前附加自带元素并记录倍率）。
    /// </summary>
    public override Task BeforeAttack(AttackCommand command)
    {
        // 自带元素攻击牌（ISelfElementAttack）：不清理上下文——其 OnPlay 已在攻击前附加
        // 自带元素并把倍率记入 ReactionContext（绑定 cardPlay），需保留至本命令的伤害结算；
        // 无残留风险：上一条命令的上下文已由 AfterAttack 清理（中断也会执行）。
        if (command.CardPlay?.Card is ISelfElementAttack)
        {
            return Task.CompletedTask;
        }

        // 入口先防御性清空（防上次攻击异常中断残留上下文）
        ReactionContext.Clear();
        return Task.CompletedTask;
    }

    /// <summary>
    /// 反应倍率应用：
    /// - 真实打出（cardPlay 非空）：校验传入 cardPlay 与 ReactionContext 绑定值匹配才应用（×倍率，向上取整）；
    /// - 卡面预览（cardPlay 为空）：动态模拟"现在攻击该目标"会触发的倍率反应，实时显示（口径更新）；
    /// - 超载/燃烧固定伤害不传 cardPlay 且结算期间处于 Suppress，且其 props 非 Move → 不会误吃倍率（口径 D6）。
    /// </summary>
    public override decimal ModifyDamageMultiplicative(Creature? target, decimal amount, ValueProp props,
        Creature? dealer, CardModel? cardSource, CardPlay? cardPlay)
    {
        if (ReactionContext.IsSuppressed)
        {
            return 1m;
        }
        if (target == null || dealer == null || dealer.Side != CombatSide.Player)
        {
            return 1m;
        }

        decimal multiplier;
        if (cardPlay != null)
        {
            if (_pendingInfusion is { } pending && pending.CardPlay == cardPlay && target != null)
            {
                // 逐段武器附着：本段倍率（每段独立判定蒸发/融化，倍率只作用于该段伤害）
                multiplier = pending.GetMultiplier(target);
            }
            else
            {
                // 真实打出：附加阶段记录的倍率（自带元素攻击牌等，同一 cardPlay 绑定）
                multiplier = ReactionContext.Peek(target, cardPlay);
            }
            if (multiplier <= 1m)
            {
                return 1m;
            }
        }
        else
        {
            // 卡面预览（cardPlay 为空）：仅对卡牌攻击伤害（Move 且非 Unpowered，血梅香/超载/燃烧均被排除）
            // 自带元素攻击牌（如安神秘法的火伤害）按其自带元素模拟；其余牌模拟武器附着；
            // 随机目标牌不显示（口径 D8）
            if (!props.IsPoweredAttack() || cardSource?.TargetType == TargetType.RandomEnemy)
            {
                return 1m;
            }
            decimal? preview;
            if (cardSource is ISelfElementAttack self)
            {
                ElementType? selfElement = self.SelfElement;
                if (selfElement == null)
                {
                    return 1m; // 自带元素不参与倍率预览（如雷！/风！，附加发生在伤害之后）
                }
                preview = ElementCmd.TryPreviewReactionMultiplier(dealer, target, selfElement, self.SelfElementStacks);
            }
            else
            {
                preview = ElementCmd.TryPreviewReactionMultiplier(dealer, target);
            }
            if (preview == null || preview <= 1m)
            {
                return 1m;
            }
            multiplier = preview.Value;
        }

        if (amount <= 0m)
        {
            return 1m;
        }
        // 官方管线最终对伤害做 (int) 截断（floor）。这里把倍率换算为等效倍率：
        // 使乘积恰好等于 ceil(amount × multiplier)，再对冲 decimal 除法在无限循环小数下
        // 的舍入方向风险（加微量 epsilon，保证截断结果仍为向上取整）。
        decimal ceiled = Math.Ceiling(amount * multiplier);
        return ceiled / amount + 0.0000001m;
    }

    /// <summary>
    /// 攻击结束（循环外，中断也会执行）：清理反应上下文；逐段武器附着补加；
    /// 触发雨帘剑（每回合首次）与冰冰冰（每次）施层。
    /// 施层目标取本次攻击实际受击者（含随机目标场景，比"可能目标"更准确）。
    /// </summary>
    public override async Task AfterAttack(PlayerChoiceContext choiceContext, AttackCommand command)
    {
        ReactionContext.Clear();

        Creature? attacker = command.Attacker;
        if (attacker == null || attacker.Side != CombatSide.Player)
        {
            return;
        }
        List<Creature> receivers = command.Results
            .SelectMany(hit => hit)
            .Select(result => result.Receiver)
            .Where(c => c.IsAlive && c.Side == CombatSide.Enemy)
            .Distinct()
            .ToList();

        // 逐段武器附着补加（2026-12-13 改版）：每段伤害后附加 1 层——倍率已在 ModifyDamageMultiplicative
        // 逐段应用，此处按实际受击段数逐段施加 1 层（与逐段模拟口径一致：层数不足也照常触发反应）。
        // 附着/反应统一在攻击结束后结算（伤害期间无读取附着的逻辑，结果等价）；被击杀的目标不再附着。
        if (_pendingInfusion is { } infusion && infusion.CardPlay == command.CardPlay && receivers.Count > 0)
        {
            _pendingInfusion = null;
            foreach (Creature receiver in receivers)
            {
                int hits = command.Results
                    .SelectMany(hit => hit)
                    .Count(result => result.Receiver == receiver);
                for (int i = 0; i < hits; i++)
                {
                    using (ReactionContext.Suppress())
                    {
                        await ElementCmd.ApplyElement(choiceContext, attacker, receiver,
                            infusion.Element, 1, command.CardPlay?.Card, command.CardPlay);
                    }
                }
            }
        }

        if (receivers.Count == 0)
        {
            return;
        }

        // 雨帘剑：每回合首次攻击后，对被攻击的敌人各 +2 层水（只对被攻击的敌人）
        if (!_yuLianJianTriggeredThisTurn && Owner.GetPower<YuLianJianPower>() != null)
        {
            _yuLianJianTriggeredThisTurn = true;
            foreach (Creature receiver in receivers)
            {
                await ElementCmd.ApplyElement(choiceContext, attacker, receiver,
                    ElementType.Hydro, 2, command.CardPlay?.Card, command.CardPlay);
            }
        }

        // 冰冰冰：每次攻击后，对被攻击的敌人各 +2 层冰
        if (Owner.GetPower<BingBingBingPower>() != null)
        {
            foreach (Creature receiver in receivers)
            {
                await ElementCmd.ApplyElement(choiceContext, attacker, receiver,
                    ElementType.Cryo, 2, command.CardPlay?.Card, command.CardPlay);
            }
        }
    }

    // ---------------------------------------------------------------- 回合钩子

    /// <summary>玩家回合开始：重置雨帘剑"首次攻击"标志 + 血梅印"本回合触发过反应"追踪。</summary>
    public override Task AfterSideTurnStart(CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        if (side == CombatSide.Player)
        {
            _yuLianJianTriggeredThisTurn = false;
            ElementCmd.ResetReactionTracker();
        }
        return Task.CompletedTask;
    }

    /// <summary>敌方回合结束：逐个敌人结算燃烧 → 自然衰减。</summary>
    public override async Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
    {
        if (side != CombatSide.Enemy)
        {
            return;
        }
        foreach (Creature enemy in participants.ToList())
        {
            if (!enemy.IsAlive)
            {
                continue;
            }
            await ElementCmd.OnEnemyTurnEnd(choiceContext, enemy, Owner);
        }
    }
}
