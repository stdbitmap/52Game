using System;
using System.Collections.Generic;
using System.Linq;
using Game.Contracts;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game.UnityUI
{
    public sealed partial class BattleScreen
    {
        private const int CardFocusDelay = 290;
        private const int EffectReadDelay = 430;
        private const int LongEffectReadDelay = 590;
        private const int QueueEntryDelay = 630;
        private const int CardExitMotion = 175;
        private const int EmptySlotDelay = 155;

        private readonly List<CardInstance> _visibleQueue = new List<CardInstance>(BattleSnapshot.MaxQueueCapacity);
        private IVisualElementScheduledItem _settlementTask;
        private Action _exitAfterSettlement;

        private void PlaySettlement(BattleSnapshot before, BattleResult result, bool settledTurn, bool spentHealth)
        {
            var after = result.Snapshot;
            ClosePile();
            _animatingTurn = true;
            SetSettlementControlsEnabled(false);
            _screen.AddToClassList("is-playing-settlement");
            var shownHand = before.Hand;
            long shownBenefit = before.Benefit;
            int index = 0;
            CardInstance focusedCard = null;
            VisualElement focusedSlot = null;
            VisualElement goldFrame = null;
            Advance();

            void Advance()
            {
                if (index >= result.SettlementSteps.Count)
                {
                    Focus(null);
                    _settlementTask = null;
                    _animatingTurn = false;
                    _screen.RemoveFromClassList("is-playing-settlement");
                    SetSettlementControlsEnabled(true);
                    if (after.PendingCardChoice != null)
                        ShowBattleCardChoice(after);
                    else
                        Render(after);
                    if (spentHealth)
                        FlashHealthCost();
                    var leave = _exitAfterSettlement;
                    _exitAfterSettlement = null;
                    if (leave != null)
                        PlayExit(leave);
                    return;
                }

                var step = result.SettlementSteps[index++];
                switch (step.Kind)
                {
                    case BattleSettlementKind.CardStarted:
                        var trigger = focusedCard;
                        Apply(step);
                        Focus(step);
                        SetFeedback(trigger == null ? $"结算「{step.Card.Definition.Name}」"
                            : $"「{trigger.Definition.Name}」触发 · 立即结算「{step.Card.Definition.Name}」");
                        Schedule(Advance, CardFocusDelay);
                        break;
                    case BattleSettlementKind.EffectResolved:
                        ShowEffect(step);
                        break;
                    case BattleSettlementKind.CardExited:
                        ShowExit(step);
                        break;
                    case BattleSettlementKind.TurnStarted:
                        Focus(null);
                        int dealt = step.Hand.Count - shownHand.Count;
                        Apply(step);
                        ShowRound(step.Turn, after.TurnLimit);
                        string opening = dealt > 0 ? $" · 发牌 {dealt} 张" : string.Empty;
                        if (step.BenefitGained > 0)
                            opening += $" · {after.Scenario.BenefitName} +{step.BenefitGained}";
                        SetFeedback($"第 {step.Turn} 回合开始{opening}");
                        Schedule(Advance, EffectReadDelay);
                        break;
                }
            }

            void ShowEffect(BattleSettlementStep step)
            {
                // 压队只在效果成功时出现，使用该步新增的实例与实际空槽。
                CardInstance entering = step.Effect.CardsPushed > 0
                    ? step.Queue.FirstOrDefault(card => card != null && !_visibleQueue.Contains(card)) : null;
                Apply(step, entering);
                Focus(step);
                string outcome = entering != null
                    ? BattleScreenText.EntersQueue(step.Effect.Effect, entering, _visibleQueue.IndexOf(entering))
                    : BattleScreenText.SettledEffect(step.Effect, after.Scenario.BenefitName, step.QueueCapacity);
                string source = step.SlotIndex == NoSlot ? "延期效果 · " : string.Empty;
                string message = $"{source}「{step.Card.Definition.Name}」  ·  {outcome}";
                SetFeedback(message);
                if (entering != null)
                    _audio?.PlaySound(GameSoundCue.QueueCard);
                int readDelay = message.Length > 36 ? LongEffectReadDelay : EffectReadDelay;
                Schedule(Advance, entering == null ? readDelay : QueueEntryDelay);
            }

            void ShowExit(BattleSettlementStep step)
            {
                var view = _slots[step.SlotIndex].Q($"card-{step.Card.InstanceId}");
                view?.AddToClassList("is-exiting-queue");
                SetFeedback($"「{step.Card.Definition.Name}」  ·  {BattleScreenText.QueueExit(step.Card, step.CardWasPlayed)}");
                Schedule(() =>
                {
                    Focus(null);
                    Apply(step);
                    Schedule(Advance, EmptySlotDelay);
                }, CardExitMotion);
            }

            void Apply(BattleSettlementStep step, CardInstance entering = null)
            {
                var display = step.Turn == before.Turn ? before : after;
                UpdateQueue(step.Queue, step.QueueCapacity, display, interactive: false, entering);
                UpdateSettlementHand(shownHand, step.Hand, display);
                shownHand = step.Hand;
                _drawPileButton.text = $"抽牌堆 {step.DrawCount}";
                _discardPileButton.text = $"弃牌堆 {step.DiscardCount}";
                if (step.BenefitGained != 0)
                {
                    shownBenefit += step.BenefitGained;
                    ShowBenefit(shownBenefit, after.BenefitTarget);
                }
            }

            void Focus(BattleSettlementStep step)
            {
                var slot = step != null && step.SlotIndex >= 0 && step.SlotIndex < _slots.Count
                    ? _slots[step.SlotIndex] : null;
                var card = slot?.Q($"card-{step.Card.InstanceId}");
                if (goldFrame != null && goldFrame.parent == card)
                    return;

                goldFrame?.RemoveFromHierarchy();
                focusedSlot?.RemoveFromClassList("is-settling");
                goldFrame = null;
                focusedCard = card == null ? null : step.Card;
                focusedSlot = card == null ? null : slot;
                if (card == null)
                    return;
                focusedSlot.AddToClassList("is-settling");
                goldFrame = new VisualElement { name = "settlement-frame", pickingMode = PickingMode.Ignore };
                goldFrame.AddToClassList("settlement-frame");
                card.Add(goldFrame);
            }

            void Schedule(Action next, int delay)
            {
                // 馈赠触发入队时用较短节拍，结束回合保留完整阅读时间。
                _settlementTask = _screen.schedule.Execute(next).StartingIn(settledTurn ? delay : delay * 3 / 4);
            }
        }

        private void CancelSettlementPlayback()
        {
            _settlementTask?.Pause();
            _settlementTask = null;
            _exitAfterSettlement = null;
            _animatingTurn = false;
            _screen.RemoveFromClassList("is-playing-settlement");
        }

        private void SetSettlementControlsEnabled(bool enabled)
        {
            _endTurn.SetEnabled(enabled);
            _finishChallenge.SetEnabled(enabled);
            _restart.SetEnabled(enabled);
            _continue.SetEnabled(enabled);
            _drawPileButton.SetEnabled(enabled);
            _discardPileButton.SetEnabled(enabled);
        }

        private void FlashHealthCost()
        {
            var health = _roundHealth;
            health.AddToClassList("is-spending-health");
            health.schedule.Execute(() => health.RemoveFromClassList("is-spending-health")).StartingIn(275);
        }

        private void RenderQueue(BattleSnapshot snapshot, int placedSlot)
        {
            _queue.Clear();
            _slots.Clear();
            _visibleQueue.Clear();
            UpdateQueue(snapshot.Queue, snapshot.Queue.Count, snapshot, interactive: true);
            if (placedSlot >= 0 && placedSlot < _slots.Count)
            {
                var slot = _slots[placedSlot];
                slot.AddToClassList("is-placed");
                slot.schedule.Execute(() => slot.RemoveFromClassList("is-placed")).StartingIn(125);
            }
        }

        private void UpdateQueue(IReadOnlyList<CardInstance> cards, int capacity, BattleSnapshot snapshot,
            bool interactive, CardInstance entering = null)
        {
            bool resized = _slots.Count != cards.Count;
            while (_slots.Count > cards.Count)
            {
                int last = _slots.Count - 1;
                _slots[last].RemoveFromHierarchy();
                _slots.RemoveAt(last);
                _visibleQueue.RemoveAt(last);
            }
            while (_slots.Count < cards.Count)
            {
                int index = _slots.Count;
                var slot = new VisualElement { name = $"slot-{index}" };
                slot.AddToClassList("queue-slot");
                var number = CreateViewLabel($"{index + 1:00}", "slot-index");
                number.name = "slot-index";
                slot.Add(number);
                slot.Add(CreateViewLabel("›", "slot-connector"));
                _slots.Add(slot);
                _visibleQueue.Add(null);
                _queue.Add(slot);
            }

            _queue.EnableInClassList("has-many-slots", cards.Count > BattleSnapshot.QueueCapacity);
            for (int index = 0; index < cards.Count; index++)
            {
                var slot = _slots[index];
                slot.EnableInClassList("is-last", index == cards.Count - 1);
                slot.EnableInClassList("is-outside-capacity", index >= capacity);
                var card = cards[index];
                // 槽位内容始终位于槽号和箭头之间。保留未变动的卡面，让切入动画能播完。
                bool hasContent = slot.childCount > 2;
                if (hasContent && _visibleQueue[index] == card)
                    continue;
                if (hasContent)
                    slot.RemoveAt(1);
                _visibleQueue[index] = card;
                slot.EnableInClassList("is-occupied", card != null);
                slot.RemoveFromClassList("is-queue-arrival");

                if (card == null)
                {
                    var outline = new VisualElement { name = "slot-outline", pickingMode = PickingMode.Ignore };
                    outline.AddToClassList("slot-outline");
                    outline.Add(CreateViewLabel("+", "slot-crosshair"));
                    slot.Insert(1, outline);
                    continue;
                }

                var face = interactive ? CreateInteractiveCard(card, "queued-card", index, snapshot)
                    : CreateCard(card, "queued-card", snapshot);
                slot.Insert(1, face);
                if (card == entering)
                {
                    slot.AddToClassList("is-queue-arrival");
                    face.AddToClassList("is-entering-queue");
                    face.schedule.Execute(() => face.RemoveFromClassList("is-entering-queue")).StartingIn(34);
                    face.schedule.Execute(() => slot.RemoveFromClassList("is-queue-arrival")).StartingIn(440);
                }
            }

            _queueCount.text = $"{cards.Count(card => card != null)} / {capacity}";
            if (resized)
                FitQueueSlots();
        }

        private void ResizeQueue(GeometryChangedEvent evt) => FitQueueSlots();

        private void FitQueueSlots()
        {
            int count = _slots.Count;
            if (count == 0)
                return;

            var available = _queue.contentRect;
            float gap = count > BattleSnapshot.QueueCapacity ? 8f : 16f;
            float width = Mathf.Floor(Mathf.Min(available.height * CardFrame.ArtworkAspectRatio,
                (available.width - gap * (count - 1)) / count));
            if (!(width > 0f))
                return;

            for (int index = 0; index < count; index++)
            {
                var slot = _slots[index];
                slot.style.width = width;
                slot.style.height = width / CardFrame.ArtworkAspectRatio;
                slot.style.marginRight = index == count - 1 ? 0f : gap;
            }
        }

        private void UpdateSettlementHand(IReadOnlyList<CardInstance> previous, IReadOnlyList<CardInstance> hand,
            BattleSnapshot snapshot)
        {
            foreach (var card in previous)
            {
                if (!hand.Contains(card))
                    _hand.Q($"card-{card.InstanceId}")?.RemoveFromHierarchy();
            }
            long delay = 35;
            foreach (var card in hand)
            {
                if (previous.Contains(card))
                    continue;
                var face = CreateCard(card, "hand-card", snapshot);
                _hand.Add(face);
                AnimateHandEntry(face, delay);
                delay += 26;
            }
            _handCount.text = $"{hand.Count} / {BattleSnapshot.HandCapacity}";
        }

        private static void AnimateHandEntry(VisualElement card, long delay)
        {
            card.AddToClassList("is-dealing");
            card.schedule.Execute(() => card.RemoveFromClassList("is-dealing")).StartingIn(delay);
        }
    }
}
