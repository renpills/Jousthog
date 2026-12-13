using Godot;

namespace Jousting;

public partial class KillCounter : Control
{
    [ExportGroup("Node Paths")]
    [Export] private NodePath _player1LabelPath = "Player1";
    [Export] private NodePath _player2LabelPath = "Player2";
    
    private Label _player1Label = null;
    private Label _player2Label = null;

    private int _player1KillCount = 0;
    private int _player2KillCount = 0;

    public override void _EnterTree()
    {
        Event.Listen(Route.Player1_GotKill, Callable.From(On_Player1_GotKill));
        Event.Listen(Route.Player2_GotKill, Callable.From(On_Player2_GotKill));
    }

    public override void _Ready()
    {
        _player1Label = GetNode<Label>(_player1LabelPath);
        _player2Label = GetNode<Label>(_player2LabelPath);

        _player1KillCount = 0;
        _player2KillCount = 0;
    }
    
    public override void _ExitTree()
    {
        Event.Forget(Route.Player1_GotKill, Callable.From(On_Player1_GotKill));
        Event.Forget(Route.Player2_GotKill, Callable.From(On_Player2_GotKill));
    }

    private void On_Player1_GotKill()
    {
        _player1KillCount++;
        _player1Label.Text = _player1KillCount.ToString("D2");
    }

    private void On_Player2_GotKill()
    {
        _player2KillCount++;
        _player2Label.Text = _player2KillCount.ToString("D2");
    }

}
