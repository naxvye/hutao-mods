using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using HuTao.Characters;
using HuTao.Powers;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace HuTao.Cards;

/// <summary>
/// 燃血仪式（罕见能力）：每回合开始时失去 3 点生命（升级 2 点），获得 1 点力量和 1 点攻击力。
/// 升级：攻击力 1→2，失血 3→2，不再降费（2026-12-13 调整：费用恒 2）。
/// 效果载体为 RanXueYiShiPower（AfterSideTurnStart 玩家侧回合开始触发）。
/// 口径（2026-12-05 用户确认）：回合开始失血触发幽幽成长（走统一入口，受每回合一次限制）；
/// 无保底保护（可扣死）；力量与攻击力获取量受「买一送一」加成。
/// Amount/层数 = 打出张数；数值累加（2026-12-16 用户确认：合并单图标，不再 Instanced 各结算一份）。
/// </summary>
[RegisterCard(typeof(HuTaoCardPool))]
public sealed class RanXueYiShi : ModCardTemplate
{
    private const int BaseEnergyCost = 2;
    private const decimal BaseHpLoss = 3m;
    private const decimal BaseStrength = 1m;
    private const decimal BaseAtkGain = 1m;

    public RanXueYiShi() : base(BaseEnergyCost, CardType.Power, CardRarity.Uncommon, TargetType.Self, true)
    {
    }

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar("HpLoss", BaseHpLoss),
        new DynamicVar("Strength", BaseStrength),
        new DynamicVar("AtkGain", BaseAtkGain)
    ];

    // 自定义关键词（卡面悬停显示词条解释）。
    protected override IEnumerable<IHoverTip> AdditionalHoverTips => [HuTaoHoverTips.Atk];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        Creature creature = Owner.Creature;
        // 每张贡献：失血 3（升级 2）、力量 1、攻击力 1（升级 2）；力量/攻击力受买一送一加成。
        int hpLoss = CurrentUpgradeLevel > 0 ? 2 : 3;
        int strength = HuTaoCmd.BoostCardGain(creature, 1);
        int atkGain = HuTaoCmd.BoostCardGain(creature, CurrentUpgradeLevel > 0 ? 2 : 1);

        // 合并叠加（2026-12-16）：单图标（Counter 层数=张数），数值累加到实例字段。
        await PowerCmd.Apply<RanXueYiShiPower>(choiceContext, creature, 1, creature, cardPlay.Card);
        RanXueYiShiPower? power = creature.GetPower<RanXueYiShiPower>();
        if (power != null)
        {
            power.TotalHpLoss += hpLoss;
            power.TotalStrength += strength;
            power.TotalAtkGain += atkGain;
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars["HpLoss"].UpgradeValueBy(-1m);
        DynamicVars["AtkGain"].UpgradeValueBy(1m);
    }
}
