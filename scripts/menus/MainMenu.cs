using Godot;

namespace Jousthog;

public partial class MainMenu : Control
{
    [Export] private AudioStream _musicTrack = null;
    [Export] private GameConfig _gameConfig = null;
    [Export] private OptionsMenu _optionsMenu = null;

    [ExportGroup("Node Paths")]
    [Export] private NodePath _menuButtonsPath = "Container/MenuButtons";
    [Export] private NodePath _playerSetupPath = "Container/PlayerSetup";

    [ExportSubgroup("Main Menu")]
    [Export] private NodePath _multiplayerPath = "Container/MenuButtons/Multiplayer";
    [Export] private NodePath _singleplayerPath = "Container/MenuButtons/SinglePlayer";
    [Export] private NodePath _optionsPath = "Container/MenuButtons/Options";
    [Export] private NodePath _quitPath = "Container/MenuButtons/QuitGame";

    [ExportSubgroup("Computer Setup")]
    [Export] private NodePath _playerVsCpuPath = "Container/PlayerSetup/PlayerVsCpu";
    [Export] private NodePath _cpuVsPlayerPath = "Container/PlayerSetup/CpuVsPlayer";
    [Export] private NodePath _cpuVsCpuPath = "Container/PlayerSetup/CpuVsCpu";
    [Export] private NodePath _goBackPath = "Container/PlayerSetup/GoBack";

    private Control _menuButtons = null;
    private Control _playerSetup = null;

    private Button _multiplayer = null;
    private Button _singleplayer = null;
    private Button _options = null;
    private Button _quit = null;

    private Button _playerVsCpu = null;
    private Button _cpuVsPlayer = null;
    private Button _cpuVsCpu = null;
    private Button _goBack = null;

    #region Godot lifecycle
    public override void _Ready()
    {
        if (_gameConfig == null)
        {
            GD.PushError("The main menu requires a reference to game config.");
            return;
        }

        ProcessMode = ProcessModeEnum.Always;
        Visible = true;

        _menuButtons = GetNode<Control>(_menuButtonsPath);
        _playerSetup = GetNode<Control>(_playerSetupPath);

        _menuButtons.Visible = true;
        _playerSetup.Visible = false;

        _multiplayer = GetNode<Button>(_multiplayerPath);
        _singleplayer = GetNode<Button>(_singleplayerPath);
        _options = GetNode<Button>(_optionsPath);
        _quit = GetNode<Button>(_quitPath);

        _multiplayer.Pressed += PressedMultiplayer;
        _singleplayer.Pressed += PressedSingleplayer;
        _options.Pressed += PressedOptions;
        _quit.Pressed += PressedQuitGame;
        
        _singleplayer.Disabled = true;

        if (_optionsMenu == null)
        {
            _options.Disabled = true;
        }
        else
        {
            _optionsMenu.Closed += () => {
                Visible = true;
                _options.GrabFocus();
            };
        }
        
        _playerVsCpu = GetNode<Button>(_playerVsCpuPath);
        _cpuVsPlayer = GetNode<Button>(_cpuVsPlayerPath);
        _cpuVsCpu = GetNode<Button>(_cpuVsCpuPath);
        _goBack = GetNode<Button>(_goBackPath);

        _playerVsCpu.Pressed += PressedPlayerVsCpu;
        _cpuVsPlayer.Pressed += PressedCpuVsPlayer;
        _cpuVsCpu.Pressed += PressedCpuVsCpu;
        _goBack.Pressed += PressedGoBack;

        _multiplayer.GrabFocus();

        MusicPlayer.Play(_musicTrack);
    }
    #endregion

    #region Menu buttons
    private void PressedSingleplayer()
    {
        _menuButtons.Visible = false;
        _playerSetup.Visible = true;
        _playerVsCpu.GrabFocus();
    }

    private void PressedMultiplayer()
    {
        SetHumanPlayers(true, true);
        ChangeToGameplayScene();
    }
    
    private void PressedOptions()
    {
        Visible = false;
        _optionsMenu.Open();
    }

    private void PressedQuitGame()
    {
        GetTree().Quit(0);
    }
    #endregion

    #region Player setup
    
    private void PressedPlayerVsCpu()
    {
        SetHumanPlayers(true, false);
        ChangeToGameplayScene();
    }

    private void PressedCpuVsPlayer()
    {
        SetHumanPlayers(false, true);
        ChangeToGameplayScene();
    }

    private void PressedCpuVsCpu()
    {
        SetHumanPlayers(false, false);
        ChangeToGameplayScene();
    }

    private void PressedGoBack()
    {
        _playerSetup.Visible = false;
        _menuButtons.Visible = true;
        _singleplayer.GrabFocus();
    }
    #endregion

    #region Gameplay helpers
    private void SetHumanPlayers(bool humanPlayer1, bool humanPlayer2)
    {
        _gameConfig.HumanPlayer1 = humanPlayer1;
        _gameConfig.HumanPlayer2 = humanPlayer2;
    }

    private void ChangeToGameplayScene()
    {
        GetTree().ChangeSceneToFile("uid://bev31b44jfrni");
    }
    #endregion

}
