using System;
using System.Linq;
using Game.Content;
using Game.Contracts;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game.UnityUI
{
    public sealed partial class RunScreen
    {
        private void OpenCardCatalog()
        {
            var scroll = OpenDetails("卡牌图鉴", "open-card-catalog");
            if (scroll == null)
                return;

            var drawer = scroll.parent;
            drawer.AddToClassList("run-catalog-drawer");

            var scenarios = ScenarioCatalog.All.ToList();
            var scenario = _selectedScenario;
            var cards = CardCatalog.ForRun(scenario.Run);
            var filters = Element("run-catalog-filters");
            drawer.Insert(drawer.IndexOf(scroll), filters);
            var scenarioField = new DropdownField("剧本", scenarios.Select(item => item.Terms.Name).ToList(),
                scenarios.IndexOf(scenario)) { name = "catalog-scenario" };
            scenarioField.AddToClassList("run-catalog-scenario");
            filters.Add(scenarioField);
            var search = new TextField("搜索") { name = "catalog-search", tooltip = "按牌名、卡牌 ID 或关键字搜索" };
            search.AddToClassList("run-catalog-search");
            filters.Add(search);
            var count = Label(string.Empty, "run-deck-count run-catalog-count", "catalog-count");
            filters.Add(count);
            var grid = Element("card-browse-grid", "catalog-cards");
            scroll.Add(grid);

            void Refresh()
            {
                string query = search.value?.Trim() ?? string.Empty;
                var visible = cards.Where(card => query.Length == 0
                    || card.Name.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0
                    || card.Id.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0
                    || BattleScreenText.Keywords(card).Contains(query)
                    || RarityName(card).Contains(query))
                    .OrderBy(card => card.Rarity)
                    .ThenBy(card => card.Name, StringComparer.CurrentCulture).ToArray();

                grid.Clear();
                count.text = $"{visible.Length} / {cards.Count} 张";
                scroll.scrollOffset = Vector2.zero;
                if (visible.Length == 0)
                    grid.Add(Label("没有符合条件的卡牌。", "run-deck-info", "catalog-empty"));
                foreach (var card in visible)
                    grid.Add(CardFrame.CreateBrowseTile(card, scenario.Terms, $"catalog-card-{card.Id}",
                        includeFlavorText: true));
            }

            scenarioField.RegisterValueChangedCallback(_ =>
            {
                scenario = scenarios[scenarioField.index];
                cards = CardCatalog.ForRun(scenario.Run);
                Refresh();
            });
            search.RegisterValueChangedCallback(_ => Refresh());
            Refresh();
        }

        private static string RarityName(CardDefinition card) => card.Rarity == CardRarity.Rare ? "稀有" : "普通";
    }
}
