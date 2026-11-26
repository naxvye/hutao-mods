using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using HuTao;
using HuTao.Combat;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace HuTao.Powers;

/// <summary>
/// 血梅香（敌人身上的层数型 debuff）。
/// 回合自动型：敌人回合开始时触发一次 —— 造成 层数×基础伤害 点不可格挡伤害，随后消耗 1 层。
/// 「立即触发 N 次」由 <see cref="HuTaoCmd.TriggerXueMeiXiang"/> 调用本方法实现。
/// 伤害加成管线（血梅香组新增）：
/// - 血梅渗透：玩家身上的基础伤害加算 buff，基础伤害 2 → (2+Amount)（用户确认：加的是基础伤害，3 层时 3×2 → 3×3）。
/// - 梅火积势：目标层数 > 阈值时 ×(1+增伤%)（增伤 50% 基础 / 100% 升级；Q7：叠加后小数向上取整）。
/// 结算公式：ceil(层数 × (基础伤害 + 渗透加成) × (1+增伤%)?).
/// 描述中的 {TotalDamage} 为实时动态变量（含全部加成，tooltip 渲染时求值）。
/// </summary>
[RegisterPower]
public sealed class XueMeiXiangPower : ModPowerTemplate
{
    // 血梅香基础伤害：每次触发造成 层数 × 基础伤害 点伤害。
    public const decimal BaseDamage = 2m;

    public override PowerType Type => PowerType.Debuff;

    public override PowerStackType StackType => PowerStackType.Counter;

    public override string? CustomIconPath => $"{Entry.ResPath}/images/powers/xue_mei_xiang.png";

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new TotalDamageVar()
    ];

    /// <summary>
    /// 触发时的战斗状态引用：血梅香击杀敌人后，官方 RemoveCreature 会把死者的 CombatState 置 null
    /// （CombatState.cs RemoveCreature），此后 Owner.CombatState?.PlayerCreatures 拿不到玩家侧 Power
    /// （实测梅焰余生击杀结算因此静默失败）。在触发入口（敌人尚存活）缓存，供击杀后查找使用。
    /// </summary>
    private ICombatState? _combatStateAtTrigger;

    /// <summary>
    /// 触发一次：结算伤害并（默认）消耗 1 层。
    /// </summary>
    /// <param name="consume">是否消耗 1 层（血梅绽放传 false）。</param>
    /// <param name="allowFission">是否允许血梅裂变的额外触发（防递归）。</param>
    public async Task Trigger(bool consume = true, bool allowFission = true)
    {
        if (!Owner.IsAlive)
        {
            return;
        }

        // 敌人尚存活时缓存战斗状态（死亡后 Owner.CombatState 会被官方 RemoveCreature 置 null）。
        _combatStateAtTrigger = Owner.CombatState ?? _combatStateAtTrigger;

        // 元素反应（附着补充第 3 条 + 用户确认口径）：血梅香每次触发结算伤害时附加 1 层火元素，
        // 触发蒸发/融化时倍率放大本次血梅香伤害（向上取整）。倍率以 null 作用域记录并立即读取移除。
        decimal reactionMultiplier = 1m;
        // 取主玩家生物（胡桃）而非 PlayerCreatures 首个——后者可能命中幽幽等玩家侧召唤物。
        Creature? playerCreature = (_combatStateAtTrigger ?? Owner.CombatState)?.Players
            .Select(pl => pl.Creature)
            .FirstOrDefault(c => c != null && c.IsAlive);
        if (playerCreature != null && Owner.IsAlive)
        {
            await ElementCmd.ApplyElement(new ThrowingPlayerChoiceContext(), playerCreature, Owner,
                ElementType.Pyro, 1, null, null);
            reactionMultiplier = ReactionContext.Take(Owner, null);
        }

        decimal finalDamage = Math.Ceiling(ComputeDamage(Amount) * reactionMultiplier);

        // 成分明细日志：方便核对 伤害 = ceil(层数 × (基础 + 渗透) × 积势乘数 × 反应倍率) 的每一环。
        XueMeiShenTouPower? shenTou = FindPlayerPower<XueMeiShenTouPower>();
        MeiHuoJiShiPower? jiShi = FindPlayerPower<MeiHuoJiShiPower>();
        Entry.Logger.Info($"[血梅香] 触发: 目标={Owner.Name} 层数={Amount} 反应倍率={reactionMultiplier} 伤害={finalDamage} 消耗={consume}");

        await CreatureCmd.Damage(new ThrowingPlayerChoiceContext(), Owner, finalDamage,
            ValueProp.Unblockable | ValueProp.Unpowered, null, null);

        // 梅焰余生：血梅香伤害击杀敌人 → 结算奖励。
        if (!Owner.IsAlive)
        {
            // 注意：判定"是否最后一击"必须用缓存的战斗状态——Owner 是刚死的敌人，
            // 其 CombatState 已被官方 RemoveCreature 置 null，用它会永远误判 combatEnding=True。
            // 用 CombatState.Enemies 直查敌方列表（GetOpponentsOf 依赖 Side 枚举语义，不可靠）。
            ICombatState? combatState = _combatStateAtTrigger ?? Owner.CombatState;
            bool combatEnding = combatState == null
                || !combatState.Enemies.Any(opponent => opponent.IsAlive);
            // 梅焰余生可叠加（Instanced）：打出多张会生成多个独立实例，逐一结算（每实例各发一份奖励）。
            // 最后一击（无存活敌人）时战斗即将结束，奖励命令会被回合结束流程取消（实测丢失）——
            // 仅置标记（纯字段写入），战斗结束钩子 AfterCombatEnd 内补发生命上限与元素能量。
            foreach (MeiYanYuShengPower yuSheng in FindPlayerPowers<MeiYanYuShengPower>().ToList())
            {
                if (combatEnding)
                {
                    yuSheng.MarkPendingLastKillReward();
                }
                else
                {
                    await yuSheng.OnXueMeiXiangKill();
                }
            }
        }

        if (consume && Owner.IsAlive && Amount > 0)
        {
            await PowerCmd.Decrement(this);
        }

        // 血梅裂变：每次触发时额外触发 Amount 次（打出多张可叠加），额外触发同样消耗 1 层
        // （Q3-B；整场战斗有效）。层数已被消耗至 0（power 被移除）或目标死亡时停止。
        if (allowFission && Owner.IsAlive && Owner.GetPower<XueMeiXiangPower>() != null)
        {
            int extraTriggers = FindPlayerPower<XueMeiLieBianPower>()?.Amount ?? 0;
            for (int i = 0; i < extraTriggers && Owner.IsAlive && Owner.GetPower<XueMeiXiangPower>() != null; i++)
            {
                await Trigger(consume: true, allowFission: false);
            }
        }

        // 梅魂循环：每次触发计一次（每战斗回合最多生效 1 次）。
        FindPlayerPower<MeiHunXunHuanPower>()?.OnXueMeiXiangTriggered();
    }

    public override async Task AfterSideTurnStart(CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        if (participants.Contains(Owner))
        {
            // 控梅术：血梅香不再自动触发（立即触发类效果不受影响，2026-11-23 用户确认）。
            if (FindPlayerPower<KongMeiShuPower>() != null)
            {
                return;
            }
            await Trigger();
        }
    }

    /// <summary>
    /// 当前层数下一次触发的伤害（含血梅渗透/梅火积势加成与元素反应倍率预览，向上取整）。
    /// 供 TotalDamageVar 动态求值，与 Trigger 实际结算保持同一公式：
    /// 反应倍率用 TryPreviewReactionMultiplier 模拟"附加 1 层火"（只读、不改状态），与实际结算口径一致。
    /// </summary>
    internal decimal ComputeLiveDamage()
    {
        decimal damage = ComputeDamage(Amount);
        Creature? playerCreature = Owner.CombatState?.Players
            .Select(pl => pl.Creature)
            .FirstOrDefault(c => c != null && c.IsAlive);
        if (playerCreature != null && Owner.IsAlive)
        {
            decimal? multiplier = ElementCmd.TryPreviewReactionMultiplier(playerCreature, Owner, ElementType.Pyro, 1);
            if (multiplier > 1m)
            {
                damage = Math.Ceiling(damage * multiplier.Value);
            }
        }
        return damage;
    }

    private decimal ComputeDamage(int amount)
    {
        // 血梅渗透：提高基础伤害（2 → 2+Amount），随层数相乘而非固定加算。
        decimal perStackDamage = BaseDamage + (FindPlayerPower<XueMeiShenTouPower>()?.Amount ?? 0);
        decimal result = amount * perStackDamage;
        MeiHuoJiShiPower? jiShi = FindPlayerPower<MeiHuoJiShiPower>();
        if (jiShi != null && amount > jiShi.Amount)
        {
            result *= jiShi.DamageMultiplier;
        }
        return Math.Ceiling(result);
    }

    /// <summary>查找玩家阵营身上（胡桃）的指定 Power；血梅香的 Owner 是敌人，加成来源均挂在玩家侧。
    /// 优先用触发时缓存的战斗状态——击杀后 Owner.CombatState 会被官方 RemoveCreature 置 null。</summary>
    private T? FindPlayerPower<T>() where T : PowerModel
    {
        return (_combatStateAtTrigger ?? Owner.CombatState)?.PlayerCreatures
            .Select(c => c.GetPower<T>())
            .FirstOrDefault(p => p != null);
    }

    /// <summary>查找玩家阵营身上（胡桃）指定 Power 的全部实例（梅焰余生为 Instanced 可叠加）。</summary>
    private IEnumerable<T> FindPlayerPowers<T>() where T : PowerModel
    {
        return (_combatStateAtTrigger ?? Owner.CombatState)?.PlayerCreatures
            .SelectMany(c => c.GetPowerInstances<T>())
            ?? [];
    }

    /// <summary>
    /// TotalDamage 动态变量：实时显示 含加成的一次触发伤害。
    /// 注意：power tooltip 的 {TotalDamage} 为不带 :diff() 的普通占位符，SmartFormat 默认走
    /// ToString()（返回 BaseValue），因此必须同时重写 ToString() 与 GetBaseValueForIConvertible()
    /// 两条求值路径，缺一会退化为 BaseValue（曾导致 3 层只显示 2 点）。
    /// </summary>
    private sealed class TotalDamageVar : DynamicVar
    {
        public TotalDamageVar() : base("TotalDamage", 2m)
        {
        }

        private decimal LiveValue => _owner is XueMeiXiangPower power
            ? power.ComputeLiveDamage()
            : BaseValue;

        public override string ToString()
        {
            return ((int)LiveValue).ToString();
        }

        protected override decimal GetBaseValueForIConvertible()
        {
            return LiveValue;
        }
    }
}
