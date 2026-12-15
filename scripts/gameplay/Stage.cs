using Godot;

namespace Jousthog;

public partial class Stage : Node2D
{
    [Export] public Node2D Spawnpoint1 { get; private set; } = null;
    [Export] public Node2D Spawnpoint2 { get; private set; } = null;

}
