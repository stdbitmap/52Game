using System;
using System.Collections.Generic;
using System.Linq;
using Game.Contracts;

namespace Game.Core
{
    /// <summary>
    /// 一场挑战的规则入口。会话持有手牌、队列、抽牌堆和弃牌堆，调用方通过命令修改状态。
    /// </summary>
    public sealed class BattleSession : IBattleSession
    {
        private readonly ChallengeDefinition _definition;
        private readonly PlayerDeck _deck;
        private readonly RunRandom _random;
        private readonly int _handCapacity;
        private readonly int _baseQueueCapacity;
        private readonly int _turnBenefit;
        private readonly int _laterDraw;
        private readonly Func<int, bool> _payTurnHealth;
        private readonly List<CardInstance> _hand = new List<CardInstance>();
        private readonly List<CardInstance> _drawPile = new List<CardInstance>();
        private readonly List<CardInstance> _discardPile = new List<CardInstance>();
        private readonly CardInstance[] _queue = new CardInstance[BattleSnapshot.MaxQueueCapacity];
        private readonly bool[] _resolvingSlots = new bool[BattleSnapshot.MaxQueueCapacity];
        private readonly List<CardResolution> _lastResolutions = new List<CardResolution>();
        private readonly List<CardResolution> _immediateResolutions = new List<CardResolution>();
        private readonly List<CardResolution> _startOfTurnResolutions = new List<CardResolution>();
        private readonly List<BattleSettlementStep> _settlementSteps = new List<BattleSettlementStep>();
        private readonly HashSet<CardInstance> _playedThisTurn = new HashSet<CardInstance>();
        private readonly List<(CardInstance Card, int SlotIndex, CardEffect Operation)> _nextTurnOperations =
            new List<(CardInstance Card, int SlotIndex, CardEffect Operation)>();
        private int _nextTemporaryInstanceId = -1;
        private int _queueCapacity;
        private int _cardsPlayedThisTurn;
        private BattlePhase _phase = BattlePhase.Planning;
        private int _turn = 1;
        private int _lastResolvedTurn;
        private long _benefit;
        private bool _reachedTargetByGiftThisTurn;
        private IEnumerator<BattleCardChoice> _settlement;
        private BattleCardChoice _pendingCardChoice;
        private CardInstance _chosenCard;

        internal int EffectDrawsThisTurn { get; private set; }
        internal bool FinishedEarly { get; private set; }
        private int FreeHandSlots => _handCapacity - _hand.Count;

        /// <summary>使用起始牌组模板建立一场独立挑战。</summary>
        public BattleSession(ChallengeDefinition definition, int seed)
            : this(definition, seed, new PlayerDeck((definition ?? throw new ArgumentNullException(nameof(definition))).StartingDeck))
        {
        }

        /// <summary>从已有局外牌组开启挑战，馈赠会影响后续使用同一牌组开启的挑战。</summary>
        public BattleSession(ChallengeDefinition definition, int seed, PlayerDeck deck)
            : this(definition, new RunRandom(seed), deck)
        {
        }

        /// <summary>使用开局随机数序列完成本次挑战的初始洗牌和之后的重洗。</summary>
        public BattleSession(ChallengeDefinition definition, RunRandom random, PlayerDeck deck)
            : this(definition, random, deck, useHandLimit: true)
        {
        }

        internal BattleSession(ChallengeDefinition definition, RunRandom random, PlayerDeck deck, bool useHandLimit,
            int openingBenefit = 0, int openingDraw = 0, int extraQueueSlots = 0, int turnBenefit = 0,
            Func<int, bool> payTurnHealth = null, int laterDraw = 0)
        {
            _definition = definition ?? throw new ArgumentNullException(nameof(definition));
            _deck = deck ?? throw new ArgumentNullException(nameof(deck));
            _random = random ?? throw new ArgumentNullException(nameof(random));
            _handCapacity = useHandLimit ? BattleSnapshot.HandCapacity : int.MaxValue;
            _baseQueueCapacity = (int)Math.Clamp((long)BattleSnapshot.QueueCapacity + extraQueueSlots,
                BattleSnapshot.MinQueueCapacity, BattleSnapshot.MaxQueueCapacity);
            _queueCapacity = _baseQueueCapacity;
            _turnBenefit = turnBenefit;
            _laterDraw = laterDraw;
            _payTurnHealth = payTurnHealth;
            _benefit = (long)openingBenefit + _turnBenefit;

            _drawPile.AddRange(deck.Cards);
            _random.Shuffle(_drawPile);
            // 仅在战斗初始化时整理固有牌。牌堆从列表末尾取牌，因此按牌组逆序放入。
            _drawPile.RemoveAll(card => card.Definition.HasKeyword(CardKeyword.Innate));
            for (int index = deck.Cards.Count - 1; index >= 0; index--)
            {
                var card = deck.Cards[index];
                if (card.Definition.HasKeyword(CardKeyword.Innate))
                {
                    _drawPile.Add(card);
                }
            }
            DrawCards((int)Math.Clamp((long)definition.CardsPerTurn + openingDraw, 1, int.MaxValue));
            Snapshot = CreateSnapshot(0);
        }

        /// <inheritdoc />
        public BattleSnapshot Snapshot { get; private set; }

        /// <inheritdoc />
        public BattleResult Execute(BattleCommand command, int expectedRevision)
        {
            // 界面提交绘制时看到的版本。重复提交或基于旧手牌的拖拽会在修改状态前被拒绝。
            if (expectedRevision != Snapshot.Revision)
            {
                return new BattleResult(BattleError.StaleSnapshot, Snapshot);
            }

            if (_phase != BattlePhase.Planning)
            {
                return new BattleResult(BattleError.ChallengeEnded, Snapshot);
            }

            _settlementSteps.Clear();
            BattleError error = _pendingCardChoice != null
                ? command is ChooseBattleCard choose ? ResumeSettlement(choose.InstanceId) : BattleError.CardChoiceRequired
                : command switch
            {
                PlaceCard place => Place(place.InstanceId, place.SlotIndex),
                ReturnCard takeBack => ReturnToHand(takeBack.InstanceId),
                EndTurn _ => BeginSettlement(ResolveTurn()),
                FinishChallenge _ => FinishEarly(),
                ChooseBattleCard _ => BattleError.InvalidCardChoice,
                _ => throw new ArgumentException("A battle command is required.", nameof(command))
            };

            // 一条成功命令发布一次快照，结算推进到下一个选牌点或结束为止。
            if (error == BattleError.None)
            {
                Snapshot = CreateSnapshot(Snapshot.Revision + 1);
            }

            return new BattleResult(error, Snapshot, _settlementSteps.Count == 0 ? null : _settlementSteps);
        }

        private BattleError BeginSettlement(IEnumerable<BattleCardChoice> settlement)
        {
            _settlement = settlement.GetEnumerator();
            return AdvanceSettlement();
        }

        private BattleError ResumeSettlement(int instanceId)
        {
            if (instanceId != 0)
            {
                _chosenCard = _pendingCardChoice.Candidates.FirstOrDefault(card => card.InstanceId == instanceId);
                if (_chosenCard == null)
                    return BattleError.InvalidCardChoice;
            }
            return AdvanceSettlement();
        }

        private BattleError AdvanceSettlement()
        {
            if (_settlement.MoveNext())
            {
                _pendingCardChoice = _settlement.Current;
            }
            else
            {
                _settlement.Dispose();
                _settlement = null;
                _pendingCardChoice = null;
            }
            return BattleError.None;
        }

        private BattleError Place(int instanceId, int slotIndex)
        {
            if (slotIndex < 0 || slotIndex >= _queueCapacity)
            {
                return BattleError.InvalidSlot;
            }

            if (_queue[slotIndex] != null)
            {
                return BattleError.SlotOccupied;
            }

            int handIndex = _hand.FindIndex(card => card.InstanceId == instanceId);
            if (handIndex >= 0)
            {
                var card = _hand[handIndex];
                var restriction = PlayRestriction(card);
                if (restriction != BattleError.None)
                {
                    return restriction;
                }

                _hand.RemoveAt(handIndex);
                _queue[slotIndex] = card;
                if (card.Definition.HasKeyword(CardKeyword.Gift))
                {
                    BeginSettlement(ResolveGift(slotIndex));
                }

                return BattleError.None;
            }

            int sourceSlot = FindQueuedSlot(instanceId);
            if (sourceSlot < 0)
            {
                return BattleError.CardUnavailable;
            }

            _queue[slotIndex] = _queue[sourceSlot];
            _queue[sourceSlot] = null;
            return BattleError.None;
        }

        private IEnumerable<BattleCardChoice> ResolveGift(int slotIndex)
        {
            bool wasBelowTarget = _benefit < _definition.BenefitTarget;
            foreach (var choice in ResolveQueueSlot(slotIndex, CreateQueueContext(slotIndex, IsQueueFull()), _immediateResolutions))
                yield return choice;
            _reachedTargetByGiftThisTurn |= wasBelowTarget && _benefit >= _definition.BenefitTarget;
        }

        private BattleError ReturnToHand(int instanceId)
        {
            int sourceSlot = FindQueuedSlot(instanceId);
            if (sourceSlot < 0)
            {
                return BattleError.CardUnavailable;
            }

            if (FreeHandSlots == 0)
            {
                return BattleError.HandFull;
            }

            AddToHand(_queue[sourceSlot]);
            _queue[sourceSlot] = null;
            return BattleError.None;
        }

        private int FindQueuedSlot(int instanceId)
        {
            return Array.FindIndex(_queue, 0, _queueCapacity, card => card?.InstanceId == instanceId);
        }

        private bool IsQueueFull()
        {
            return _queue.Count(card => card != null) >= _queueCapacity;
        }

        private CardEffectContext CreateQueueContext(int slotIndex, bool isQueueFull)
        {
            int pending = 0;
            int later = 0;
            for (int index = 0; index < _queueCapacity; index++)
            {
                if (_queue[index] != null && !_resolvingSlots[index])
                {
                    pending++;
                    if (index > slotIndex)
                    {
                        later++;
                    }
                }
            }

            return new CardEffectContext(_cardsPlayedThisTurn, later, isQueueFull, isLastCard: pending == 1);
        }

        private int FindPendingQueueSlot()
        {
            for (int index = 0; index < _queueCapacity; index++)
            {
                if (_queue[index] != null && !_resolvingSlots[index])
                {
                    return index;
                }
            }

            return -1;
        }

        private IEnumerable<BattleCardChoice> ResolveTurn()
        {
            foreach (var choice in SettleCurrentTurn())
                yield return choice;
            if (!PayTurnHealth())
                yield break;

            // 结算完整条队列后再判断胜负。提前达到收益目标也要结算剩余卡牌。
            if (_turn == _definition.TurnLimit)
            {
                _phase = _benefit >= _definition.BenefitTarget ? BattlePhase.Won : BattlePhase.Lost;
            }
            else
            {
                _turn++;
                _queueCapacity = _baseQueueCapacity;
                _playedThisTurn.Clear();
                _cardsPlayedThisTurn = 0;
                _reachedTargetByGiftThisTurn = false;
                EffectDrawsThisTurn = 0;
                _benefit += _turnBenefit;
                DrawCards((int)Math.Clamp((long)_definition.CardsPerTurn + _laterDraw, 1, int.MaxValue));
                RecordSettlementStep(BattleSettlementKind.TurnStarted, openingBenefit: _turnBenefit);
                foreach (var choice in ResolveStartOfTurn())
                    yield return choice;
            }
        }

        private IEnumerable<BattleCardChoice> SettleCurrentTurn()
        {
            _lastResolvedTurn = _turn;
            _lastResolutions.Clear();
            _lastResolutions.AddRange(_immediateResolutions);
            _immediateResolutions.Clear();

            // 先弃掉未入队的手牌。结算期间抽到的新牌保留在手里，供下一回合使用。
            _discardPile.AddRange(_hand);
            _hand.Clear();

            // 每次结算最左边仍有牌的槽。已空出来的槽可以接收新牌并参与本轮结算。
            // 当前牌完成自身效果后才腾出槽位并进入弃牌堆。
            // 因此抽牌能抽到已结算或未入队的牌，但抽不到当前牌或还在排队的牌。
            bool wasQueueFull = IsQueueFull();
            int slotIndex;
            while ((slotIndex = FindPendingQueueSlot()) >= 0)
            {
                foreach (var choice in ResolveQueueSlot(slotIndex, CreateQueueContext(slotIndex, wasQueueFull), _lastResolutions))
                    yield return choice;
            }
        }

        private bool PayTurnHealth()
        {
            if (_payTurnHealth?.Invoke(_turn) != false)
                return true;
            _phase = BattlePhase.Lost;
            return false;
        }

        private IEnumerable<BattleCardChoice> ResolveQueueSlot(int slotIndex, CardEffectContext context, List<CardResolution> resolutions)
        {
            var card = _queue[slotIndex];
            // 只有轮到这张牌时才检查打出资格，并在执行效果前标记已打出。
            bool played = PlayRestriction(card) == BattleError.None && _playedThisTurn.Add(card);
            if (played)
            {
                _resolvingSlots[slotIndex] = true;
                _cardsPlayedThisTurn++;
                RecordSettlementStep(BattleSettlementKind.CardStarted, card, slotIndex);
                foreach (var choice in CardEffectResolver.Resolve(card, slotIndex, card.Definition.Effects, context, this, resolutions))
                    yield return choice;
                _resolvingSlots[slotIndex] = false;
            }

            _queue[slotIndex] = null;
            // 馈赠和消耗的移除规则只作用于实际打出的牌。
            if (played && card.Definition.HasKeyword(CardKeyword.Gift))
            {
                _deck.Remove(card);
            }
            else if (!played || !card.Definition.HasKeyword(CardKeyword.Exhaust))
            {
                _discardPile.Add(card);
            }
            RecordSettlementStep(BattleSettlementKind.CardExited, card, slotIndex, cardWasPlayed: played);
        }

        internal void RecordEffect(CardInstance card, int slotIndex, CardEffectResolution effect)
        {
            _benefit += effect.BenefitGained;
            RecordSettlementStep(BattleSettlementKind.EffectResolved, card, slotIndex, effect);
        }

        private void RecordSettlementStep(BattleSettlementKind kind, CardInstance card = null, int slotIndex = -1,
            CardEffectResolution effect = null, bool cardWasPlayed = true, long openingBenefit = 0)
        {
            int visibleSlots = Math.Max(_queueCapacity, Array.FindLastIndex(_queue, queued => queued != null) + 1);
            _settlementSteps.Add(new BattleSettlementStep(kind, _turn, _queueCapacity, _queue.Take(visibleSlots), _hand,
                _drawPile.Count, _discardPile.Count, card, slotIndex, effect, cardWasPlayed, openingBenefit));
        }

        internal IEnumerable<BattleCardChoice> ResolveNextQueuedCard(List<CardResolution> resolutions)
        {
            int slotIndex = FindPendingQueueSlot();
            return slotIndex < 0 ? null : ResolveQueueSlot(slotIndex, CreateQueueContext(slotIndex, IsQueueFull()), resolutions);
        }

        internal int ChangeQueueCapacity(int delta)
        {
            int previous = _queueCapacity;
            _queueCapacity = (int)Math.Clamp((long)previous + delta, BattleSnapshot.MinQueueCapacity, BattleSnapshot.MaxQueueCapacity);
            if (_queueCapacity < previous)
            {
                // 正在结算的牌继续占槽，哪怕原槽位被缩到可用范围之外。
                int remaining = _queueCapacity - _resolvingSlots.Count(active => active);
                int destination = 0;
                for (int index = 0; index < _queue.Length; index++)
                {
                    var card = _queue[index];
                    if (card == null || _resolvingSlots[index])
                    {
                        continue;
                    }

                    _queue[index] = null;
                    if (remaining > 0)
                    {
                        // 原位保留正在结算的牌，其余牌按原槽序填入左侧的空槽。
                        while (_resolvingSlots[destination])
                        {
                            destination++;
                        }
                        _queue[destination++] = card;
                        remaining--;
                    }
                    else if (FreeHandSlots > 0)
                    {
                        AddToHand(card);
                    }
                    else
                    {
                        _discardPile.Add(card);
                    }
                }
            }

            return _queueCapacity - previous;
        }

        private BattleError FinishEarly()
        {
            if (_benefit < _definition.BenefitTarget)
            {
                return BattleError.TargetNotMet;
            }

            bool pendingCards = Array.Exists(_queue, card => card != null);
            if (pendingCards && !_reachedTargetByGiftThisTurn)
            {
                return BattleError.QueueNotEmpty;
            }
            return BeginSettlement(FinishEarlySettlement(pendingCards || (_payTurnHealth != null && _immediateResolutions.Count > 0)));
        }

        private IEnumerable<BattleCardChoice> FinishEarlySettlement(bool settleTurn)
        {
            if (settleTurn)
            {
                foreach (var choice in SettleCurrentTurn())
                    yield return choice;
                if (!PayTurnHealth())
                    yield break;
            }

            FinishedEarly = true;
            _phase = BattlePhase.Won;
        }

        private IEnumerable<BattleCardChoice> ResolveStartOfTurn()
        {
            _startOfTurnResolutions.Clear();
            // 先取走到期的操作，处理期间新增的排程留给再下一回合。
            var scheduled = _nextTurnOperations.ToArray();
            _nextTurnOperations.Clear();
            foreach (var (card, slotIndex, operation) in scheduled)
            {
                var context = new CardEffectContext(0, 0, isQueueFull: false, isLastCard: false, hasQueuePosition: false);
                foreach (var choice in CardEffectResolver.Resolve(card, slotIndex, new[] { operation }, context, this, _startOfTurnResolutions))
                    yield return choice;
            }
        }

        internal bool ScheduleNextTurn(CardInstance card, int slotIndex, CardEffect operation)
        {
            if (_turn == _definition.TurnLimit)
            {
                return false;
            }

            _nextTurnOperations.Add((card, slotIndex, operation));
            return true;
        }

        internal int MoveCards(CardEffect effect)
        {
            var source = CardsInZone(effect.Source);
            int count = SpaceLimitedCount(effect.Destination, effect.Amount);
            var selected = MatchingCards(source, effect).Take(count).ToList();
            foreach (var card in selected)
            {
                source.Remove(card);
            }

            PutCards(effect.Destination, selected);
            return selected.Count;
        }

        internal BattleCardChoice CreateDiscardChoice(CardInstance trigger, CardEffect effect) =>
            _discardPile.Count == 0 || SpaceLimitedCount(effect.Destination, 1) == 0
                ? null
                : new BattleCardChoice(trigger, effect, _discardPile.OrderBy(card => card.Definition.Id, StringComparer.Ordinal)
                    .ThenBy(card => card.InstanceId));

        internal int MoveChosenDiscardCard(CardEffectZone destination)
        {
            var card = _chosenCard;
            _chosenCard = null;
            if (card == null)
                return 0;

            _discardPile.Remove(card);
            PutCards(destination, new[] { card });
            return 1;
        }

        internal bool PushToQueue(CardEffect effect)
        {
            if (IsQueueFull())
            {
                return false;
            }

            int slotIndex = Array.FindIndex(_queue, 0, _queueCapacity, card => card == null);
            var source = CardsInZone(effect.Source);
            var selected = MatchingCards(source, effect).FirstOrDefault();
            if (selected == null)
            {
                return false;
            }

            source.Remove(selected);
            _queue[slotIndex] = selected;
            return true;
        }

        private BattleError PlayRestriction(CardInstance card)
        {
            if (card.Definition.HasKeyword(CardKeyword.Curse))
            {
                return BattleError.CurseCannotBePlayed;
            }
            return _turn < _definition.TurnLimit && card.Definition.HasKeyword(CardKeyword.Emergency)
                ? BattleError.CardRequiresFinalTurn : BattleError.None;
        }

        private List<CardInstance> CardsInZone(CardEffectZone source) => source switch
        {
            CardEffectZone.Hand => _hand,
            CardEffectZone.DrawPile or CardEffectZone.DrawPileTop or CardEffectZone.DrawPileBottom => _drawPile,
            CardEffectZone.DiscardPile => _discardPile,
            _ => throw new ArgumentOutOfRangeException(nameof(source))
        };

        private static IEnumerable<CardInstance> MatchingCards(List<CardInstance> source, CardEffect effect)
        {
            // 检索扫描整个来源。抽牌堆默认从顶到底，按底端检索时反向；其余卡牌的顺序不变。
            IEnumerable<CardInstance> ordered = effect.Source == CardEffectZone.DrawPileBottom ? source : Enumerable.Reverse(source);
            return ordered.Where(card => (effect.Card == null || card.Definition.Id == effect.Card.Id)
                && card.Definition.HasKeyword(effect.RequiredKeywords));
        }

        internal int CreateCards(CardEffect effect)
        {
            int count = SpaceLimitedCount(effect.Destination, effect.Amount);
            var cards = new List<CardInstance>(count);
            for (int index = 0; index < count; index++)
            {
                // 局内临时牌使用负编号，拖拽和回放可以区分它与局外牌组中的实例。
                cards.Add(new CardInstance(_nextTemporaryInstanceId--, effect.Card));
            }

            PutCards(effect.Destination, cards);
            return cards.Count;
        }

        private int SpaceLimitedCount(CardEffectZone destination, int count)
        {
            return destination == CardEffectZone.Hand ? Math.Min(count, FreeHandSlots) : count;
        }

        private void PutCards(CardEffectZone destination, IEnumerable<CardInstance> cards)
        {
            switch (destination)
            {
                case CardEffectZone.Hand:
                    foreach (var card in cards)
                    {
                        AddToHand(card);
                    }
                    break;
                case CardEffectZone.DiscardPile:
                    _discardPile.AddRange(cards);
                    break;
                case CardEffectZone.DrawPileTop:
                    _drawPile.AddRange(cards.Reverse());
                    break;
                case CardEffectZone.DrawPileBottom:
                    _drawPile.InsertRange(0, cards.Reverse());
                    break;
                case CardEffectZone.Removed:
                    // 来源处已移除此实例。局外牌组仍持有原牌。
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(destination));
            }
        }

        private void AddToHand(CardInstance card)
        {
            _playedThisTurn.Remove(card);
            _hand.Add(card);
        }

        internal int DrawFromEffect(int count)
        {
            int drawn = DrawCards(count);
            EffectDrawsThisTurn += drawn;
            return drawn;
        }

        private int DrawCards(int count)
        {
            // 先限制抽牌数量，确保无空位时既不消耗抽牌堆，也不触发重洗。
            count = Math.Min(count, FreeHandSlots);
            int drawn = 0;
            while (drawn < count)
            {
                // 抽牌堆用完才重洗弃牌堆。两堆都空时保留已抽到的牌并停止。
                if (_drawPile.Count == 0)
                {
                    if (_discardPile.Count == 0)
                    {
                        break;
                    }

                    _drawPile.AddRange(_discardPile);
                    _discardPile.Clear();
                    _random.Shuffle(_drawPile);
                }

                int top = _drawPile.Count - 1;
                AddToHand(_drawPile[top]);
                _drawPile.RemoveAt(top);
                drawn++;
            }

            return drawn;
        }

        // 只有 RunSession 在确认消耗 Insight 后会读取这个快照。第一项是下一张抽到的牌。
        internal IReadOnlyList<CardDefinition> GetDrawOrder()
        {
            var nextCards = new CardDefinition[_drawPile.Count];
            for (int index = 0; index < _drawPile.Count; index++)
            {
                nextCards[index] = _drawPile[_drawPile.Count - 1 - index].Definition;
            }

            return Array.AsReadOnly(nextCards);
        }

        private static IEnumerable<PileCardSummary> SummarizePile(IEnumerable<CardInstance> pile)
        {
            // 先按定义合计，然后固定排序。同 ID 的不同定义按原牌组实例编号区分，
            // 所以快照的排列也不会保留抽牌堆或弃牌堆的实际顺序。
            return pile.GroupBy(card => card.Definition)
                .OrderBy(group => group.Key.Id, StringComparer.Ordinal)
                .ThenBy(group => group.Min(card => card.InstanceId))
                .Select(group => new PileCardSummary(group.Key, group.Count()));
        }

        private BattleSnapshot CreateSnapshot(int revision)
        {
            return new BattleSnapshot(
                revision, _definition.Scenario, _phase, _turn, _definition.TurnLimit,
                _benefit, _definition.BenefitTarget, _hand, _queue.Take(_queueCapacity), _drawPile.Count,
                _discardPile.Count, _lastResolvedTurn, _lastResolutions, _immediateResolutions,
                SummarizePile(_drawPile), SummarizePile(_discardPile), _startOfTurnResolutions,
                canFinishWithQueuedCards: _reachedTargetByGiftThisTurn, pendingCardChoice: _pendingCardChoice);
        }
    }
}
