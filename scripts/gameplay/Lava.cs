using Godot;

namespace Jousthog;

public partial class Lava : Area2D
{
    public override void _Ready()
    {
        BodyEntered += OnBodyEntered;
    }

    private void OnBodyEntered(Node2D body)
    {
        if (body is IKillable killable)
            killable.Kill();
    }
}
