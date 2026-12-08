using Godot;

namespace Jousting;

public partial class Gameplay : Node2D
{
    private static PackedScene _player1Scene = GD.Load<PackedScene>("uid://bl3ckmj8dgxps");
    private static PackedScene _player2Scene = GD.Load<PackedScene>("uid://brpfnwb48gfq1");
    // private static PackedScene _cpu1Scene = GD.Load<PackedScene>("");
    // private static PackedScene _cpu2Scene = GD.Load<PackedScene>("");

    [Export] private GameConfig _config = null;

    private Jouster _player1 = null;
    private Jouster _player2 = null;


    [ExportGroup("Node Paths")]
    [Export] private NodePath _stage0Path = "Stage0";

    private Stage _stage0;

    public override void _EnterTree()
    {
        _config ??= new();
    }

    public override void _Ready()
    {
        _stage0 = GetNode<Stage>(_stage0Path);

        _player1 = _player1Scene.Instantiate<Jouster>();
        _player2 = _player2Scene.Instantiate<Jouster>();

        _player1.Died += () => Event.Trigger(Route.Player1_Died);
        _player2.Died += () => Event.Trigger(Route.Player2_Died);
        
        _player1.GlobalPosition = _stage0.Player1Spawnpoint.GlobalPosition;
        _player2.GlobalPosition = _stage0.Player2Spawnpoint.GlobalPosition;

        _player1.SetDirection(1);
        _player2.SetDirection(-1);

        AddChild(_player1);
        AddChild(_player2);
    }

}
