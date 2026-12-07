using Godot;

namespace Jousting;

[GlobalClass]
public partial class Jouster : CharacterBody2D, IKillable
{
    [Signal] public delegate void DiedEventHandler();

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
    [Export] private NodePath _raycastDownPath = "RayCast2D_1";
    [Export] private NodePath _raycastForwardPath = "RayCast2D_2";

    // Node references
    private CollisionShape2D _collider = null;
    private RectangleShape2D _shape = null;
    private AnimatedSprite2D _sprite = null;
    private RayCast2D _raycastDown = null;
    private RayCast2D _raycastForward = null;

    // Input variables
    public int WishDirection = 0;
    public bool WishFlapping = false;

    // State variables
    private int _direction = 1;
    private bool _canJump = false;
    private bool _grounded = true;
    private Vector2 _velocity = Vector2.Zero;

    // Out of bounds
    private bool _outOfBounds = false;
    public const int LoopingMargin = 8;

    #region Lifecycle
    public override void _Ready()
    {
        _collider = GetNode<CollisionShape2D>(_colliderPath);
        _sprite = GetNode<AnimatedSprite2D>(_spritePath);
        _raycastDown = GetNode<RayCast2D>(_raycastDownPath);
        _raycastForward = GetNode<RayCast2D>(_raycastForwardPath);

        // Make rectangle shape unique to self
        _shape = new RectangleShape2D();
        _collider.Shape = _shape;

        // Exclude self from the raycasts
        _raycastDown.AddException(this);
        _raycastForward.AddException(this);

        InitializeSpriteAnimation();
        InitializeCollisionShape();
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
        ProcessOutOfBounds();

        Attack();

        ProcessSpriteAnimation();
        ProcessCollisionShape();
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

    #region Off screen
    private void ProcessOutOfBounds()
    {
        // FIXME: this is broken. it does not trigger the event properly.

        Vector2 position = GetViewport().CanvasTransform.AffineInverse() * GlobalPosition;
        Rect2 screenRect = GetViewport().GetVisibleRect().Grow(LoopingMargin * 2f);

        bool isOnScreen = screenRect.HasPoint(position);
        if (!_outOfBounds && !isOnScreen)
            Event.Trigger(Route.OutOfBounds, this);

        _outOfBounds = !isOnScreen;
    }

    #endregion

    #region Attacking
    private void Attack()
    {
        if (!_raycastForward.IsColliding())
            return;

        if (_raycastForward.GetCollider() is Jouster jouster && GlobalPosition.Y > jouster.GlobalPosition.Y)
            jouster.Kill();
    }

    public void Kill()
    {
        DisableProcess();

        EmitSignal(SignalName.Died);
    }

    public bool IsNodeEnabled { get; private set; } = true;
    public void EnableProcess(bool affectVisibility = true) => ToggleProcess(true, affectVisibility);
    public void DisableProcess(bool affectVisibility = true) => ToggleProcess(true, affectVisibility);
    private void ToggleProcess(bool? enabled = null, bool affectVisibility = true)
    {
        bool isNodeEnabled = enabled ?? !IsNodeEnabled;

        SetProcess(isNodeEnabled);
        SetPhysicsProcess(isNodeEnabled);
        SetProcessInput(isNodeEnabled);
        SetProcessShortcutInput(isNodeEnabled);
        SetProcessUnhandledInput(isNodeEnabled);
        SetProcessUnhandledKeyInput(isNodeEnabled);

        Visible = affectVisibility ? isNodeEnabled : Visible;
    }
    #endregion

    #region Sprite/Shape
    private void InitializeSpriteAnimation()
    {
        _sprite.Play("grounded");
    }

    private void ProcessSpriteAnimation()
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

    private void InitializeCollisionShape()
    {
        _shape.Size = _colliderBoundsGrounded;
        _collider.Position = _colliderOffsetGrounded;
    }

    private void ProcessCollisionShape()
    {
        if (_grounded || _raycastDown.IsColliding())
        {
            if (_shape.Size != _colliderBoundsGrounded)
            {
                _shape.Size = _colliderBoundsGrounded;
                _collider.Position = _colliderOffsetGrounded;

                if (_raycastDown.IsColliding())
                    GlobalPosition += (_raycastDown.GetCollisionPoint().Y - GlobalPosition.Y - (_colliderBoundsGrounded.Y - _colliderBoundsAirborne.Y)) * Vector2.Up;
                else
                    GlobalPosition += (_colliderBoundsGrounded.Y - _colliderBoundsAirborne.Y) * Vector2.Up;
            }
            
        }
        else
        {
            if (_shape.Size != _colliderBoundsAirborne)
            {
                _shape.Size = _colliderBoundsAirborne;
                _collider.Position = _colliderOffsetAirborne;
            }
        }
    }
    #endregion
}
