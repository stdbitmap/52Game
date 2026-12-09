using System;
using System.Globalization;
using System.Linq;
using Game.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game.UnityUI
{
    internal sealed class StoryChapter
    {
        private StoryChapter(string title, string subtitle, string text, string[] hints)
        {
            Title = title;
            Subtitle = subtitle;
            Text = text;
            Hints = hints;
        }

        internal string Title { get; }
        internal string Subtitle { get; }
        internal string Text { get; }
        internal string[] Hints { get; }

        internal static StoryChapter ForRoom(RunSession run)
        {
            var level = run.CurrentLevel;
            var story = run.ActiveEvent as StoryRoomEvent;
            var kind = run.CurrentRoom.Kind;
            bool victory = run.Phase == RunPhase.ChooseReward && kind is MapRoomKind.Battle or MapRoomKind.Boss;
            string title = level?.Name ?? story?.Name ?? (kind switch
            {
                MapRoomKind.Start => "出发准备",
                MapRoomKind.Battle => run.Scenario.Text.BattleTitle,
                MapRoomKind.Boss => run.Scenario.Text.BossTitle,
                MapRoomKind.RareReward => "阶段交接",
                _ => "行动补给"
            });
            string narrative;
            if (victory)
            {
                narrative = string.IsNullOrWhiteSpace(level?.Aftermath)
                    ? "挑战结项后，参与人员把经验和后续建议整理成一份记录。" : level.Aftermath;
            }
            else if (level != null)
            {
                narrative = $"{level.Period}\n\n{run.CurrentBriefing}";
            }
            else
            {
                narrative = story?.Description ?? (kind is MapRoomKind.Start or MapRoomKind.Battle or MapRoomKind.Boss
                    ? run.Scenario.Text.Briefing : "你在行动站与现场联络人碰面，清点这一站的交接材料，商量接下来的安排。");
            }
            if (!victory && run.CurrentStageIntro is string stageIntro)
                narrative = stageIntro + "\n\n" + narrative;
            string[] hints = story == null ? Array.Empty<string>() : story.Choices
                .Where(choice => !string.IsNullOrWhiteSpace(choice.CommitmentHint))
                .Select(choice => $"{choice.Name} · {choice.CommitmentHint}").ToArray();
            string subtitle = victory ? "战斗奖励" : LevelText.Subtitle(kind, level);
            return new StoryChapter(title, subtitle, narrative, hints);
        }
    }

    internal static class StoryPlayback
    {
        internal const string SpeedPreference = "52Game.StoryCharactersPerSecond";
        internal const int DefaultSpeed = 36;
        internal const int MaximumSpeed = 90;

        internal static Button ShowAllButton()
        {
            var button = new Button { name = "story-show-all", text = "显示全文" };
            button.AddToClassList("story-show-all");
            return button;
        }

        internal static void AddText(ScrollView scroll, StoryChapter chapter, string proseClass)
        {
            AddLine(chapter.Text, proseClass, "story-playback-text");
            foreach (string hint in chapter.Hints)
                AddLine(hint, "story-playback-hint", null);

            void AddLine(string text, string style, string name)
            {
                var label = new Label(text ?? string.Empty) { name = name, enableRichText = false };
                label.AddToClassList(style);
                label.AddToClassList("story-playback-line");
                scroll.Add(label);
            }
        }

        internal static void Play(VisualElement host, ScrollView scroll, Button showAll, GameAudio audio,
            Action finished, long startDelay, long linger, bool showImmediately = false)
        {
            if (showImmediately)
            {
                showAll.style.display = DisplayStyle.None;
                host.schedule.Execute(finished).StartingIn(startDelay);
                return;
            }

            var lines = scroll.Query<Label>(className: "story-playback-line").ToList()
                .Select(label => (Label: label, FullText: label.text ?? string.Empty,
                    Characters: StringInfo.ParseCombiningCharacters(label.text ?? string.Empty)))
                .ToArray();
            int total = lines.Sum(line => line.Characters.Length);
            int speed = Mathf.Clamp(PlayerPrefs.GetInt(SpeedPreference, DefaultSpeed), 0, MaximumSpeed);
            int shown = -1;
            double started = 0;
            bool complete = false;
            IVisualElementScheduledItem timer = null;

            scroll.contentContainer.RegisterCallback<GeometryChangedEvent>(FollowText);
            Apply(0);
            showAll.clicked += () =>
            {
                if (complete)
                    return;
                audio?.PlaySound(GameSoundCue.ButtonClick);
                Complete();
            };
            host.schedule.Execute(() =>
            {
                if (complete)
                    return;
                if (speed == 0 || total == 0)
                {
                    Complete();
                    return;
                }
                started = Time.realtimeSinceStartupAsDouble;
                timer = host.schedule.Execute(Tick).Every(17);
            }).StartingIn(startDelay);

            void Tick()
            {
                int count = Math.Min(total, 1 + (int)((Time.realtimeSinceStartupAsDouble - started) * speed));
                if (count >= total)
                    Complete();
                else if (count != shown)
                    Apply(count);
            }

            void Apply(int count)
            {
                shown = count;
                int remaining = count;
                foreach (var line in lines)
                {
                    int next = Math.Min(remaining, line.Characters.Length);
                    line.Label.style.display = next > 0 ? DisplayStyle.Flex : DisplayStyle.None;
                    line.Label.text = next == line.Characters.Length ? line.FullText : line.FullText.Substring(0, line.Characters[next]);
                    remaining -= next;
                }
            }

            void FollowText(GeometryChangedEvent change)
            {
                // 文字换行后才知道实际范围。按布局跟随，避免在同一帧读到上一段的滚动高度。
                float bottom = Mathf.Max(0f, change.newRect.height - scroll.contentViewport.layout.height);
                scroll.scrollOffset = new Vector2(0f, bottom);
            }

            void Complete()
            {
                complete = true;
                timer?.Pause();
                Apply(total);
                showAll.style.display = DisplayStyle.None;
                host.schedule.Execute(() =>
                {
                    scroll.contentContainer.UnregisterCallback<GeometryChangedEvent>(FollowText);
                    finished();
                }).StartingIn(Math.Max(33, linger));
            }
        }
    }
}
