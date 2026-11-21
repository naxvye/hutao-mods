﻿﻿﻿using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using HuTao.Characters;
using HuTao.Combat;
using HuTao.Powers;
using STS2RitsuLib.Combat.SecondaryResources;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace HuTao.Relics;

/// <summary>
/// 护法幽灵（胡桃初始遗物）：
/// 战斗开始时召唤幽幽；回合开始时幽幽为灵体则额外抽牌，为实体则 +1 最大生命值；
/// 打出卡牌导致角色失去生命时幽幽获得成长，每回合最多触发一次（见 YouYouCmd.OnPlayerLostHpFromCard）。
/// 同时维护元素能量资源：每打出 5 次攻击牌 +1 点，每击杀一个敌人 +1 点。
/// 升级参数位（远古遗民对话奖励，本期未启用）：灵体抽 2 张。
/// </summary>
[RegisterRelic(typeof(HuTaoRelicPool))]
[RegisterCharacterStarterRelic(typeof(HuTaoCharacter))]
public sealed class HuTaoRelic : ModRelicTemplate
{
    public const int AttacksPerSpiritCharge = 5;

    private int _attacksPlayed;

    public override RelicRarity Rarity => RelicRarity.Starter;

    // 遗物角标实时显示攻击计数进度（0~4，Nunchaku 同款模式）。
    public override bool ShowCounter => true;

    public override int DisplayAmount => _attacksPlayed % AttacksPerSpiritCharge;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new CardsVar(1)
    ];

    public override RelicAssetProfile AssetProfile => new(
        IconPath: $"{Entry.ResPath}/images/relics/{GetType().Name}.png",
        IconOutlinePath: $"{Entry.ResPath}/images/relics/{GetType().Name}.png",
        BigIconPath: $"{Entry.ResPath}/images/relics/{GetType().Name}.png");

    // 战斗开始：召唤幽幽（灵体态），重置灵压攻击计数，并挂载元素系统战斗钩子宿主。
    public override async Task BeforeCombatStart()
    {
        _attacksPlayed = 0;
        // 元素系统：清空跨战斗静态状态（反应上下文/武器附着栈），并挂载隐藏钩子宿主。
        ElementCmd.OnCombatStart();
        await PowerCmd.Apply<ElementSystemHostPower>(new ThrowingPlayerChoiceContext(), Owner.Creature, 1, null, null);
        await YouYouCmd.Summon(new ThrowingPlayerChoiceContext(), Owner, this);
    }

    // 回合开始：幽幽为灵体态（生命值为 0）时额外抽 1 张牌；为实体态（生命值大于 0）时 +1 最大生命值
    // （GainMaxHp 内部自带等额回复，即上限与当前生命同时 +1）。
    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        // 重置"打牌扣血→幽幽成长"的每回合一次触发标记。
        YouYouCmd.NotifyPlayerTurnStart();
        if (player != Owner)
        {
            return;
        }
        Creature? youYou = YouYouCmd.GetYouYou(player);
        if (youYou == null)
        {
            return;
        }
        if (youYou.IsAlive)
        {
            await CreatureCmd.GainMaxHp(youYou, 1);
        }
        else
        {
            await CardPileCmd.Draw(choiceContext, DynamicVars.Cards.IntValue, player);
        }
    }

    // 每打出 5 次攻击牌，获得 1 点灵压。
    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (cardPlay.Card.Owner != Owner || cardPlay.Card.Type != CardType.Attack)
        {
            return;
        }
        _attacksPlayed++;
        InvokeDisplayAmountChanged();
        if (CombatManager.Instance.IsInProgress && _attacksPlayed >= AttacksPerSpiritCharge)
        {
            _attacksPlayed -= AttacksPerSpiritCharge;
            InvokeDisplayAmountChanged();
            await SecondaryResourceCmd.Gain(Owner, HuTaoSecondaryResources.ElementalEnergy.Id, 1, source: this);
        }
    }

    // 每击杀一个敌人，获得 1 点灵压（友方/玩家死亡不计；死亡被阻止时不计）。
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

