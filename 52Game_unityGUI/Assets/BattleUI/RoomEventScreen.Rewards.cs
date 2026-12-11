using System.Linq;
using Game.Contracts;
using Game.Core;
using UnityEngine.UIElements;

namespace Game.UnityUI
{
    public sealed partial class RoomEventScreen
    {
        private void RenderRewardPackages(VisualElement context, VisualElement stage)
        {
            AddContext(context, "奖励包", _chapter.Title, _chapter.Text);
            AddStoryHints(context);
            if (_run.CurrentRoom.Kind == MapRoomKind.Reward && _run.AvailableRewardRoomRecovery > 0)
                context.Add(Label($"选择任意奖励包可恢复 {_run.AvailableRewardRoomRecovery} 点{_run.Scenario.HealthName}。",
                    "room-event-option-description", "run-reward-room-recovery"));

            var indices = Enumerable.Range(0, _run.RewardPackages.Count);
            if (_run.ActiveEvent is RewardRoomEvent)
                indices = ShuffleRewardOptions(indices);

            foreach (int index in indices)
            {
                var package = _run.RewardPackages[index];
                bool revealed = _run.IsOptionRevealed(index);
                string preview = !revealed ? null : package.Items.Count == 0 ? "无额外奖励"
                    : string.Join("\n", package.Items.Select(RewardPreview));
                var footer = AddOption(stage, package.Title, package.Description, preview, $"run-reward-package-{index}", () =>
                {
                    if (_run.SelectRewardPackage(index, out var defeat))
                    {
                        if (defeat != null)
                            PresentResult(defeat);
                        else
                            Render(animate: true);
                    }
                });
                footer.parent.AddToClassList("room-package-option");
                if (!string.IsNullOrEmpty(package.CommitmentHint))
                {
                    var hint = Label(package.CommitmentHint, "room-event-option-description");
                    hint.AddToClassList("room-event-commitment");
                    footer.parent.Insert(footer.parent.childCount - 1, hint);
                }
                AddInsightButton(footer, index, revealed, subject: "内容");
            }
        }

        private void RenderRewardReceipt(VisualElement context, VisualElement composition, RewardReceipt receipt)
        {
            var package = receipt.Package;
            string outcome = receipt.Outcome ?? package.Description;
            AddContext(context, "奖励清单", package.Title, outcome);
            AddStoryRecall(context, outcome);

            var column = Element("room-event-stage");
            composition.Add(column);
            var list = new ScrollView(ScrollViewMode.Vertical)
            {
                name = "run-reward-receipt",
                horizontalScrollerVisibility = ScrollerVisibility.Hidden
            };
            list.AddToClassList("room-receipt-list");
            column.Add(list);
            var footer = Element("room-receipt-footer");
            column.Add(footer);
            var pending = Label("继续将放弃尚未领取的奖励。", "room-receipt-hint");
            footer.Add(pending);
            footer.Add(Button("继续", "room-event-primary", "run-receipt-continue", () =>
            {
                if (_run.FinishRewardPackage())
                    ReturnToMap();
            }));
            UpdatePendingHint();

            if (package.Items.Count == 0)
                list.Add(Label("本次行动没有额外奖励。", "room-receipt-empty"));

            for (int index = 0; index < package.Items.Count; index++)
            {
                int selected = index;
                var item = package.Items[index];
                var row = Element("room-receipt-row", $"run-reward-item-{index}");
                var copy = Element("room-receipt-copy");
                row.Add(copy);
                var title = Label(string.Empty, "room-receipt-title");
                var detail = Label(string.Empty, "room-receipt-detail");
                copy.Add(title);
                copy.Add(detail);
                if (item.NeedsChoice)
                {
                    var choose = Button("选择", "room-event-primary room-receipt-choose",
                        $"run-reward-item-choose-{index}", () =>
                        {
                            if (item.Kind == RewardItemKind.ClaimPlan)
                            {
                                if (_run.ResolveRewardItem(selected, 0))
                                    RefreshItem();
                                return;
                            }
                            OpenRewardItem(item, selected, row.Q<Button>(), RefreshItem);

                            void RefreshItem()
                            {
                                UpdateReceiptRow(row, title, detail, item, receipt.Results[selected]);
                                UpdatePendingHint();
                            }
                        });
                    row.Add(choose);
                }
                UpdateReceiptRow(row, title, detail, item, receipt.Results[index]);
                list.Add(row);
            }

            void UpdatePendingHint() => pending.style.display = receipt.Results.Any(result => result == null)
                ? DisplayStyle.Flex : DisplayStyle.None;
        }

        private void UpdateReceiptRow(VisualElement row, Label title, Label detail, RewardItem item, RoomChoiceResult result)
        {
            title.text = RewardItemTitle(item, result);
            detail.text = RewardItemDetail(item, result);
            detail.style.display = string.IsNullOrEmpty(detail.text) ? DisplayStyle.None : DisplayStyle.Flex;
            row.EnableInClassList("is-complete", result != null);
            if (row.Q<Button>() is Button choose)
            {
                choose.text = item.Kind == RewardItemKind.ClaimPlan
                    ? result != null ? "✓ 已获取" : "获取"
                    : result != null ? "✓ 已完成" : "选择";
                choose.SetEnabled(result == null && (item.Kind != RewardItemKind.RemoveCard || _run.Deck.Cards.Count > 1));
            }
        }

        private void OpenRewardItem(RewardItem item, int index, Button opener, System.Action complete)
        {
            bool removing = item.Kind == RewardItemKind.RemoveCard;
            var deck = removing ? _run.Deck.Cards.ToArray() : null;
            var cards = removing ? deck.Select(card => card.Definition).ToArray() : item.Candidates;
            OpenCardRewardDialog(cards, selected =>
            {
                if (!_run.ResolveRewardItem(index, removing ? deck[selected].InstanceId : selected))
                    return false;
                complete();
                return true;
            }, opener: opener, removing: removing, canDefer: true);
        }

        private string RewardPreview(RewardItem item)
        {
            string title = RewardItemTitle(item, null);
            return item.Kind switch
            {
                RewardItemKind.ChooseCard => $"{title} · {string.Join("、", item.Candidates.Select(card => card.Name))}（选一张）",
                RewardItemKind.StarterDeck => $"{title} · {RewardItemDetail(item, null)}",
                RewardItemKind.Bonus or RewardItemKind.ClaimPlan => $"{title}\n{RewardItemDetail(item, null)}",
                _ => title
            };
        }

        private string RewardItemTitle(RewardItem item, RoomChoiceResult result) => item.Kind switch
        {
            RewardItemKind.Health => $"{_run.Scenario.HealthName} {result?.FundsDelta ?? item.Amount:+0;-0;0}",
            RewardItemKind.Insight => $"Insight {result?.InsightGain ?? item.Amount:+0;-0;0}",
            RewardItemKind.StarterDeck => $"初始套牌 · {item.Starter.Cards.Count} 张",
            RewardItemKind.Card => $"获得{(item.Card.HasKeyword(CardKeyword.Curse) ? "诅咒牌" : "卡牌")} · {item.Card.Name}",
            RewardItemKind.Bonus or RewardItemKind.ClaimPlan => $"{_run.Scenario.BonusName} · {item.Facility.Name}",
            RewardItemKind.ChooseCard => "卡牌奖励",
            RewardItemKind.RemoveCard => "选择一张卡牌删除",
            _ => string.Empty
        };

        private string RewardItemDetail(RewardItem item, RoomChoiceResult result) => item.Kind switch
        {
            RewardItemKind.StarterDeck => string.Join("、", item.Starter.Cards.GroupBy(card => card.Id)
                .Select(cards => $"{cards.First().Name} ×{cards.Count()}")),
            RewardItemKind.Card => item.Card.HasKeyword(CardKeyword.Curse) ? "诅咒 · 无法打出"
                : string.Join("\n", item.Card.Effects.Select(effect => BattleScreenText.Effect(effect, _run.Scenario.BenefitName))),
            RewardItemKind.Bonus or RewardItemKind.ClaimPlan => BattleScreenText.Bonus(item.Facility, _run.Scenario, result?.FacilityLevel ?? 1),
            RewardItemKind.ChooseCard => result?.Card != null ? $"已获得「{result.Card.Name}」"
                : $"从 {item.Candidates.Count} 张候选卡牌中选 1 张。",
            RewardItemKind.RemoveCard => result?.RemovedCard != null ? $"已移除「{result.RemovedCard.Name}」" : null,
            _ => null
        };
    }
}
