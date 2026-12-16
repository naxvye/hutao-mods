using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using HuTao.Characters;
using HuTao.Powers;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace HuTao.Cards;

/// <summary>
/// 梅香（稀有技能）：消耗一名敌人最多 {MaxStacks} 层【血梅香】；每消耗 1 层，回复 1 点生命并获得 {BlockPerStack} 点格挡。
/// 部分消耗口径：移除 min(上限, 当前层数) 层，剩余层数保留；不算触发（不联动血梅回响/梅魂循环/裂变）；
/// 无血梅香时正常打出但无效果（Q6 确认）。
/// 升级：层数上限 4→6，每层格挡 2→3（每层回血 1 点不变）。
/// </summary>
[RegisterCard(typeof(HuTaoCardPool))]
public sealed class MeiXiang : ModCardTemplate
{
    private const int BaseEnergyCost = 1;
    private const decimal BaseMaxStacks = 4m;
    private const decimal BaseBlockPerStack = 2m;
    private const decimal HealPerStack = 1m;

    public override bool GainsBlock => true;

    public MeiXiang() : base(BaseEnergyCost, CardType.Skill, CardRarity.Uncommon, TargetType.AnyEnemy, true)
    {
    }

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar("MaxStacks", BaseMaxStacks),
        new DynamicVar("BlockPerStack", BaseBlockPerStack)
    ];

    protected override IEnumerable<IHoverTip> AdditionalHoverTips => [HuTaoHoverTips.XueMei];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target, "cardPlay.Target");

        // 消耗 min(上限, 当前层数) 层；层数不足以整层移除时按部分消耗递减，耗尽则移除整个 Power。
        XueMeiXiangPower? power = cardPlay.Target.GetPower<XueMeiXiangPower>();
        int stacks = Math.Min((int)DynamicVars["MaxStacks"].BaseValue, power?.Amount ?? 0);
        if (stacks <= 0 || power == null)
        {
            return;
        }

        if (power.Amount > stacks)
        {
            await PowerCmd.ModifyAmount(choiceContext, power, -stacks, null, cardPlay.Card);
        }
        else
        {
            await PowerCmd.Remove<XueMeiXiangPower>(cardPlay.Target);
        }

        // 每层：回复 1 点生命（固定）+ 获得格挡（升级后每层 3 点）。
        await CreatureCmd.Heal(Owner.Creature, stacks * HealPerStack);
        await CreatureCmd.GainBlock(Owner.Creature, stacks * (int)DynamicVars["BlockPerStack"].BaseValue, ValueProp.Move, cardPlay);
    }

    protected override void OnUpgrade()
    {
        DynamicVars["MaxStacks"].UpgradeValueBy(2m);
        DynamicVars["BlockPerStack"].UpgradeValueBy(1m);
    }
}
