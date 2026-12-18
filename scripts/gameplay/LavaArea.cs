using Godot;

namespace Jousthog;

public partial class LavaArea : Area2D
{
    public override void _Ready()
    {
        BodyEntered += On_BodyEntered;
    }

    private void On_BodyEntered(Node2D body)
    {
        if (body is IKillable killable)
            killable.Kill();
    }
}
