using Content.Client.Achievements;
using Content.Client.Gameplay;
using Content.Client.Lobby;
using Content.Client.Lobby.UI;
using Content.Client.UserInterface.Controls;
using Content.Shared.Achievements;
using JetBrains.Annotations;
using Robust.Client.Console;
using Robust.Client.UserInterface.Controls;
using Robust.Client.UserInterface.Controllers;
using Robust.Shared.Console;
using static Robust.Client.UserInterface.Controls.BaseButton;

namespace Content.Client.UserInterface.Systems.Achievements;

[UsedImplicitly]
public sealed class AchievementsUIController : UIController, IOnStateEntered<GameplayState>, IOnStateExited<GameplayState>, IOnStateEntered<LobbyState>, IOnStateExited<LobbyState>
{
    [Dependency] private readonly IClientConsoleHost _console = default!;
    [Dependency] private readonly ISharedAchievementsManager _achievements = default!;

    private AchievementsWindow? _window;
    private ClientAchievementsManager? _clientAchievements;
    private MenuButton? AchievementsButton => UIManager.GetActiveUIWidgetOrNull<MenuBar.Widgets.GameTopMenuBar>()?.AchievementsButton;
    private Button? LobbyAchievementsButton => (UIManager.ActiveScreen as LobbyGui)?.CharacterPreview.AchievementsButton;

    public override void Initialize()
    {
        base.Initialize();
        _console.RegisterCommand("achievements", Loc.GetString("cmd-achievements-desc"), Loc.GetString("cmd-achievements-help"), AchievementsCommand);

        if (_achievements is ClientAchievementsManager clientAchievements)
        {
            _clientAchievements = clientAchievements;
            _clientAchievements.AchievementStateChanged += OnStateChanged;
        }
    }

    public void OnStateEntered(GameplayState state)
    {
        EnsureWindow();
        Populate();
    }

    public void OnStateExited(GameplayState state)
    {
        CloseWindow();
    }

    public void OnStateEntered(LobbyState state)
    {
        if (LobbyAchievementsButton != null)
            LobbyAchievementsButton.OnPressed += AchievementsButtonPressed;

        Populate();
    }

    public void OnStateExited(LobbyState state)
    {
        if (LobbyAchievementsButton != null)
            LobbyAchievementsButton.OnPressed -= AchievementsButtonPressed;

        CloseWindow();
    }

    public void UnloadButton()
    {
        if (AchievementsButton == null)
            return;

        AchievementsButton.OnPressed -= AchievementsButtonPressed;
    }

    public void LoadButton()
    {
        if (AchievementsButton == null)
            return;

        AchievementsButton.OnPressed += AchievementsButtonPressed;
    }

    public void ToggleWindow()
    {
        EnsureWindow();
        var window = _window!;

        AchievementsButton?.SetClickPressed(!window.IsOpen);

        if (window.IsOpen)
            window.Close();
        else
        {
            Populate();
            window.Open();
        }
    }

    private void AchievementsCommand(IConsoleShell shell, string argStr, string[] args)
    {
        ToggleWindow();
    }

    private void AchievementsButtonPressed(ButtonEventArgs args)
    {
        ToggleWindow();
    }

    private void ActivateButton()
    {
        if (AchievementsButton != null)
            AchievementsButton.Pressed = true;
    }

    private void DeactivateButton()
    {
        if (AchievementsButton != null)
            AchievementsButton.Pressed = false;
    }

    private void OnStateChanged()
    {
        Populate();
    }

    private void Populate()
    {
        _window?.Populate(_achievements.GetSnapshot(default));
    }

    private void EnsureWindow()
    {
        if (_window != null)
            return;

        _window = UIManager.CreateWindow<AchievementsWindow>();
        LayoutContainer.SetAnchorPreset(_window, LayoutContainer.LayoutPreset.CenterTop);

        _window.OnClose += DeactivateButton;
        _window.OnOpen += ActivateButton;
    }

    private void CloseWindow()
    {
        if (_window == null)
            return;

        _window.Close();
        _window = null;
    }
}
