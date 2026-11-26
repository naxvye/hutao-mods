using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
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
/// 血梅催化（稀有技能，消耗）：施加 2 层血梅香，使目标血梅香层数翻倍，并立即触发一次血梅香。
/// 先施加 2 层再翻倍（2026-11-23 用户确认：目标 4 层 → 4+2=6 → 12 层），翻倍后再立即触发
/// （2026-11-26 用户确认，触发出翻倍后的大数值；触发消耗 1 层）。
/// 翻倍环节走 PowerCmd.Apply 直接加等量层数，不经过 HuTaoCmd.ApplyXueMeiXiang，
/// 因此不触发血梅回响（用户确认：翻倍不算"施加"）。
/// 升级：施加 2→4 层。
/// </summary>
[RegisterCard(typeof(HuTaoCardPool))]
public sealed class XueMeiCuiHua : ModCardTemplate
{
    private const int BaseEnergyCost = 3;
    private const int BaseStacks = 2;
    private const int UpgradeStacksBy = 2;

    public XueMeiCuiHua() : base(BaseEnergyCost, CardType.Skill, CardRarity.Rare, TargetType.AnyEnemy, true)
    {
    }

    // 消耗：打出后进入消耗堆。
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Stacks", (decimal)BaseStacks)];

    // 自定义关键词（卡面悬停显示词条解释）。
    protected override IEnumerable<IHoverTip> AdditionalHoverTips => [HuTaoHoverTips.XueMei];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target, "cardPlay.Target");

        // 统一施加入口：+2 层（血梅回响按施加动作正常抽牌）。
        await HuTaoCmd.ApplyXueMeiXiang(choiceContext, Owner, cardPlay.Target, (int)DynamicVars["Stacks"].BaseValue, this, cardPlay);

        // 翻倍：再施加与当前层数等量的层数（不经过统一入口，不触发血梅回响）。
        XueMeiXiangPower? power = cardPlay.Target.GetPower<XueMeiXiangPower>();
        if (power != null && power.Amount > 0 && cardPlay.Target.IsAlive)
        {
            await PowerCmd.Apply<XueMeiXiangPower>(choiceContext, cardPlay.Target, power.Amount, Owner.Creature, this);

            // 翻倍后立即触发一次血梅香（消耗 1 层）。
            await HuTaoCmd.TriggerXueMeiXiang(cardPlay.Target, times: 1);
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars["Stacks"].UpgradeValueBy(UpgradeStacksBy);
    }
}
