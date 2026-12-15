using Godot;

namespace Jousthog;

public partial class KillCounter : Control
{
    [Export] private int _stagesOnEachSide = 2;

    [ExportGroup("Node Paths")]
    [Export] private NodePath _player1LabelPath = "Player1";
    [Export] private NodePath _player2LabelPath = "Player2";
    
    private Label _player1Label = null;
    private Label _player2Label = null;

    public int Player1KillCount { get; private set; } = 0;
    public int Player2KillCount { get; private set; } = 0;

    public override void _EnterTree()
    {
        EventBus.Connect(EventName.Player1_GotKill, Callable.From(On_Player1_GotKill));
        EventBus.Connect(EventName.Player2_GotKill, Callable.From(On_Player2_GotKill));
        EventBus.Connect(EventName.Stage_Enter, Callable.From<int>(On_Stage_Enter));
        EventBus.Connect(EventName.Stage_Leave, Callable.From<int>(On_Stage_Leave));
    }

    public override void _Ready()
    {
        _player1Label = GetNode<Label>(_player1LabelPath);
        _player2Label = GetNode<Label>(_player2LabelPath);

        Player1KillCount = 0;
        Player2KillCount = 0;
    }
    
    public override void _ExitTree()
    {
        EventBus.Disconnect(EventName.Player1_GotKill, Callable.From(On_Player1_GotKill));
        EventBus.Disconnect(EventName.Player2_GotKill, Callable.From(On_Player2_GotKill));
        EventBus.Disconnect(EventName.Stage_Enter, Callable.From<int>(On_Stage_Enter));
        EventBus.Disconnect(EventName.Stage_Leave, Callable.From<int>(On_Stage_Leave));
    }

    private void On_Player1_GotKill()
    {
        Player1KillCount++;
        _player1Label.Text = Player1KillCount.ToString("D2");
    }

    private void On_Player2_GotKill()
    {
        Player2KillCount++;
        _player2Label.Text = Player2KillCount.ToString("D2");
    }

    private void On_Stage_Leave(int position)
    {
        Visible = false;
    }

    private void On_Stage_Enter(int position)
    {
        if (Mathf.Abs(position) > _stagesOnEachSide)
            return;

        Visible = true;
    }

}
