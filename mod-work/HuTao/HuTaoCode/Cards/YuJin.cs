using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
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
/// 余烬：造成（12 + 累计加成）点伤害；[gold]斩杀[/gold]（官方 Fatal，死亡触发口径同官方 Feed/狩猎）
/// 时，所有"余烬"卡在本局游戏中（run 持久化）增加 50% 攻击力的伤害（四舍五入，快照斩杀瞬间攻击力）。
/// （2026-12-13 调整：费用 1→2，伤害 6→12。）
/// 持久化：[SavedProperty] BonusDamage 存档（官方 GeneticAlgorithm / Claw 模式）；
/// 战斗内副本经 PlayerCombatState.AllCards 全量成长（Claw 模式），主牌库副本经 DeckVersion 同步（GA 模式）。
/// 新获得的余烬副本继承累计加成（2026-12-13 用户确认）：任意余烬进入战斗/为战斗生成时，
/// 把低于主牌库累计值的副本及其主牌库副本对齐到最大值（无静态缓存，取值自主牌库，避免跨 run 污染）。
/// 升级：攻击力加成 50%→80%。（2026-12-05 去掉消耗关键词，加成 75→50/100→80）
/// </summary>
[RegisterCard(typeof(HuTaoCardPool))]
public sealed class YuJin : ModCardTemplate
{
    private const int BaseEnergyCost = 2;
    private const int BaseDamage = 12;

    // 攻击力加成（%）：基础 50%，升级 80%。
    private const decimal BaseAtkPercent = 50m;
    private const decimal UpgradeAtkPercentBonus = 30m;

    private int _bonusDamage;

    public YuJin() : base(BaseEnergyCost, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy, true)
    {
    }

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

    /// <summary>
    /// 新获得的余烬副本继承累计加成（2026-12-13 用户确认）：
    /// 全局累计值取主牌库中所有余烬副本的最大 BonusDamage（实时计算，无静态缓存，
    /// 避免跨 run 污染与存档恢复时序问题）。
    /// 同步点：BeforeCombatStart（RunState.IterateHookListeners 同时遍历主牌库副本
    /// player.Deck.Cards 与战斗内副本 combatState.IterateHookListeners，主牌库与战斗副本都会对齐）；
    /// AfterCardEnteredCombat / AfterCardGeneratedForCombat 兜底战斗中途生成的副本。
    /// 注意：AfterCardEnteredCombat 仅在"凭空加入战斗牌堆"时触发（官方 CardPileCmd L509-512），
    /// 战斗开始时牌库卡进抽牌堆不走该路径，不能只靠它。
    /// </summary>
    public override Task BeforeCombatStart()
    {
        int global = Owner != null ? GetGlobalBonus(Owner) : 0;
        if (global > 0 && BonusDamage < global)
        {
            BonusDamage = global;
        }
        return Task.CompletedTask;
    }

    public override Task AfterCardEnteredCombat(CardModel card)
    {
        SyncToGlobalBonus(card);
        return Task.CompletedTask;
    }

    public override Task AfterCardGeneratedForCombat(CardModel card, Player? creator)
    {
        SyncToGlobalBonus(card);
        return Task.CompletedTask;
    }

    private static int GetGlobalBonus(Player player)
    {
        int global = 0;
        foreach (CardModel deckCard in player.Deck.Cards)
        {
            if (deckCard is YuJin yuJin)
            {
                global = Math.Max(global, yuJin.BonusDamage);
            }
        }
        return global;
    }

    private static void SyncToGlobalBonus(CardModel card)
    {
        if (card is not YuJin copy || copy.Owner == null)
        {
            return;
        }
        int global = GetGlobalBonus(copy.Owner);
        if (global <= 0 || copy.BonusDamage >= global)
        {
            return;
        }
        copy.BonusDamage = global;
        if (copy.DeckVersion is YuJin deckCopy && deckCopy.BonusDamage < global)
        {
            deckCopy.BonusDamage = global;
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars["AtkPercent"].UpgradeValueBy(UpgradeAtkPercentBonus);
    }
}
