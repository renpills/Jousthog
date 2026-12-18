using Godot;

namespace Jousthog;

public partial class VictoryText : Control
{
    [Export] private GameConfig _config = null;

    [Export] private int _stagesOnEachSide = 2;
    [Export] private KillCounter _killCounter = null;

    [ExportGroup("Node Paths")]
    [Export] private NodePath _winnerPath = "Container/Winner";
    [Export] private NodePath _p1KillsPath = "Container/Player1/Kills";
    [Export] private NodePath _p2KillsPath = "Container/Player2/Kills";
    [Export] private NodePath _runbackPath = "Label";

    private Label _winner = null;
    private Label _p1Kills = null;
    private Label _p2Kills = null;
    private Label _runback = null;

    public override void _EnterTree()
    {
        _config ??= new();

        EventBus.Connect(EventName.Stage_Enter, Callable.From<int>(On_Stage_Enter));
    }

    public override void _Ready()
    {
        _winner = GetNode<Label>(_winnerPath);
        _p1Kills = GetNode<Label>(_p1KillsPath);
        _p2Kills = GetNode<Label>(_p2KillsPath);
        _runback = GetNode<Label>(_runbackPath);

        Visible = false;
    }

    public override void _ExitTree()
    {
        EventBus.Disconnect(EventName.Stage_Enter, Callable.From<int>(On_Stage_Enter));
    }

    private void On_Stage_Enter(int position)
    {
        if (Mathf.Abs(position) <= _stagesOnEachSide)
        {
            Visible = false;
            return;
        }

        Visible = true;

        // positive = right win (p1) // negative = left win (p2)
        _winner.Text = position > 0 ? "Player 1 wins!" : "Player 2 wins!";
        
        _p1Kills.Text = _killCounter.Player1KillCount.ToString("00");
        _p2Kills.Text = _killCounter.Player2KillCount.ToString("00");
        
        if (_config.HumanPlayer1 || _config.HumanPlayer2)
            _runback.Text = "* press FLAPx4 to runback";
        else // there are no human players in the game
            _runback.Text = "* press the pause button ";
    }
}
