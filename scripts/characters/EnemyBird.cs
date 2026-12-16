using Godot;

namespace Jousthog;

public partial class EnemyBird : Area2D
{
    
    [ExportGroup("Node Paths")]
    [Export] private NodePath _spritePath = "AnimatedSprite2D";

    private AnimatedSprite2D _sprite = null;

    public Vector2 TargetPosition = Vector2.Zero;

    public override void _Ready()
    {
        _sprite = GetNode<AnimatedSprite2D>(_spritePath);

        BodyEntered += On_BodyEntered;
    }

    private void On_BodyEntered(Node2D body)
    {
        if (body is IKillable killable)
            killable.Kill();
    }

    public void Setup(Vector2 startPosition, Vector2 finalPosition)
    {
        GlobalPosition = startPosition;
        TargetPosition = finalPosition;

        
    }

    public override void _PhysicsProcess(double delta)
    {
        
    }

}
