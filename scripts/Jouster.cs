using Godot;
using System;

public partial class Jouster : CharacterBody2D
{
    private const string _ColliderPath = "CollisionShape2D";
    private const string _SpritePath = "AnimatedSprite2D";

    private CollisionShape2D _collider = null;
    private AnimatedSprite2D _sprite = null;

    [Export] private int _jumpSpeed = 152;
    [Export] private int _maxSpeedGrounded = 102;
    [Export] private int _maxSpeedAirborne = 192;
    [Export] private int _accelerationGrounded = 11;
    [Export] private int _accelerationAirborne = 4;
    [Export] private int _maxFallingSpeed = 192;
    [Export] private int _gravity = 10;
    [Export] private int _gravityWhileJumping = 4;
    [Export] private int _friction = 8;

    [Export] private Vector2 _colliderBoundsGrounded = new(8f, 24f);
    [Export] private Vector2 _colliderOffsetGrounded = new(0f, 0f);
    [Export] private Vector2 _colliderBoundsAirborne = new(8f, 12f);
    [Export] private Vector2 _colliderOffsetAirborne = new(0f, -6f);


    // Input variables
    public int WishDirection = 0;
    public bool WishFlapping = false;

    private int _direction = 1;
    private bool _grounded = false;
    private Vector2 _velocity = Vector2.Zero;

    private bool _canJump = false;

    #region Lifecycle
    public override void _Ready()
    {
        _collider = GetNode<CollisionShape2D>(_ColliderPath);
        _sprite = GetNode<AnimatedSprite2D>(_SpritePath);
    }

    public override void _PhysicsProcess(double delta)
    {
        _velocity = Velocity;
        _grounded = IsOnFloor();
        UpdateDirection(WishDirection);

        Accelerate();

        ApplyFriction();
        ApplyGravity();

        Jump();

        Velocity = _velocity;
        MoveAndSlide();

        UpdateSprite();
        UpdateShapes();
    }
    #endregion

    #region Movement
    private void UpdateDirection(int direction)
    {
        if (WishDirection == 0) return;

        _direction = direction;
        _sprite.FlipH = direction < 0;
    }

    private void Accelerate()
    {
        int acceleration = _grounded ? _accelerationGrounded : _accelerationAirborne;
        
        if (WishDirection != 0) _velocity.X += WishDirection * acceleration;
    }

    private void ApplyFriction()
    {
        if (!_grounded) return;

        _velocity.X = Mathf.MoveToward(_velocity.X, 0, _friction);
    }

    private void ApplyGravity()
    {
        if (_grounded) return;

        _velocity.Y += _velocity.Y < 0 && WishFlapping ? _gravityWhileJumping : _gravity;
        _velocity.Y = Mathf.Min(_velocity.Y, _maxFallingSpeed);
    }

    private void Jump()
    {
        if (!WishFlapping)
        {
            _canJump = true;
            return;
        }

        if (!_canJump) return;

        _velocity.Y = -_jumpSpeed;
        _canJump = false;
    }

    private void ClampMaxSpeed()
    {
        if (_grounded) _velocity.X = Mathf.Clamp(_velocity.X, -_maxSpeedGrounded, _maxSpeedGrounded);
        else _velocity.X = Mathf.Clamp(_velocity.X, -_maxSpeedAirborne, _maxSpeedAirborne);
    }
    #endregion

    #region Sprite/Shape
    private void UpdateSprite()
    {
        string newAnimation;

        if (_grounded)
        {
            newAnimation = WishDirection != 0
                ? "walking"
                : Mathf.Abs(_velocity.X) > _maxSpeedGrounded * 0.9f
                    ? "stopping"
                    : "grounded";
        }
        else
        {
            newAnimation = WishFlapping
                ? "flapping"
                : "airborne";
        }

        if (_sprite.Animation != newAnimation)
            _sprite.Play(newAnimation);
    }

    private void UpdateShapes()
    {
        if (_grounded)
        {
            if (((RectangleShape2D)_collider.Shape).Size != _colliderBoundsGrounded)
                ((RectangleShape2D)_collider.Shape).Size = _colliderBoundsGrounded;
            if (_collider.Position != _colliderOffsetGrounded)
                _collider.Position = _colliderOffsetGrounded;
        }
        else
        {
            if (((RectangleShape2D)_collider.Shape).Size != _colliderBoundsAirborne)
                ((RectangleShape2D)_collider.Shape).Size = _colliderBoundsAirborne;
            if (_collider.Position != _colliderOffsetAirborne)
                _collider.Position = _colliderOffsetAirborne;
        }
    }
    #endregion

}
