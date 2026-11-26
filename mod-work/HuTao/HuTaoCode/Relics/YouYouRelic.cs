using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using HuTao.Characters;
using HuTao.Combat;
using HuTao.Powers;
using STS2RitsuLib.Combat.SecondaryResources;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace HuTao.Relics;

/// <summary>
/// 幽幽（护法幽灵的升级版初始遗物，由欧洛巴斯之触替换获得，见 TouchOfOrobasPatch）：
/// 在护法幽灵基础上：
/// - 回合开始时额外抽 1 张牌不再区分状态（灵体/实体都抽）；
/// - 实体态由"每回合 +1 生命上限"改为"每回合回复 6 点生命值"（灵体态不回复，2026-11-23 用户确认）；
/// - 失血成长比例由 10%+10% 提高至 12%+12%（见 YouYouCmd.OnPlayerLostHpFromCard）。
/// 其余（召唤、实体承伤转移、归零清零上限、元素能量机制）与护法幽灵一致。
/// </summary>
[RegisterRelic(typeof(HuTaoRelicPool))]
public sealed class YouYouRelic : ModRelicTemplate
{
    /// <summary>实体幽幽每回合开始时回复的生命值。</summary>
    public const int HealPerTurn = 6;

    private int _attacksPlayed;

    public override RelicRarity Rarity => RelicRarity.Starter;

    // 遗物角标实时显示攻击计数进度（0~4，与护法幽灵同款）。
    public override bool ShowCounter => true;

    public override int DisplayAmount => _attacksPlayed % HuTaoRelic.AttacksPerSpiritCharge;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new CardsVar(1)
    ];

    public override RelicAssetProfile AssetProfile => new(
        IconPath: $"{Entry.ResPath}/images/relics/{GetType().Name}.png",
        IconOutlinePath: $"{Entry.ResPath}/images/relics/{GetType().Name}.png",
        BigIconPath: $"{Entry.ResPath}/images/relics/{GetType().Name}.png");

    // 战斗开始：召唤幽幽（灵体态），重置灵压攻击计数，并挂载元素系统战斗钩子宿主（与护法幽灵一致）。
    public override async Task BeforeCombatStart()
    {
        _attacksPlayed = 0;
        ElementCmd.OnCombatStart();
        await PowerCmd.Apply<ElementSystemHostPower>(new ThrowingPlayerChoiceContext(), Owner.Creature, 1, null, null);
        await YouYouCmd.Summon(new ThrowingPlayerChoiceContext(), Owner, this);
    }

    // 回合开始：无论幽幽状态都额外抽 1 张牌（升级版不再区分状态）；
    // 幽幽为实体态（生命值大于 0）时回复 6 点生命值；灵体态（死亡驻留）不回复。
    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        // 重置"打牌扣血→幽幽成长"的每回合一次触发标记。
        YouYouCmd.NotifyPlayerTurnStart();
        if (player != Owner)
        {
            return;
        }
        await CardPileCmd.Draw(choiceContext, DynamicVars.Cards.IntValue, player);
        Creature? youYou = YouYouCmd.GetYouYou(player);
        if (youYou != null && youYou.IsAlive)
        {
            await CreatureCmd.Heal(youYou, HealPerTurn);
        }
    }

    // 每打出 5 次攻击牌，获得 1 点灵压（与护法幽灵一致）。
    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (cardPlay.Card.Owner != Owner || cardPlay.Card.Type != CardType.Attack)
        {
            return;
        }
        _attacksPlayed++;
        InvokeDisplayAmountChanged();
        if (CombatManager.Instance.IsInProgress && _attacksPlayed >= HuTaoRelic.AttacksPerSpiritCharge)
        {
            _attacksPlayed -= HuTaoRelic.AttacksPerSpiritCharge;
            InvokeDisplayAmountChanged();
            await SecondaryResourceCmd.Gain(Owner, HuTaoSecondaryResources.ElementalEnergy.Id, 1, source: this);
        }
    }

    // 每击杀一个敌人，获得 1 点灵压（与护法幽灵一致）。
    public override async Task AfterDeath(PlayerChoiceContext choiceContext, Creature creature, bool wasRemovalPrevented, float deathAnimLength)
    {
        if (wasRemovalPrevented || !CombatManager.Instance.IsInProgress)
        {
            return;
        }
        bool isOpponent = creature.CombatState!.GetOpponentsOf(Owner.Creature).Contains(creature);
        if (isOpponent)
        {
            await SecondaryResourceCmd.Gain(Owner, HuTaoSecondaryResources.ElementalEnergy.Id, 1, source: this);
        }
    }
}
