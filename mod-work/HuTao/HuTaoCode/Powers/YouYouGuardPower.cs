using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace HuTao.Powers;

/// <summary>
/// 幽幽的守护之力（DieForYouPower 的幽幽变体）。
/// 把主人受到的未格挡攻击伤害重定向到幽幽自身：
/// - 玩家有格挡：格挡先吸收，溢出部分由幽幽承担
/// - 玩家无格挡：伤害全部由幽幽承担
/// 幽幽死亡（灵体态）时不重定向，且死亡生物天然不可被选中 —— 即灵体态语义。
/// 本 power 经 PowerCmd.Apply&lt;T&gt; 直接施加，不做内容注册（无本地化需求，对玩家不可见）。
/// </summary>
public sealed class YouYouGuardPower : PowerModel
{
    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Single;

    public override bool ShouldPlayVfx => false;

    public override Creature ModifyUnblockedDamageTarget(Creature target, decimal _, ValueProp props, Creature? __)
    {
        // 只重定向打向主人的伤害。
        if (target != Owner.PetOwner?.Creature)
        {
            return target;
        }
        // 幽幽已死亡（灵体态）时不承担。
        if (Owner.IsDead)
        {
            return target;
        }
        // 只重定向带来源的攻击伤害。
        if (!props.IsPoweredAttack())
        {
            return target;
        }
        return Owner;
    }

    /// <summary>
    /// 幽幽死亡后仍驻留战场（灵体态），等待再次实体化。
    /// </summary>
    public override bool ShouldAllowHitting(Creature creature)
    {
        return creature.IsAlive;
    }

    public override bool ShouldCreatureBeRemovedFromCombatAfterDeath(Creature creature)
    {
        if (creature != Owner)
        {
            return true;
        }
        return false;
    }

    public override bool ShouldPowerBeRemovedAfterOwnerDeath()
    {
        return false;
    }
}
