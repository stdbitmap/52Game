using System.Collections.Generic;
using Game.Contracts;
using Game.Core;

namespace Game.UnityUI
{
    /// <summary>用当前剧本术语显示效果和命令失败原因。</summary>
    internal static class BattleScreenText
    {
        // 卡面合并重复的压入与奖励，逐步结算和详情仍展示每条效果。
        internal static string CardSummary(CardDefinition card, string benefitName)
        {
            var effects = card.Effects;
            var lines = new List<string>();
            for (int i = 0; i < effects.Count; i++)
            {
                var effect = effects[i];
                if (i + 1 < effects.Count && effect.Kind == CardEffectKind.PushToQueue &&
                    effect.Source == CardEffectZone.DrawPile && effect.Condition == CardEffectCondition.Always &&
                    effects[i + 1].Kind == CardEffectKind.GainBenefit && effects[i + 1].RepeatCount == 1 &&
                    effects[i + 1].Condition == CardEffectCondition.PreviousEffectPushedCard)
                {
                    var bonus = effects[i + 1];
                    int count = 1;
                    while (i + 3 < effects.Count && effects[i + 2] == effect && effects[i + 3] == bonus)
                    {
                        count++;
                        i += 2;
                    }
                    lines.Add($"从抽牌堆压入至多 {count} 张{MatchingCardName(effect)}，每成功压入一张，{benefitName} +{bonus.Amount}");
                    i++;
                }
                else
                    lines.Add(Effect(effect, benefitName));
            }
            return string.Join("\n", lines);
        }

        internal static string Effect(CardEffect effect, string benefitName) =>
            DescribeEffect(effect, benefitName, nextTurn: false);

        private static string DescribeEffect(CardEffect effect, string benefitName, bool nextTurn)
        {
            int amount = effect.Amount;
            string description = effect.Kind switch
            {
                CardEffectKind.GainBenefit when effect.RepeatCount > 1 => $"{benefitName} +{amount} × {effect.RepeatCount}",
                CardEffectKind.GainBenefit => $"{benefitName} +{amount}",
                CardEffectKind.GainBenefitPerEarlierCard => $"每张前序牌，{benefitName} +{amount}",
                CardEffectKind.GainBenefitPerLaterCard => $"每张后续牌，{benefitName} +{amount}",
                CardEffectKind.GainBenefitPerDrawnCard => $"每实际抽一张牌，{benefitName} +{amount}",
                CardEffectKind.Draw => $"抽 {amount} 张牌",
                CardEffectKind.MoveCards => MoveDescription(effect),
                CardEffectKind.CreateCards => $"生成 {amount} 张「{effect.Card.Name}」，放到{ZoneName(effect.Destination)}",
                CardEffectKind.NextTurn => NextTurnEffect(effect.Operation, benefitName, settled: false),
                CardEffectKind.PushToQueue when effect.Source == CardEffectZone.DrawPile =>
                    $"从抽牌堆检索一张{MatchingCardName(effect)}，压入最左空槽",
                CardEffectKind.PushToQueue => $"将{ZoneName(effect.Source)}的一张{MatchingCardName(effect)}压入最左空槽",
                CardEffectKind.ChangeQueueCapacity => $"{(nextTurn ? "下" : "本")}回合队列容量 {amount:+0;-0;0}",
                CardEffectKind.ResolveQueuedCard => "立即结算最左一张待结算牌",
                _ => string.Empty
            };

            string condition = effect.Condition switch
            {
                CardEffectCondition.FirstCard => "首张结算时，",
                CardEffectCondition.LastCard => "最后结算时，",
                CardEffectCondition.FullQueue => "队列全满时，",
                CardEffectCondition.PreviousEffectDrewCards => "上一效果抽到牌时，",
                CardEffectCondition.PreviousEffectMovedCards => "上一效果成功移牌时，",
                CardEffectCondition.PreviousEffectPushedCard => "上一效果成功压入队列时，",
                _ => string.Empty
            };

            return condition + description;
        }

        private static string NextTurnEffect(CardEffect operation, string benefitName, bool settled)
        {
            if (operation.Kind == CardEffectKind.ChangeQueueCapacity)
                return (settled ? "已安排 · " : string.Empty) + DescribeEffect(operation, benefitName, nextTurn: true);

            return (settled ? "已安排到下回合 · " : "下回合开始时，") + Effect(operation, benefitName);
        }

        internal static string SettledEffect(CardEffectResolution result, string benefitName, int capacity)
        {
            var effect = result.Effect;
            if (!result.Applied)
                return $"条件未满足 · {Effect(effect, benefitName)}";

            if (result.BenefitGrantCount > 0)
            {
                string repeat = result.BenefitGrantCount > 1 ? $"（+{result.BenefitPerGrant} × {result.BenefitGrantCount}）" : string.Empty;
                return $"{benefitName} +{result.BenefitGained}{repeat}";
            }

            return effect.Kind switch
            {
                CardEffectKind.Draw => result.CardsDrawn > 0 ? $"抽到 {result.CardsDrawn} 张牌" : "未抽到牌",
                CardEffectKind.MoveCards when result.CardsMoved == 0 => "没有移出或转移卡牌",
                CardEffectKind.MoveCards when effect.Destination == CardEffectZone.Removed =>
                    $"从{ZoneName(effect.Source)}移出 {result.CardsMoved} 张{MatchingCardName(effect)}",
                CardEffectKind.MoveCards =>
                    $"从{ZoneName(effect.Source)}移到{ZoneName(effect.Destination)} · {result.CardsMoved} 张{MatchingCardName(effect)}",
                CardEffectKind.CreateCards => result.CardsCreated > 0
                    ? $"生成「{effect.Card.Name}」× {result.CardsCreated} · 放入{ZoneName(effect.Destination)}" : "未生成卡牌",
                CardEffectKind.NextTurn => result.OperationsScheduled > 0 ? NextTurnEffect(effect.Operation, benefitName, settled: true)
                    : "已到最后回合，未安排延期",
                CardEffectKind.PushToQueue => "未压入队列",
                CardEffectKind.ChangeQueueCapacity => result.QueueCapacityDelta != 0
                    ? $"队列容量 {result.QueueCapacityDelta:+0;-0} · 当前 {capacity} 槽" : $"队列容量保持 {capacity} 槽",
                CardEffectKind.ResolveQueuedCard => result.CardsDequeued > 0 ? "立即结算完成" : "没有其他待结算的牌",
                _ => string.Empty
            };
        }

        internal static string EntersQueue(CardEffect effect, CardInstance card, int slotIndex) =>
            $"「{card.Definition.Name}」从{ZoneName(effect.Source)}进入 {slotIndex + 1:00} 号槽";

        internal static string QueueExit(CardInstance card, bool played)
        {
            if (!played)
                return card.Definition.HasKeyword(CardKeyword.Curse) ? "诅咒无法打出 · 进入弃牌堆" : "未打出 · 进入弃牌堆";
            if (card.Definition.HasKeyword(CardKeyword.Gift))
                return "馈赠 · 移出本局牌组";
            if (card.Definition.HasKeyword(CardKeyword.Exhaust))
                return "消耗 · 移出本场挑战";
            return "出队 · 进入弃牌堆";
        }

        private static string MoveDescription(CardEffect effect)
        {
            string source = ZoneName(effect.Source);
            string destination = ZoneName(effect.Destination);
            if (effect.RequiresCardChoice)
                return $"从弃牌堆选择一张牌，{MoveDestination(effect.Destination)}（可跳过）";
            string target = MatchingCardName(effect);
            if (effect.Source == CardEffectZone.DrawPile)
                return $"从抽牌堆检索至多 {effect.Amount} 张{target}，{MoveDestination(effect.Destination)}";
            return effect.Destination == CardEffectZone.Removed
                ? $"将{source}中至多 {effect.Amount} 张{target}移出本场挑战"
                : $"从{source}选取至多 {effect.Amount} 张{target}，移到{destination}";
        }

        internal static string MoveDestination(CardEffectZone destination) => destination switch
        {
            CardEffectZone.Hand => "加入手牌",
            CardEffectZone.DrawPileTop => "置于抽牌堆顶",
            CardEffectZone.DrawPileBottom => "置于抽牌堆底",
            CardEffectZone.Removed => "移出本场挑战",
            _ => $"移到{ZoneName(destination)}"
        };

        private static string MatchingCardName(CardEffect effect)
        {
            string name = effect.Card == null ? "牌" : $"「{effect.Card.Name}」";
            string keywords = Keywords(effect.RequiredKeywords, detailed: false);
            return string.IsNullOrEmpty(keywords) ? name : $"带有{keywords}的{name}";
        }

        private static string ZoneName(CardEffectZone zone) => zone switch
        {
            CardEffectZone.Hand => "手牌",
            CardEffectZone.DrawPile => "抽牌堆",
            CardEffectZone.DrawPileTop => "抽牌堆顶",
            CardEffectZone.DrawPileBottom => "抽牌堆底",
            CardEffectZone.DiscardPile => "弃牌堆",
            _ => string.Empty
        };

        internal static string Keywords(CardDefinition card, bool detailed = false)
            => Keywords(card.Keywords, detailed);

        internal static string Bonus(FacilityDefinition bonus, ScenarioTerms scenario, int level = 1)
        {
            long amount = (long)bonus.Amount * level;
            string benefit = bonus.Effect switch
            {
                FacilityEffect.OpeningBenefit => $"每场挑战开始时，{scenario.BenefitName} +{amount}",
                FacilityEffect.OpeningDraw => $"每场挑战开局额外抽 {amount} 张牌，受手牌上限限制",
                FacilityEffect.LaterTurnDraw => $"从第 2 回合起，每回合额外抽 {amount} 张牌，受手牌上限限制",
                FacilityEffect.QueueCapacity => $"每回合基础队列容量 +{amount}，最多 8 槽",
                FacilityEffect.TurnBenefit => $"每回合开始时，{scenario.BenefitName} +{amount}",
                FacilityEffect.VictoryRecovery => $"挑战获胜后恢复 {amount} 点{scenario.HealthName}，最多恢复至开局值",
                FacilityEffect.LossProtection => $"普通挑战失败时少扣 {amount} 点{scenario.HealthName}",
                _ => "旧版加成，无被动效果"
            };
            long cost = (long)bonus.DrawbackAmount * level;
            string drawback = bonus.Drawback switch
            {
                FacilityEffect.OpeningDraw => $"开局少抽 {cost} 张牌，最少抽 1 张",
                FacilityEffect.LaterTurnDraw => $"从第 2 回合起，每回合的基础抽牌少 {cost} 张，最少抽 1 张",
                FacilityEffect.QueueCapacity => $"每回合基础队列容量 -{cost}，至少 1 槽",
                FacilityEffect.FirstTurnHealthCost => $"首回合结算额外扣除 {cost} 点{scenario.HealthName}",
                _ => null
            };
            return drawback == null ? benefit : $"{benefit}\n{drawback}";
        }

        private static string Keywords(CardKeyword keywordsToShow, bool detailed)
        {
            var keywords = new List<string>();
            if ((keywordsToShow & CardKeyword.Gift) != 0)
            {
                keywords.Add(detailed ? "馈赠牌手动拖入空槽即结算，使用后移出局内和局外牌组" : "馈赠");
            }

            if ((keywordsToShow & CardKeyword.Exhaust) != 0)
            {
                keywords.Add(detailed ? "消耗牌结算后移出本次挑战牌组" : "消耗");
            }

            if ((keywordsToShow & CardKeyword.Emergency) != 0)
            {
                keywords.Add(detailed ? "应急牌仅可在最后一回合使用" : "应急");
            }

            if ((keywordsToShow & CardKeyword.Innate) != 0)
            {
                keywords.Add(detailed ? "固有牌在挑战开局按牌组顺序置于抽牌堆顶" : "固有");
            }

            if ((keywordsToShow & CardKeyword.Curse) != 0)
            {
                keywords.Add(detailed ? "诅咒：占用抽牌和手牌的位置，无法打出" : "诅咒");
            }

            return string.Join(detailed ? "；" : " · ", keywords);
        }

        internal static string Error(BattleError error)
        {
            return error switch
            {
                BattleError.StaleSnapshot => "回合状态已更新，请重新拖拽。",
                BattleError.InvalidSlot => "请选择一个结算槽。",
                BattleError.SlotOccupied => "该槽已有卡牌。",
                BattleError.CardUnavailable => "该卡牌已移出当前位置。",
                BattleError.ChallengeEnded => "挑战已结束。",
                BattleError.TargetNotMet => "收益尚未达标。",
                BattleError.QueueNotEmpty => "请先结算或清空队列。",
                BattleError.CardRequiresFinalTurn => "应急牌只能在最后一回合使用。",
                BattleError.HandFull => "手牌已满，卡牌留在队列中。",
                BattleError.CurseCannotBePlayed => "诅咒牌无法打出。",
                BattleError.CardChoiceRequired => "请先选择一张弃牌或跳过。",
                BattleError.InvalidCardChoice => "这张牌不在本次可选的弃牌中。",
                _ => "操作未生效。"
            };
        }
    }

    internal static class LevelText
    {
        internal static string Subtitle(MapRoomKind kind, RunLevelDefinition level)
        {
            string category = kind switch
            {
                MapRoomKind.Start or MapRoomKind.Event => "抉择",
                MapRoomKind.Reward or MapRoomKind.RareReward => "奖励",
                _ => "挑战"
            };
            return string.IsNullOrEmpty(level?.Topic) ? category : $"{category}：{level.Topic}";
        }

        internal static string Narrative(RunLevelDefinition level) => $"{level.Period}\n\n{level.Story.Description}";

    }
}
