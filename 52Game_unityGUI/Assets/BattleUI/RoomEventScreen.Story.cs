using UnityEngine;
using UnityEngine.UIElements;

namespace Game.UnityUI
{
    public sealed partial class RoomEventScreen
    {
        private StoryChapter _chapter;

        private void ShowStoryPlayback()
        {
            _root.Clear();
            _root.style.display = DisplayStyle.Flex;
            var intro = Element("story-playback", "room-story-playback");
            intro.styleSheets.Add(Resources.Load<StyleSheet>("StoryPlayback"));
            _root.Add(intro);
            var page = Element("story-playback-page");
            intro.Add(page);
            page.Add(Label(_chapter.Subtitle, "story-playback-kicker"));
            page.Add(Label(_chapter.Title, "story-playback-title"));
            var scroll = new ScrollView(ScrollViewMode.Vertical)
            {
                name = "story-playback-scroll",
                horizontalScrollerVisibility = ScrollerVisibility.Hidden,
                verticalScrollerVisibility = ScrollerVisibility.Auto
            };
            scroll.AddToClassList("story-playback-prose");
            page.Add(scroll);
            StoryPlayback.AddText(scroll, _chapter, "story-playback-copy");

            var actions = Element("story-playback-actions");
            var showAll = StoryPlayback.ShowAllButton();
            var continueButton = Button("继续", "room-event-primary story-playback-continue", "room-story-continue",
                () => OpenChoices(intro));
            continueButton.style.display = DisplayStyle.None;
            continueButton.SetEnabled(false);
            actions.Add(showAll);
            actions.Add(continueButton);
            page.Add(actions);
            UiArt.AddFrame(page, 7f, bright: true);
            intro.schedule.Execute(() =>
            {
                if (showAll.resolvedStyle.display != DisplayStyle.None)
                    showAll.Focus();
            }).StartingIn(270);
            StoryPlayback.Play(intro, scroll, showAll, _audio, () =>
            {
                continueButton.style.display = DisplayStyle.Flex;
                continueButton.SetEnabled(true);
                continueButton.Focus();
            }, startDelay: 265, linger: 0);
        }

        private void OpenChoices(VisualElement intro)
        {
            if (_root == null || intro.parent != _root || intro.ClassListContains("is-leaving"))
                return;

            _run.MarkCurrentBriefingSeen();
            Render(animate: true);
            var choices = _root.Q("room-event-shell");
            choices.SetEnabled(false);
            // 选项铺在完整剧情下方，淡出时左侧原文已经就位。
            _root.Add(intro);
            intro.AddToClassList("is-leaving");
            intro.schedule.Execute(() =>
            {
                intro.RemoveFromHierarchy();
                choices.SetEnabled(true);
                choices.Query<Button>().First()?.Focus();
            }).StartingIn(275);
        }

        private void AddStoryHints(VisualElement context)
        {
            foreach (string hint in _chapter.Hints)
            {
                var label = Label(hint, "room-event-narrative");
                label.AddToClassList("room-event-commitment");
                label.AddToClassList("room-context-hint");
                context.Add(label);
            }
        }

        private void AddStoryRecall(VisualElement context, string shownNarrative)
        {
            if (!string.IsNullOrWhiteSpace(_chapter.Text) && _chapter.Text != shownNarrative)
            {
                context.Add(Label("剧情回顾", "room-story-recall-title"));
                context.Add(Label(_chapter.Text, "room-event-narrative"));
            }
            AddStoryHints(context);
        }
    }
}
