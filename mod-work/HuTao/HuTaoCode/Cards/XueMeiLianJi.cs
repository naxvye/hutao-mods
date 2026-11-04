using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Cards;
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
/// 血梅连击：造成 {Damage} 点伤害 {HitCount} 次，每次命中施加 1 层【血梅香】。
/// 逐段独立结算（每段命中后施加），目标死亡即中断。
/// 升级：每次伤害 2→3，段数 3→4。
/// </summary>
[RegisterCard(typeof(HuTaoCardPool))]
public sealed class XueMeiLianJi : ModCardTemplate
{
    private const int BaseEnergyCost = 2;
    private const int BaseDamage = 2;
    private const decimal BaseHitCount = 3m;

    public XueMeiLianJi() : base(BaseEnergyCost, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy, true)
    {
    }

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(BaseDamage, ValueProp.Move),
        new DynamicVar("HitCount", BaseHitCount)
    ];

    public override CardAssetProfile AssetProfile => new(
        PortraitPath: $"{Entry.ResPath}/images/cards/{GetType().Name}.png");

    protected override IEnumerable<IHoverTip> AdditionalHoverTips => [HuTaoHoverTips.XueMei];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target, "cardPlay.Target");

        int hits = (int)DynamicVars["HitCount"].BaseValue;
        for (int i = 0; i < hits; i++)
        {
            if (!cardPlay.Target.IsAlive)
            {
                return;
            }
            await DamageCmd.Attack((int)DynamicVars.Damage.BaseValue)
                .FromCard(this, cardPlay)
                .Targeting(cardPlay.Target)
                .WithHitFx("vfx/vfx_attack_blunt")
                .Execute(choiceContext);

            if (cardPlay.Target.IsAlive)
            {
                await HuTaoCmd.ApplyXueMeiXiang(choiceContext, Owner, cardPlay.Target, 1, null, cardPlay);
            }
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(1m);
        DynamicVars["HitCount"].UpgradeValueBy(1m);
    }
}
