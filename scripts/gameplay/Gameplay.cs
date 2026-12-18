using Godot;
using Godot.Collections;

namespace Jousthog;

public partial class Gameplay : Node2D
{
    private static PackedScene _player1Scene = GD.Load<PackedScene>("uid://bl3ckmj8dgxps");
    private static PackedScene _player2Scene = GD.Load<PackedScene>("uid://brpfnwb48gfq1");
    private static PackedScene _cpu1Scene = GD.Load<PackedScene>("uid://csqd2fi0buhws");
    private static PackedScene _cpu2Scene = GD.Load<PackedScene>("uid://bix61vd44xbyq");

    [Export] private AudioStream _musicTrack = null;
    [Export] private AudioStream _victoryTrack = null;

    [Export] private GameConfig _config = null;

    [Export] private Array<Stage> _stages = [];

    [Export] private Stage _podiumLeft = null;
    [Export] private Stage _podiumRight = null;

    private int _centerStage = 0;
    private int _stagePosition = 0;

    private Jouster _player1 = null;
    private Jouster _player2 = null;

    public override void _EnterTree()
    {
        _config ??= new();

        EventBus.Connect(EventName.Stage_Enter, Callable.From<int>(On_Stage_Enter));
        EventBus.Connect(EventName.Stage_Leave, Callable.From<int>(On_Stage_Leave));
    }

    public override async void _Ready()
    {
        if (_stages.Count % 2 == 0 || _stages.Count <= 2)
        {
            GD.PushError("Invalid array of stages. The number of stages must be greater than 2 and equal to an odd number.");
            return;
        }

        _centerStage = ((_stages.Count + 1) / 2) - 1;


        if (_config.HumanPlayer1)
            _player1 = _player1Scene.Instantiate<Jouster>();
        else
            _player1 = _cpu1Scene.Instantiate<Jouster>();
        
        if (_config.HumanPlayer2)
            _player2 = _player2Scene.Instantiate<Jouster>();
        else
            _player2 = _cpu2Scene.Instantiate<Jouster>();

        _player1.Died += On_Player1_Died;
        _player2.Died += On_Player2_Died;

        AddChild(_player1);
        AddChild(_player2);

        SpawnPlayer(_player1, _stages[_centerStage].Spawnpoint1.GlobalPosition, 1);
        SpawnPlayer(_player2, _stages[_centerStage].Spawnpoint2.GlobalPosition, -1);

        MusicPlayer.Play(_musicTrack);
    }

    public override void _ExitTree()
    {
        EventBus.Disconnect(EventName.Stage_Enter, Callable.From<int>(On_Stage_Enter));
        EventBus.Disconnect(EventName.Stage_Leave, Callable.From<int>(On_Stage_Leave));
    }

    private void On_Player1_Died()
    {
        if (_player2.IsEnabled)
        {
            EventBus.Trigger(EventName.Player1_Died);
        }
        else
        {
            SpawnBothPlayers(_centerStage + _stagePosition);
            EventBus.Trigger(EventName.Players_Died);
        }
    }

    private void On_Player2_Died()
    {
        if (_player1.IsEnabled)
        {
            EventBus.Trigger(EventName.Player2_Died);
        }
        else
        {
            SpawnBothPlayers(_centerStage + _stagePosition);
            EventBus.Trigger(EventName.Players_Died);
        }
    }

    private void On_Stage_Leave(int position)
    {
        int stage = _centerStage + position;
        GD.Print($"currentStage={stage} right=0 left={_stages.Count-1}");
        if (stage == _stages.Count - 1)
        {
            if (!_player1.IsEnabled) return;

            // Player 1 wins
            SetPlayerPodium(_player1, _podiumRight.Spawnpoint1.GlobalPosition);
            SetPlayerPodium(_player2, _podiumRight.Spawnpoint2.GlobalPosition);

            MusicPlayer.Play(_victoryTrack, looping: false);
        }
        else if (stage == 0)
        {
            if (!_player2.IsEnabled) return;

            // Player 2 wins
            SetPlayerPodium(_player2, _podiumLeft.Spawnpoint1.GlobalPosition);
            SetPlayerPodium(_player1, _podiumLeft.Spawnpoint2.GlobalPosition);

            MusicPlayer.Play(_victoryTrack, looping: false);
        }
    }

    private void On_Stage_Enter(int position)
    {
        int stage = _centerStage + position;
        if (stage < 0 || stage >= _stages.Count)
        {
            _player1.Enable();
            _player2.Enable();
            return;
        }

        if (_stagePosition == position)
        {
            GD.PushError("Tried entering the stage we are already in.");
            return;
        }
        else if (_stagePosition > position)
        {
            // Going to the left
            // Player 1 died
            SpawnPlayer(_player1, _stages[stage].Spawnpoint1.GlobalPosition, 1);
        }
        else if (_stagePosition < position)
        {
            // Going to the right
            // Player 2 died
            SpawnPlayer(_player2, _stages[stage].Spawnpoint2.GlobalPosition, -1);
        }

        _stagePosition = position;
    }

    private async void SpawnBothPlayers(int stageIndex)
    {
        await ToSignal(GetTree().CreateTimer(1f), SceneTreeTimer.SignalName.Timeout);
        SpawnPlayer(_player1, _stages[stageIndex].Spawnpoint1.GlobalPosition, 1);
        SpawnPlayer(_player2, _stages[stageIndex].Spawnpoint2.GlobalPosition, -1);
    }

    private static void SpawnPlayer(Jouster player, Vector2 spawnpoint, int direction, float invulnerable = 2f)
    {
        player.Visible = true;
        player.GlobalPosition = spawnpoint;
        player.Velocity = Vector2.Zero;
        player.SetDirection(direction);
        player.SetInvulnerable(invulnerable);
        player.Enable();
    }

    private static void SetPlayerPodium(Jouster player, Vector2 podium)
    {
        player.Visible = true;
        player.GlobalPosition = podium;
        player.Velocity = Vector2.Zero;
        player.AtPodium = true;
        player.SetAnimation("grounded");
    }

}
