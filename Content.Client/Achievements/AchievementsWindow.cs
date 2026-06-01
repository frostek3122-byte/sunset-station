using System.Linq;
using System.Numerics;
using Content.Shared.Achievements;
using Robust.Client.UserInterface.Controls;
using Robust.Client.UserInterface.CustomControls;
using static Robust.Client.UserInterface.Controls.BoxContainer;

namespace Content.Client.Achievements;

public sealed class AchievementsWindow : DefaultWindow
{
    private readonly BoxContainer _list;
    private readonly Label _summary;

    public AchievementsWindow()
    {
        Title = Loc.GetString("achievements-window-title");
        MinSize = new Vector2(560, 640);

        var root = new BoxContainer
        {
            Orientation = LayoutOrientation.Vertical,
            Margin = new Thickness(10),
            SeparationOverride = 8,
        };

        _summary = new Label();
        root.AddChild(_summary);

        var scroll = new ScrollContainer
        {
            VerticalExpand = true,
            HScrollEnabled = false,
        };

        _list = new BoxContainer
        {
            Orientation = LayoutOrientation.Vertical,
            SeparationOverride = 8,
        };

        scroll.AddChild(_list);
        root.AddChild(scroll);
        Contents.AddChild(root);
    }

    public void Populate(AchievementSnapshot snapshot)
    {
        _list.DisposeAllChildren();

        var unlocked = snapshot.Entries.Count(entry => entry.Unlocked);
        _summary.Text = Loc.GetString("achievements-window-summary",
            ("unlocked", unlocked),
            ("total", snapshot.Entries.Length));

        foreach (var entry in snapshot.Entries.OrderByDescending(entry => entry.Unlocked).ThenBy(entry => entry.Name))
        {
            var container = new BoxContainer
            {
                Orientation = LayoutOrientation.Vertical,
                SeparationOverride = 3,
                Margin = new Thickness(0, 0, 0, 4),
            };

            var title = new Label
            {
                Text = Loc.GetString(entry.Unlocked
                    ? "achievements-window-entry-unlocked"
                    : "achievements-window-entry-locked", ("name", entry.Name)),
            };
            title.FontColorOverride = entry.Unlocked ? Color.LimeGreen : Color.LightGray;
            container.AddChild(title);

            var description = new RichTextLabel();
            description.SetMessage(entry.Description);
            container.AddChild(description);

            var progress = new Label
            {
                Text = Loc.GetString("achievements-window-entry-progress",
                    ("progress", Math.Min(entry.Progress, entry.Target)),
                    ("target", entry.Target)),
            };
            container.AddChild(progress);

            if (!string.IsNullOrWhiteSpace(entry.Reward))
            {
                container.AddChild(new Label
                {
                    Text = Loc.GetString("achievements-window-entry-reward", ("reward", entry.Reward)),
                    FontColorOverride = Color.Gold,
                });
            }

            _list.AddChild(container);
        }
    }
}
