using Godot;

namespace Jousting;

public partial class PauseMenu : Control
{
    [Export] private OptionsMenu _optionsMenu = null;

    [ExportGroup("Node Paths")]
    [Export] private NodePath _resumePath = "VBoxContainer/Resume";
    [Export] private NodePath _optionsPath = "VBoxContainer/Options";
    [Export] private NodePath _forfeitPath = "VBoxContainer/Forfeit";

    private Button _resume = null;
    private Button _options = null;
    private Button _forfeit = null;

    public override void _Ready()
    {
        Visible = true;

        _resume = GetNode<Button>(_resumePath);
        _options = GetNode<Button>(_optionsPath);
        _forfeit = GetNode<Button>(_forfeitPath);

        _resume.Pressed += PressedResume;
        _options.Pressed += PressedOptions;
        _forfeit.Pressed += PressedForfeit;
        
        if (_optionsMenu == null)
            _options.Disabled = true;
        else
            _optionsMenu.Closed += Show;
    }

    private void PressedResume()
    {
        Visible = false;

        // TODO: resume the game
    }

    private void PressedOptions()
    {
        Visible = false;
        _optionsMenu.Visible = true;
    }

    private void PressedForfeit()
    {
        GetTree().ChangeSceneToFile("uid://bgbh8yyh3ta1l");
    }
}
