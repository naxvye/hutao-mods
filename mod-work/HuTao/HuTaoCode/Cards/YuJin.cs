using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Saves.Runs;
using MegaCrit.Sts2.Core.ValueProps;
using HuTao.Characters;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace HuTao.Cards;

/// <summary>
/// 余烬：【消耗】。造成（6 + 累计加成）点伤害；[gold]斩杀[/gold]（官方 Fatal，死亡触发口径同官方 Feed/狩猎）
/// 时，所有"余烬"卡在游戏中（本局 run 持久化）增加 75% 攻击力的伤害（四舍五入，快照斩杀瞬间攻击力）。
/// 持久化：[SavedProperty] BonusDamage 存档（官方 GeneticAlgorithm / Claw 模式）；
/// 战斗内副本经 PlayerCombatState.AllCards 全量成长（Claw 模式），主牌库副本经 DeckVersion 同步（GA 模式）。
/// 升级：攻击力加成 75%→100%。
/// </summary>
[RegisterCard(typeof(HuTaoCardPool))]
public sealed class YuJin : ModCardTemplate
{
    private const int BaseEnergyCost = 1;
    private const int BaseDamage = 6;

    // 攻击力加成（%）：基础 75%，升级 100%。
    private const decimal BaseAtkPercent = 75m;
    private const decimal UpgradeAtkPercentBonus = 25m;

    private int _bonusDamage;

    public YuJin() : base(BaseEnergyCost, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy, true)
    {
    }

    // 消耗：官方关键词，卡面自动附加"消耗。"文本与悬停解释。
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    // 斩杀：官方关键词悬停解释（同官方 Feed / 贪婪之手 / 狩猎）。
    protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
    [
        HoverTipFactory.Static(StaticHoverTip.Fatal),
        HuTaoHoverTips.Atk
    ];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(BaseDamage, ValueProp.Move),
        new DynamicVar("AtkPercent", BaseAtkPercent)
    ];

    /// <summary>
    /// 累计永久加成伤害（本局游戏持久化，存档随 SavedProperties 序列化）。
    /// 卡面伤害 = 6 + BonusDamage（ GeneticAlgorithm.CurrentBlock 同款 setter 模式）。
    /// </summary>
    [SavedProperty]
    public int BonusDamage
    {
        get => _bonusDamage;
        set
        {
            AssertMutable();
            _bonusDamage = value;
            DynamicVars.Damage.BaseValue = BaseDamage + value;
        }
    }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target, "cardPlay.Target");

        // 斩杀判定口径与官方 Feed / 狩猎一致：目标的死亡触发类效果不触发 Fatal 时不成长。
        bool shouldTriggerFatal = cardPlay.Target.Powers.All(p => p.ShouldOwnerDeathTriggerFatal());
        AttackCommand attack = await DamageCmd.Attack((int)DynamicVars.Damage.BaseValue)
            .FromCard(this, cardPlay)
            .Targeting(cardPlay.Target)
            .WithHitFx("vfx/vfx_attack_blunt")
            .Execute(choiceContext);

        if (!shouldTriggerFatal || !attack.Results.SelectMany(hit => hit).Any(r => r.WasTargetKilled))
        {
            return;
        }

        // 快照斩杀瞬间攻击力 × AtkPercent%，四舍五入（AwayFromZero 口径）。
        decimal percent = DynamicVars["AtkPercent"].BaseValue;
        int gain = (int)Math.Round(HuTaoCmd.GetAtk(Owner) * percent / 100m, MidpointRounding.AwayFromZero);
        if (gain > 0)
        {
            BuffAllCopies(gain);
        }
    }

    /// <summary>
    /// 所有余烬卡永久成长：战斗内全部副本（Claw 模式）+ 主牌库持久副本（DeckVersion，GA 模式）。
    /// DeckVersion 为空的战斗内生成副本不持久化。
    /// </summary>
    private void BuffAllCopies(int gain)
    {
        foreach (YuJin copy in Owner.PlayerCombatState.AllCards.OfType<YuJin>())
        {
            copy.BonusDamage += gain;
            if (copy.DeckVersion is YuJin deckCopy)
            {
                deckCopy.BonusDamage += gain; // 主牌库副本：跨战斗持久化
            }
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars["AtkPercent"].UpgradeValueBy(UpgradeAtkPercentBonus);
    }
}
