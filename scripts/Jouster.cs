using Godot;

namespace Jousting;

[GlobalClass]
public partial class Jouster : CharacterBody2D, IKillable
{
    [Export] private int _acceleration = 10;
    [Export] private int _airAcceleration = 6;
    [Export] private int _maximumSpeed = 192;
    [Export] private int _friction = 8;
    [Export] private int _gravity = 10;
    [Export] private int _gravityWhileJumping = 4;
    [Export] private int _maximumFallSpeed = 192;
    [Export] private int _jumpSpeed = 80;

    [ExportGroup("Collision Shapes")]

    [ExportSubgroup("Grounded Collision Shape")]
    [Export] private Vector2 _colliderBoundsGrounded = new(8f, 24f);
    [Export] private Vector2 _colliderOffsetGrounded = new(0f, 0f);
    
    [ExportSubgroup("Airborne Collision Shape")]
    [Export] private Vector2 _colliderBoundsAirborne = new(8f, 12f);
    [Export] private Vector2 _colliderOffsetAirborne = new(0f, -6f);

    [ExportGroup("Node Paths")]
    [Export] private NodePath _colliderPath = "CollisionShape2D";
    [Export] private NodePath _spritePath = "AnimatedSprite2D";
    [Export] private NodePath _raycastPath = "RayCast2D";

    // Node references
    private CollisionShape2D _collider = null;
    private RectangleShape2D _shape = null;
    private AnimatedSprite2D _sprite = null;
    private RayCast2D _raycast = null;

    // Input variables
    public int WishDirection = 0;
    public bool WishFlapping = false;

    // State variables
    private int _direction = 1;
    private bool _canJump = false;
    private bool _grounded = true;
    private Vector2 _velocity = Vector2.Zero;

    #region Lifecycle
    public override void _Ready()
    {
        _collider = GetNode<CollisionShape2D>(_colliderPath);
        _sprite = GetNode<AnimatedSprite2D>(_spritePath);
        _raycast = GetNode<RayCast2D>(_raycastPath);

        // Make rectangle shape unique to self
        _shape = new RectangleShape2D();
        _collider.Shape = _shape;

        // Exclude self from the attack raycast
        _raycast.AddException(this);
        
        UpdateSprite();
        UpdateShapes();
    }

    public override void _PhysicsProcess(double delta)
    {
        _velocity = Velocity;
        _grounded = IsOnFloor();
        SetDirection(WishDirection);

        Accelerate();
        ClampSpeed();

        ApplyFriction();
        ApplyGravity();

        Jump();

        Velocity = _velocity;
        MoveAndSlide();

        Attack();

        UpdateSprite();
        UpdateShapes();
    }
    #endregion

    #region Movement
    public void SetDirection(int direction)
    {
        if (WishDirection == 0)
            return;

        _direction = direction;
        _sprite.FlipH = direction < 0;
    }

    private void Accelerate()
    {
        if (WishDirection == 0)
            return;

        _velocity.X += (_grounded ? _acceleration : _airAcceleration) * WishDirection;
    }

    private void ClampSpeed()
    {
        _velocity.X = Mathf.Clamp(_velocity.X, -_maximumSpeed, _maximumSpeed);
    }

    private void ApplyFriction()
    {
        if (!_grounded)
            return;

        _velocity.X = Mathf.MoveToward(_velocity.X, 0, _friction);
    }

    private void ApplyGravity()
    {
        if (_grounded)
            return;

        _velocity.Y += _velocity.Y < 0 && WishFlapping ? _gravityWhileJumping : _gravity;
        _velocity.Y = Mathf.Min(_velocity.Y, _maximumFallSpeed);
    }

    private void Jump()
    {
        if (!WishFlapping)
        {
            _canJump = true;
            return;
        }

        if (!_canJump)
            return;

        _velocity.Y = -_jumpSpeed;
        _canJump = false;
    }
    #endregion

    #region Attacking
    private void Attack()
    {
        if (!_raycast.IsColliding())
            return;

        if (_raycast.GetCollider() is Jouster jouster && GlobalPosition.Y > jouster.GlobalPosition.Y)
            jouster.Kill();
    }

    public void Kill()
    {
        // TODO: Replace kill with object pooling
        QueueFree();
    }

    #endregion

    #region Sprite/Shape
    private void UpdateSprite()
    {
        string newAnimation;

        if (_grounded)
        {
            newAnimation = WishDirection != 0
                ? "walking" : Mathf.Abs(_velocity.X) > _maximumSpeed * 0.9f
                ? "skidding" : "grounded";
        }
        else
        {
            newAnimation = WishFlapping
                ? "flapping" : "airborne";
        }

        if (_sprite.Animation != newAnimation)
            _sprite.Play(newAnimation);
    }

    private void UpdateShapes()
    {
        if (_grounded)
        {
            if (_shape.Size != _colliderBoundsGrounded)
                _shape.Size = _colliderBoundsGrounded;
            if (_collider.Position != _colliderOffsetGrounded)
                _collider.Position = _colliderOffsetGrounded;
        }
        else
        {
            if (_shape.Size != _colliderBoundsAirborne)
                _shape.Size = _colliderBoundsAirborne;
            if (_collider.Position != _colliderOffsetAirborne)
                _collider.Position = _colliderOffsetAirborne;
        }
    }
    #endregion

}
