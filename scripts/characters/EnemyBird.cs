using Godot;

namespace Jousthog;

public partial class EnemyBird : Area2D, IPooledObject
{
    [Export] private float _speed = 250f;
    [Export(PropertyHint.Range, "suffix:px")] public float _offscreenMargin = 64f;
    [Export(PropertyHint.Range, "0.0,1.0,0.05,suffix:%")] private float _topscreenMargin = 0.2f;

    [ExportGroup("Flap animation")]
    [Export] private int _animFramePerSecond = 6;
    [Export] private int _maxAnimFrameDelay = 4;
    [Export] private int _minAnimFrameDelay = 1;

    [ExportGroup("Node paths")]
    [Export] private NodePath _spritePath = "AnimatedSprite2D";
    private AnimatedSprite2D _sprite = null;

    private double _animationDelay = 0.0;
    private bool _delayedAnimation = false;
    private bool _reversedAnimation = false;

    private bool _isOnScreen = false;
    private bool _wasOnScreen = false;

    private Vector2 _finalPosition = Vector2.Zero;

    private const string _AnimName = "flap";


    public void EnableObject()
    {
        Monitoring = true;
    }

    public void DisableObject()
    {
        Monitoring = false;
    }

    public override void _EnterTree()
    {
        EventBus.Connect(EventName.Stage_Leave, Callable.From<int>(On_Stage_Leave));
    }

    public override void _ExitTree()
    {
        EventBus.Disconnect(EventName.Stage_Leave, Callable.From<int>(On_Stage_Leave));
    }

    public override void _Ready()
    {
        BodyEntered += On_BodyEntered;

        _sprite = GetNode<AnimatedSprite2D>(_spritePath);
        _sprite.AnimationFinished += On_AnimationFinished;
    }

    public override void _PhysicsProcess(double delta)
    {
        _ProcessAnimation(delta);

        Vector2 previousPosition = GlobalPosition;
        GlobalPosition = GlobalPosition.MoveToward(_finalPosition, _speed * (float)delta);
        CheckMovementCollisions(previousPosition, GlobalPosition);

        _isOnScreen = GetVisibleWorldRect().Grow(_offscreenMargin).HasPoint(GlobalPosition);
        _wasOnScreen |= _isOnScreen;

        if (GlobalPosition.IsEqualApprox(_finalPosition) || (_wasOnScreen && !_isOnScreen))
        {
            // QueueFree();
            ObjectPool.Destroy(this);
        }
    }

    private void _ProcessAnimation(double delta)
    {
        if (!_delayedAnimation) return;

        _animationDelay -= delta;
        if (_animationDelay <= 0.0)
        {
            _delayedAnimation = false;
            _sprite.Play(_AnimName);
        }
    }

    private void CheckMovementCollisions(Vector2 from, Vector2 to)
    {
        if (!Monitoring || from.IsEqualApprox(to)) return;
        
        var query = PhysicsRayQueryParameters2D.Create(from, to, CollisionMask);
        query.CollideWithAreas = false;
        query.CollideWithBodies = true;

        var result = GetWorld2D().DirectSpaceState.IntersectRay(query);
        if (result.Count == 0) return;

        if (result["collider"].AsGodotObject() is IKillable killable) killable.Kill();
    }

    public void CalculatePath(Vector2? target = null)
    {
        Rect2 screen = GetVisibleWorldRect();
        bool spawnFromLeft = GD.Randf() < 0.5f;
        _sprite.FlipH = !spawnFromLeft;

        float leftX = screen.Position.X - _offscreenMargin;
        float rightX = screen.End.X + _offscreenMargin;
        
        float startX = spawnFromLeft ? leftX : rightX;
        float startY = screen.Position.Y + (float)GD.RandRange(0.0, screen.Size.Y * _topscreenMargin);
        var start = new Vector2(startX, startY);
        GlobalPosition = start;

        float finalX = spawnFromLeft ? rightX : leftX;
        if (target is Vector2 vector)
        {
            // project the end position from the starting position through the target
            float distance = (finalX - start.X) / (vector.X - start.X);
            _finalPosition = start + (vector - start) * Mathf.Max(distance, 1f);
        }
        else
        {
            float finalY = screen.Position.Y + (float)GD.RandRange(0.0, screen.Size.Y * _topscreenMargin);
            _finalPosition = new Vector2(finalX, finalY);
        }

        _reversedAnimation = false;
        _delayedAnimation = false;

        _sprite.Stop();
        _sprite.Frame = 0;
        _sprite.FrameProgress = 0f;
        _sprite.Play(_AnimName);
    }

    private void On_AnimationFinished()
    {
        if (_sprite.Animation != _AnimName)
            return;
        
        if (!_reversedAnimation)
        {
            _reversedAnimation = true;
            _sprite.PlayBackwards(_AnimName);
        }
        else
        {
            _reversedAnimation = false;
            _delayedAnimation = true;

            int frames = GD.RandRange(_minAnimFrameDelay, _maxAnimFrameDelay);
            _animationDelay = frames / _sprite.SpriteFrames.GetAnimationSpeed("flap");
        }
    }

    private void On_BodyEntered(Node2D body)
    {
        if (body is IKillable killable) killable.Kill();
    }

    private void On_Stage_Leave(int position)
    {
        if (!IsProcessing()) return;

        ObjectPool.Destroy(this);
    }

    private Rect2 GetVisibleWorldRect()
    {
        return GetCanvasTransform().AffineInverse() * GetViewportRect();
    }

}
