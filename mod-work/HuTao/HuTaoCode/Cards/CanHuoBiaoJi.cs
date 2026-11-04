using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using HuTao.Characters;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace HuTao.Cards;

/// <summary>
/// 残火标记：对所有敌人施加 {XueMeiStacks} 层【血梅香】，抽 {DrawCount} 张牌。
/// 升级：血梅香 2→3 层，抽牌 1→2 张。
/// </summary>
[RegisterCard(typeof(HuTaoCardPool))]
public sealed class CanHuoBiaoJi : ModCardTemplate
{
    private const int BaseEnergyCost = 1;
    private const decimal BaseXueMeiStacks = 2m;
    private const int BaseDrawCount = 1;

    public CanHuoBiaoJi() : base(BaseEnergyCost, CardType.Skill, CardRarity.Common, TargetType.AllEnemies, true)
    {
    }

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar("XueMeiStacks", BaseXueMeiStacks),
        new DynamicVar("DrawCount", BaseDrawCount)
    ];

    public override CardAssetProfile AssetProfile => new(
        PortraitPath: $"{Entry.ResPath}/images/cards/{GetType().Name}.png");

    protected override IEnumerable<IHoverTip> AdditionalHoverTips => [HuTaoHoverTips.XueMei];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        int stacks = (int)DynamicVars["XueMeiStacks"].BaseValue;
        foreach (Creature opponent in Owner.Creature.CombatState!.GetOpponentsOf(Owner.Creature))
        {
            await HuTaoCmd.ApplyXueMeiXiang(choiceContext, Owner, opponent, stacks, null, cardPlay);
        }
        await CardPileCmd.Draw(choiceContext, (int)DynamicVars["DrawCount"].BaseValue, Owner);
    }

    protected override void OnUpgrade()
    {
        DynamicVars["XueMeiStacks"].UpgradeValueBy(1m);
        DynamicVars["DrawCount"].UpgradeValueBy(1m);
    }
}
