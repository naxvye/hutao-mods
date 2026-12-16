using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using HuTao.Characters;
using HuTao.Powers;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace HuTao.Cards;

/// <summary>
/// 血梅引燃（罕见攻击）：消耗敌人身上的所有【血梅香】，造成 层数 × {DamageMult} 点伤害。
/// 口径（2026-12-05 用户确认 Q5-A）：走攻击管线（可被格挡、吃力量/攻击力、吃火附着反应倍率）；
/// "消耗" = 移除全部层数（不算触发，不联动血梅回响/梅魂循环/裂变，同血梅归口径）；
/// 先移除层数再结算伤害（避免击杀后战斗状态被清空导致移除失败），伤害值按移除前层数计算；
/// 目标无血梅香时正常打出但无伤害。
/// 卡面 {Damage} 实时显示 选中目标层数×倍率，再走官方 ModifyDamage 预览钩子（CanHuaZhongYan 单体变体）。
/// 升级：倍率 ×4 → ×6。
/// </summary>
[RegisterCard(typeof(HuTaoCardPool))]
public sealed class XueMeiYinRan : ModCardTemplate
{
    private const int BaseEnergyCost = 1;
    private const int BaseDamage = 0;
    private const decimal BaseDamageMult = 4m;

    public XueMeiYinRan() : base(BaseEnergyCost, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy, true)
    {
    }

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new LiveDamageVar(BaseDamage, ValueProp.Move),
        new DynamicVar("DamageMult", BaseDamageMult)
    ];

    protected override IEnumerable<IHoverTip> AdditionalHoverTips => [HuTaoHoverTips.XueMei];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target, "cardPlay.Target");

        // 消耗（移除全部）目标身上的血梅香层数，伤害按移除前层数计算。
        XueMeiXiangPower? power = cardPlay.Target.GetPower<XueMeiXiangPower>();
        int stacks = power?.Amount ?? 0;
        if (power != null && stacks > 0)
        {
            await PowerCmd.Remove<XueMeiXiangPower>(cardPlay.Target);
        }

        await DamageCmd.Attack(stacks * (int)DynamicVars["DamageMult"].BaseValue)
            .FromCard(this, cardPlay)
            .WithHitFx("vfx/vfx_attack_blunt")
            .Targeting(cardPlay.Target)
            .Execute(choiceContext);
    }

    protected override void OnUpgrade()
    {
        DynamicVars["DamageMult"].UpgradeValueBy(2m);
    }

    /// <summary>
    /// 实时伤害预览变量（单体）：预览值 = 选中目标血梅香层数 × 倍率，
    /// 再经官方 ModifyDamage 预览钩子（力量/攻击力/反应倍率等全局增伤生效）。
    /// </summary>
    private sealed class LiveDamageVar : DamageVar
    {
        public LiveDamageVar(decimal damage, ValueProp props) : base(damage, props)
        {
        }

        public override void UpdateCardPreview(CardModel card, CardPreviewMode previewMode, Creature? target, bool runGlobalHooks)
        {
            decimal mult = card.DynamicVars["DamageMult"].BaseValue;
            int stacks = target?.GetPower<XueMeiXiangPower>()?.Amount ?? 0;
            decimal damage = BaseValue + stacks * mult;
            if (runGlobalHooks)
            {
                damage = Hook.ModifyDamage(card.Owner.RunState, card.CombatState, target, card.Owner.Creature,
                    damage, Props, card, null, ModifyDamageHookType.All, previewMode, out _);
            }
            PreviewValue = damage;
        }
    }
}
