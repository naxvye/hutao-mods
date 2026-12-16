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
/// 梅焰余生：本回合[gold]血梅香[/gold]造成斩杀（击杀敌人）时，永久获得 {MaxHpGain} 点生命上限。
/// （2026-12-13 全量改版：删除能量/元素能量/抽牌奖励，只保留永久生命上限 6/10；
/// 回合口径不变——含随后敌人回合开始血梅香跳伤的击杀。）
/// 击杀回调与奖励结算在 MeiYanYuShengPower.OnXueMeiXiangKill 内。
/// 升级：生命上限 6→10。
/// </summary>
[RegisterCard(typeof(HuTaoCardPool))]
public sealed class MeiYanYuSheng : ModCardTemplate
{
    private const int BaseEnergyCost = 1;
    private const decimal BaseMaxHpGain = 6m;
    private const decimal UpgradeMaxHpBonus = 4m;

    public MeiYanYuSheng() : base(BaseEnergyCost, CardType.Skill, CardRarity.Uncommon, TargetType.Self, true)
    {
    }

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar("MaxHpGain", BaseMaxHpGain)
    ];

    protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
        [HuTaoHoverTips.XueMei, HuTaoHoverTips.ZhanSha];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        // Power Amount：1（基础：生命上限 6）/ 2（升级：10）。
        int amount = CurrentUpgradeLevel > 0 ? 2 : 1;
        await PowerCmd.Apply<MeiYanYuShengPower>(choiceContext, Owner.Creature, amount, Owner.Creature, cardPlay.Card);
    }

    protected override void OnUpgrade()
    {
        DynamicVars["MaxHpGain"].UpgradeValueBy(UpgradeMaxHpBonus);
    }
}
