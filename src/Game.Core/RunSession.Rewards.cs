using System;
using System.Collections.Generic;
using System.Linq;
using Game.Contracts;

namespace Game.Core
{
    public enum RewardItemKind
    {
        Health,
        Insight,
        StarterDeck,
        Card,
        Bonus,
        ChooseCard,
        RemoveCard,
        ClaimPlan
    }

    public sealed class RewardItem
    {
        internal RewardItem(RewardItemKind kind, int amount = 0, StarterSet starter = null, CardDefinition card = null,
            FacilityDefinition facility = null, IReadOnlyList<CardDefinition> candidates = null)
        {
            Kind = kind;
            Amount = amount;
            Starter = starter;
            Card = card;
            Facility = facility;
            Candidates = candidates ?? Array.Empty<CardDefinition>();
        }

        public RewardItemKind Kind { get; }
        public int Amount { get; }
        public StarterSet Starter { get; }
        public CardDefinition Card { get; }
        public FacilityDefinition Facility { get; }
        public IReadOnlyList<CardDefinition> Candidates { get; }
        public bool NeedsChoice => Kind is RewardItemKind.ChooseCard or RewardItemKind.RemoveCard or RewardItemKind.ClaimPlan;
    }

    public sealed class RewardPackage
    {
        internal RewardPackage(string title, string description, string outcome, IEnumerable<RewardItem> items,
            string commitmentHint = null, StoryChoice storyChoice = null)
        {
            Title = title;
            Description = description;
            Outcome = outcome;
            Items = new List<RewardItem>(items).AsReadOnly();
            CommitmentHint = commitmentHint;
            StoryChoice = storyChoice;
        }

        public string Title { get; }
        public string Description { get; }
        public string Outcome { get; }
        public IReadOnlyList<RewardItem> Items { get; }
        public string CommitmentHint { get; }
        public StoryChoice StoryChoice { get; }
    }

    public sealed class RewardReceipt
    {
        private readonly RoomChoiceResult[] _results;

        internal RewardReceipt(RewardPackage package, string outcome)
        {
            Package = package;
            Outcome = outcome;
            _results = new RoomChoiceResult[package.Items.Count];
            Results = Array.AsReadOnly(_results);
        }

        public RewardPackage Package { get; }
        public string Outcome { get; }
        /// <summary>与奖励条目一一对应，尚未选择的条目为 null。</summary>
        public IReadOnlyList<RoomChoiceResult> Results { get; }

        internal void Complete(int index, RoomChoiceResult result) => _results[index] = result;
    }

    public sealed partial class RunSession
    {
        public bool UsesRewardPackages => _definition.UseRewardPackages;
        public IReadOnlyList<RewardPackage> RewardPackages { get; private set; } = Array.Empty<RewardPackage>();
        public RewardReceipt ActiveRewardReceipt { get; private set; }

        public bool SelectRewardPackage(int index, out RoomChoiceResult defeat)
        {
            defeat = null;
            if (ActiveRewardReceipt != null || index < 0 || index >= RewardPackages.Count)
            {
                return false;
            }

            var package = RewardPackages[index];
            var receipt = ApplyRewardPackage(package);
            if (State.Funds == 0)
            {
                defeat = new RoomChoiceResult(package.Title, receipt.Results.Sum(result => result?.FundsDelta ?? 0),
                    receipt.Results.FirstOrDefault(result => result?.Card != null)?.Card,
                    receipt.Results.FirstOrDefault(result => result?.Facility != null)?.Facility,
                    receipt.Results.Sum(result => result?.InsightGain ?? 0), receipt.Outcome);
                CloseRoom(RunActionKind.SelectRewardPackage, index);
            }
            else
            {
                Record(RunActionKind.SelectRewardPackage, index, 0);
                MarkCheckpoint();
            }
            return true;
        }

        /// <summary>领牌时传入候选索引，删牌时传入实例编号，获取方案时传入 0。</summary>
        public bool ResolveRewardItem(int index, int choice)
        {
            var receipt = ActiveRewardReceipt;
            if (receipt == null || index < 0 || index >= receipt.Results.Count || receipt.Results[index] != null)
            {
                return false;
            }

            var item = receipt.Package.Items[index];
            RoomChoiceResult result;
            if (item.Kind == RewardItemKind.ChooseCard && choice >= 0 && choice < item.Candidates.Count)
            {
                result = GrantReward(item.Candidates[choice], null, null);
            }
            else if (item.Kind == RewardItemKind.RemoveCard && Deck.Cards.Count > 1)
            {
                var card = Deck.Cards.FirstOrDefault(candidate => candidate.InstanceId == choice);
                if (card == null)
                {
                    return false;
                }
                Deck.Remove(card);
                result = new RoomChoiceResult(receipt.Package.Title, 0, null, null, removedCard: card.Definition);
            }
            else if (item.Kind == RewardItemKind.ClaimPlan && choice == 0 && CanClaim(item.Facility))
            {
                result = GrantReward(null, item.Facility, null);
            }
            else
            {
                return false;
            }

            receipt.Complete(index, result);
            Record(RunActionKind.ResolveRewardItem, choice, index);
            MarkCheckpoint();
            return true;
        }

        public bool FinishRewardPackage()
        {
            if (ActiveRewardReceipt == null)
            {
                return false;
            }

            CloseRewardRoom(RunActionKind.FinishRewardPackage, 0);
            return true;
        }

        private void PrepareRewardPackages(int recovery = 0)
        {
            if (Phase == RunPhase.ChooseStarter)
            {
                RewardPackages = Array.AsReadOnly(StarterSets.Select((starter, index) =>
                    new RewardPackage(starter.Name, starter.OpeningChoice?.Description ?? StarterPackageDescription(index),
                        starter.OpeningChoice?.Outcome, new[] { new RewardItem(RewardItemKind.StarterDeck, starter: starter) },
                        storyChoice: starter.OpeningChoice))
                    .ToArray());
            }
            else if (ActiveEvent is StoryRoomEvent story)
            {
                if (story.FixedCard != null)
                {
                    var package = new RewardPackage(story.Name, story.Description, story.FixedOutcome,
                        new[] { new RewardItem(RewardItemKind.Card, card: story.FixedCard) });
                    ApplyRewardPackage(package);
                    return;
                }

                RewardPackages = Array.AsReadOnly(story.Choices.Select(StoryPackage).ToArray());
            }
            else if (ActiveEvent is RewardRoomEvent reward)
            {
                RewardPackages = CreateBattleAndRoomPackages(reward, recovery);
            }
        }

        private RewardPackage StoryPackage(StoryChoice choice)
        {
            var items = new List<RewardItem>();
            if (choice.FundsDelta != 0)
                items.Add(new RewardItem(RewardItemKind.Health, amount: choice.FundsDelta));
            if (choice.InsightGain != 0)
                items.Add(new RewardItem(RewardItemKind.Insight, amount: choice.InsightGain));
            if (choice.Card != null)
                items.Add(new RewardItem(RewardItemKind.Card, card: choice.Card));
            if (choice.Facility != null && CanClaim(choice.Facility))
                items.Add(PlanItem(choice.Facility, binding: !string.IsNullOrWhiteSpace(choice.CommitmentHint)));
            return new RewardPackage(choice.Name, choice.Description, choice.Outcome, items, choice.CommitmentHint, choice);
        }

        private IReadOnlyList<RewardPackage> CreateBattleAndRoomPackages(RewardRoomEvent room, int recovery)
        {
            var packages = new List<RewardPackage>();
            // 普通包的每个候选独立判定，方案包附带的选牌也单独抽取。旧版保留战后整场一次判定。
            var rarePool = !room.IsRare && !IsPractice && _definition.RareChancePerCandidate > 0
                ? _definition.RareCards.ToList() : null;
            var cardCompanion = room.Options.LastOrDefault(option => option.Card != null || option.CardChoices.Count > 0);
            for (int index = 0; index < room.Options.Count; index++)
            {
                var option = room.Options[index];
                var approach = CardRewardApproaches[Math.Min(index, CardRewardApproaches.Length - 1)];
                string title = option.Title ?? approach.Title;
                bool bonus = option.Facility != null || option.RemovesCard;
                string description = option.Card != null ? approach.Description : option.Description ?? (bonus
                    ? "与现场联络人核对交接记录，商量后续的协作安排。" : approach.Description);
                var items = new List<RewardItem>();
                if (recovery != 0)
                    items.Add(new RewardItem(RewardItemKind.Health, amount: recovery));
                if (bonus && cardCompanion != null)
                    items.Add(ToRewardItem(cardCompanion, rarePool));
                items.Add(ToRewardItem(option, rarePool));
                packages.Add(new RewardPackage(title, description, option.Outcome ?? RewardOutcome(null), items));
            }
            if (packages.Count == 0)
            {
                var items = recovery != 0 ? new[] { new RewardItem(RewardItemKind.Health, amount: recovery) }
                    : Array.Empty<RewardItem>();
                packages.Add(new RewardPackage("整理行动记录", "与队员整理这次留下的材料，准备前往下一站。",
                    RewardOutcome("队员归档了本次的行动记录。"), items));
            }
            return packages.AsReadOnly();
        }

        private RewardItem ToRewardItem(RunReward reward, List<CardDefinition> rarePool)
        {
            if (reward.RemovesCard)
                return new RewardItem(RewardItemKind.RemoveCard);
            if (reward.Facility != null)
                return PlanItem(reward.Facility);
            if (reward.CardChoices.Count > 1)
            {
                if (rarePool == null)
                    return new RewardItem(RewardItemKind.ChooseCard, candidates: reward.CardChoices);

                var candidates = reward.CardChoices.ToArray();
                for (int slot = 0; slot < candidates.Length; slot++)
                {
                    if (rarePool.Count == 0 || _random.Next(100) >= _definition.RareChancePerCandidate)
                        continue;
                    int index = _random.Next(rarePool.Count);
                    candidates[slot] = rarePool[index];
                    rarePool.RemoveAt(index);
                }
                return new RewardItem(RewardItemKind.ChooseCard, candidates: Array.AsReadOnly(candidates));
            }
            return new RewardItem(RewardItemKind.Card, card: reward.Card ?? reward.CardChoices[0]);
        }

        private RewardItem PlanItem(FacilityDefinition facility, bool binding = false) =>
            new RewardItem(_definition.ManualPlans && !binding ? RewardItemKind.ClaimPlan : RewardItemKind.Bonus, facility: facility);

        private string StarterPackageDescription(int index) => (Scenario.Id, index == 0) switch
        {
            ("technology", true) => "先把研发站已有的实验记录整理出来，按原计划开始验证。",
            ("technology", false) => "召集团队核对试验分工，带上合作组送来的材料。",
            ("culture", true) => "先翻检馆内的档案，沿已有的藏品线索筹备展陈。",
            ("culture", false) => "去合作馆与同事会合，一起准备第一批展陈资料。",
            ("economy", true) => "先摸清已有项目的订单和库存，再安排第一阶段的工作。",
            ("economy", false) => "与合作方碰面，看看哪些事项可以从第一站开始一起推进。",
            (_, true) => "先核点已有资料，按原计划行动。",
            _ => "与同行的队员碰面，一起准备第一次行动。"
        };

        private RewardReceipt ApplyRewardPackage(RewardPackage package)
        {
            var receipt = new RewardReceipt(package, ResolveStoryText(package.Outcome, package.StoryChoice?.ConditionalOutcome));
            for (int index = 0; index < package.Items.Count; index++)
            {
                var item = package.Items[index];
                if (!item.NeedsChoice)
                {
                    receipt.Complete(index, GrantFixedReward(package.Title, item));
                }
            }
            ApplyStoryFlags(package.StoryChoice);
            ActiveRewardReceipt = receipt;
            return receipt;
        }

        private RoomChoiceResult GrantFixedReward(string title, RewardItem item)
        {
            switch (item.Kind)
            {
                case RewardItemKind.Health:
                    int before = State.Funds;
                    State.ChangeFunds(item.Amount);
                    return new RoomChoiceResult(title, State.Funds - before, null, null);
                case RewardItemKind.Insight:
                    return new RoomChoiceResult(title, 0, null, null, State.GainInsight(item.Amount));
                case RewardItemKind.StarterDeck:
                    _chosenStarter = item.Starter;
                    State.Deck = new PlayerDeck(item.Starter.Cards);
                    return new RoomChoiceResult(title, 0, null, null, starter: item.Starter);
                default:
                    return GrantReward(item.Card, item.Facility, null);
            }
        }
    }
}
