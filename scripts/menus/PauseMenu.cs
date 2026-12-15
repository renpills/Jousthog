using Godot;

namespace Jousthog;

public partial class PauseMenu : Control
{
    [Export] private OptionsMenu _optionsMenu = null;

    [ExportGroup("Node Paths")]
    [Export] private NodePath _resumePath = "VBoxContainer/Resume";
    [Export] private NodePath _optionsPath = "VBoxContainer/Options";
    [Export] private NodePath _restartPath = "VBoxContainer/Restart";
    [Export] private NodePath _forfeitPath = "VBoxContainer/Forfeit";

    private Button _resume = null;
    private Button _options = null;
    private Button _restart = null;
    private Button _forfeit = null;

    public override void _EnterTree()
    {
        EventBus.Connect(EventName.Game_Paused, Callable.From(GamePaused));
    }

    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;
        Visible = false;

        _resume = GetNode<Button>(_resumePath);
        _options = GetNode<Button>(_optionsPath);
        _restart = GetNode<Button>(_restartPath);
        _forfeit = GetNode<Button>(_forfeitPath);

        _resume.Pressed += PressedResume;
        _options.Pressed += PressedOptions;
        _restart.Pressed += PressedRestart;
        _forfeit.Pressed += PressedForfeit;
        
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
    }

    public override void _ExitTree()
    {
        EventBus.Disconnect(EventName.Game_Paused, Callable.From(GamePaused));
    }

    private void GamePaused()
    {
        GD.Print("Called paused from event bus");
        Visible = true;
        GetTree().Paused = true;
        _resume.GrabFocus();
    }

    private void PressedResume()
    {
        Visible = false;
        GetTree().Paused = false;
        EventBus.Trigger(EventName.Game_Resumed);
    }

    private void PressedOptions()
    {
        Visible = false;
        _optionsMenu.Open();
    }

    private void PressedRestart()
    {
        GetTree().Paused = false;
        GetTree().ChangeSceneToFile("uid://bev31b44jfrni");
    }

    private void PressedForfeit()
    {
        GetTree().Paused = false;
        GetTree().ChangeSceneToFile("uid://bgbh8yyh3ta1l");
    }
}
