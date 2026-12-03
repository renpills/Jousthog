using Godot;

public partial class Stage : Node2D
{
    [Export] public Node2D Player1Spawnpoint { get; private set; } = null;
    [Export] public Node2D Player2Spawnpoint = null;


}
