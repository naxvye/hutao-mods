using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using HuTao.Characters;
using HuTao.Powers;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace HuTao.Cards;

/// <summary>
/// 焚印扩散：使其他敌人获得与目标相同层数的【血梅香】（目标保留自身层数）。
/// 目标身上没有血梅香时无效果。向每个其他敌人的施加均视为一次独立施加（血梅回响按次抽牌）。
/// 升级：费用 1→0。
/// </summary>
[RegisterCard(typeof(HuTaoCardPool))]
public sealed class FenYinKuoSan : ModCardTemplate
{
    private const int BaseEnergyCost = 1;

    public FenYinKuoSan() : base(BaseEnergyCost, CardType.Skill, CardRarity.Common, TargetType.AnyEnemy, true)
    {
    }

    public override CardAssetProfile AssetProfile => new(
        PortraitPath: $"{Entry.ResPath}/images/cards/{GetType().Name}.png");

    protected override IEnumerable<IHoverTip> AdditionalHoverTips => [HuTaoHoverTips.XueMei];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target, "cardPlay.Target");

        int stacks = cardPlay.Target.GetPower<XueMeiXiangPower>()?.Amount ?? 0;
        if (stacks <= 0)
        {
            return;
        }
        foreach (Creature opponent in Owner.Creature.CombatState!.GetOpponentsOf(Owner.Creature))
        {
            if (opponent != cardPlay.Target)
            {
                await HuTaoCmd.ApplyXueMeiXiang(choiceContext, Owner, opponent, stacks, null, cardPlay);
            }
        }
    }

    protected override void OnUpgrade()
    {
        EnergyCost.UpgradeBy(-1);
    }
}
