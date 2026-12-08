using Godot;

namespace Jousting;

public partial class MainMenu : Control
{
    [Export] private StartMenu _startMenu = null;
    [Export] private OptionsMenu _optionsMenu = null;
    [Export] private HowToScreen _howToScreen = null;

    [ExportGroup("Node Paths")]
    [Export] private NodePath _startPath = "VBoxContainer/StartGame";
    [Export] private NodePath _optionsPath = "VBoxContainer/Options";
    [Export] private NodePath _howToPlayPath = "VBoxContainer/HowToPlay";
    [Export] private NodePath _quitPath = "VBoxContainer/QuitGame";

    private Button _start = null;
    private Button _options = null;
    private Button _howToPlay = null;
    private Button _quit = null;

    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;
        Visible = true;

        _start = GetNode<Button>(_startPath);
        _options = GetNode<Button>(_optionsPath);
        _howToPlay = GetNode<Button>(_howToPlayPath);
        _quit = GetNode<Button>(_quitPath);

        _start.Pressed += PressedStart;
        _options.Pressed += PressedOptions;
        _howToPlay.Pressed += PressedHowToPlay;
        _quit.Pressed += PressedQuitGame;

        if (_startMenu == null)
            _start.Disabled = true;
        else
            _startMenu.Closed += Show;
        
        if (_optionsMenu == null)
            _options.Disabled = true;
        else
            _optionsMenu.Closed += Show;

        if (_howToScreen == null)
            _howToPlay.Disabled = true;
        else
            _howToScreen.Closed += Show;
    }

    private void PressedStart()
    {
        Visible = false;
        _startMenu.Visible = true;
    }

    private void PressedOptions()
    {
        Visible = false;
        _optionsMenu.Visible = true;
    }

    private void PressedHowToPlay()
    {
        Visible = false;
        _howToScreen.Visible = true;
    }

    private void PressedQuitGame()
    {
        GetTree().Quit(0);
    }

}
