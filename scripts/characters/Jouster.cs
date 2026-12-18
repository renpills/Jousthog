using Godot;

namespace Jousthog;

[GlobalClass]
public partial class Jouster : CharacterBody2D, IKillable
{
    [Signal] public delegate void DiedEventHandler();
    [Signal] public delegate void KilledAnotherJousterEventHandler();

    [Export] private int _acceleration = 10;
    [Export] private int _airAcceleration = 6;
    [Export] private int _maximumSpeed = 192;
    [Export] private int _friction = 8;
    [Export] private int _gravity = 10;
    [Export] private int _gravityWhileJumping = 4;
    [Export] private int _maximumFallSpeed = 192;
    [Export] private int _jumpSpeed = 80;
    [Export] private int _clankForce = 80;

    [ExportGroup("Sound Settings")]
    [Export] private float _stepIntervalMin = 0.167f;
    [Export] private float _stepIntervalMax = 0.334f;
    [Export] private AudioStream _walkSound = null;
    [Export] private AudioStream _flapSound = null;
    [Export] private AudioStream _deathSound = null;

    [ExportGroup("Sprite Settings")]
    [Export] private float _skiddingThreshold = 0.9f;

    [ExportSubgroup("Animation Names")]
    [Export] private string _animationNameFlapping = "flapping";
    [Export] private string _animationNameAirborne = "airborne";
    [Export] private string _animationNameWalking = "walking";
    [Export] private string _animationNameSkidding = "skidding";
    [Export] private string _animationNameGrounded = "grounded";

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
    [Export] private NodePath _raycastDownPath = "RayCast2D";
    [Export] private NodePath _attackHitboxPath = "Area2D";
    [Export] private NodePath _invulnerablePath = "Invulnerable";

    // Node references
    private CollisionShape2D _collider = null;
    private RectangleShape2D _shape = null;
    private AnimatedSprite2D _sprite = null;
    private ShaderMaterial _shader = null;
    private RayCast2D _raycastDown = null;
    private Area2D _attackHitbox = null;
    private Timer _invulnerable = null;

    // Input variables
    public int WishDirection = 0;
    public bool WishFlapping = false;

    // State variables
    public bool AtPodium { get; set; } = false;
    public bool IsEnabled { get; private set; } = true;
    public bool Invulnerable { get; private set; } = false;
    public int Direction { get; private set; } = 1;
    private bool _canJump = false;
    private bool _isOnFloor = true;
    private bool _isLanding = false;
    private Vector2 _velocity = Vector2.Zero;

    // Footstep
    private float _stepCounter = 0;

    // Out of bounds
    private bool _outOfBounds = false;
    public const int LoopingMargin = 8;

    #region Enabling
    public void Enable() => ToggleProcess(true);
    public void Disable() => ToggleProcess(false);

    private void ToggleProcess(bool? enabled = null)
    {
        IsEnabled = enabled ?? !IsEnabled;

        SetProcessUnhandledKeyInput(IsEnabled);
        SetProcessUnhandledInput(IsEnabled);
        SetProcessShortcutInput(IsEnabled);
        SetProcessInput(IsEnabled);
        SetPhysicsProcess(IsEnabled);
        SetProcess(IsEnabled);
    }
    #endregion

    #region Invulnerable
    public void SetInvulnerable(float seconds = 2f)
    {
        Invulnerable = true;
        _invulnerable.Start(seconds);
        _shader.SetShaderParameter("active", true);
    }

    private void SetVulnerable()
    {
        Invulnerable = false;
        _invulnerable.Stop();
        _shader.SetShaderParameter("active", false);
    }
    #endregion

    #region Lifecycle
    public override void _Ready()
    {
        AddToGroup("Jousters");
        AddToGroup("Wrappable");

        _collider = GetNode<CollisionShape2D>(_colliderPath);
        _sprite = GetNode<AnimatedSprite2D>(_spritePath);
        _shader = _sprite.Material as ShaderMaterial;
        _raycastDown = GetNode<RayCast2D>(_raycastDownPath);
        _attackHitbox = GetNode<Area2D>(_attackHitboxPath);
        _invulnerable = GetNode<Timer>(_invulnerablePath);

        // Make rectangle shape unique to self
        _shape = new RectangleShape2D();
        _collider.Shape = _shape;

        // Exclude self from the raycasts
        _raycastDown.AddException(this);

        // Set invulnrable to false when timer finishes
        _invulnerable.OneShot = true;
        _invulnerable.Timeout += SetVulnerable;

        InitializeSpriteAnimation();
        InitializeCollisionShape();
    }

    public override void _PhysicsProcess(double delta)
    {
        ForcePhysicsUpdate();
        SetDirection(WishDirection);

        if (AtPodium) return;

        Accelerate();
        ClampSpeed();

        ApplyFriction();
        ApplyGravity();

        Jump();

        Velocity = _velocity;
        MoveAndSlide();
        ForcePhysicsUpdate();

        ProcessFootstepSounds(delta);
        
        Attack();

        ProcessSpriteAnimation();
        ProcessCollisionShape();
    }

    private void ForcePhysicsUpdate()
    {
        _raycastDown.ForceRaycastUpdate();

        _velocity = Velocity;
        _isOnFloor = IsOnFloor();
        _isLanding = Velocity.Y >= 0 && _raycastDown.IsColliding();
    }
    #endregion

    #region Movement
    public void SetDirection(int direction)
    {
        if (direction == 0)
            return;

        Direction = direction;
        _sprite.FlipH = direction < 0;

        _attackHitbox.Position = new Vector2(6 * direction, -6);
    }

    private void Accelerate()
    {
        if (WishDirection == 0)
            return;

        _velocity.X += (_isOnFloor ? _acceleration : _airAcceleration) * WishDirection;
    }

    private void ClampSpeed()
    {
        _velocity.X = Mathf.Clamp(_velocity.X, -_maximumSpeed, _maximumSpeed);
    }

    private void ApplyFriction()
    {
        if (!_isOnFloor)
            return;

        _velocity.X = Mathf.MoveToward(_velocity.X, 0, _friction);
    }

    private void ApplyGravity()
    {
        if (_isOnFloor)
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

        SoundPlayer.PlayOnNode(_flapSound, this);
    }
    #endregion

    #region Attacking
    public async void Kill()
    {
        EmitSignal(SignalName.Died);
        Disable();

        _sprite.Play("death");

        SoundPlayer.PlayOnNode(_deathSound, this);
        
        await ToSignal(_sprite, AnimatedSprite2D.SignalName.AnimationFinished);

        Visible = false;
    }

    private void Attack()
    {
        var bodies = _attackHitbox.GetOverlappingBodies();
        Jouster other = null;

        foreach (Node2D body in bodies)
        {
            if (body is Jouster jouster && jouster != this)
            {
                other = jouster;
                break;
            }
        }

        if (other == null || !other.IsEnabled || other.Invulnerable)
        {
            return;
        }
        
        if (_velocity.X * Direction < _maximumSpeed / 5f)
        {
            ApplyClankForce();
            return;
        }
        
        if (Direction == other.Direction)
        {
            other.Kill();
            EmitSignal(SignalName.KilledAnotherJouster);
        }
        else
        {
            float advantage = other.GlobalPosition.Y - GlobalPosition.Y;

            if (advantage >= 1)
            {
                other.Kill();
                EmitSignal(SignalName.KilledAnotherJouster);
            }
            else if (advantage >= -1)
            {
                ApplyClankForce();
            }
        }
    }

    private void ApplyClankForce()
    {
        float speed = Mathf.Abs(Velocity.X);
        if (speed == 0f)
        {
            return;
        }

        float force = Mathf.Max(speed, _clankForce) * -Direction;
        Velocity = new Vector2(force, Velocity.Y);
        SetDirection(Direction * -1);
    }
    #endregion

    #region Footsteps
    private void ProcessFootstepSounds(double delta)
    {
        float speed = Mathf.Abs(Velocity.X);

        if (!_isOnFloor || WishDirection == 0 || speed <= 0f)
        {
            _stepCounter = _stepIntervalMax;
            return;
        }

        float t = Mathf.Clamp(Mathf.InverseLerp(0f, _maximumSpeed, speed), 0f, 1f);
        float stepInterval = Mathf.Lerp(_stepIntervalMax, _stepIntervalMin, t);

        _stepCounter += (float)delta;
        if (_stepCounter < stepInterval) return;
        
        _stepCounter -= stepInterval;
        SoundPlayer.PlayOnNode(_walkSound, this);
    }
    #endregion

    #region Sprite/Shape
    private void InitializeCollisionShape()
    {
        _shape.Size = _colliderBoundsGrounded;
        _collider.Position = _colliderOffsetGrounded;
    }

    private void ProcessCollisionShape()
    {
        if (_isOnFloor || _isLanding)
        {
            if (_shape.Size == _colliderBoundsGrounded)
            {
                return;
            }
            
            float airborneBottom = _colliderOffsetAirborne.Y + _colliderBoundsAirborne.Y / 2f;
            float groundedBottom = _colliderOffsetGrounded.Y + _colliderBoundsGrounded.Y / 2f;

            float floor = _isOnFloor ? GlobalPosition.Y + airborneBottom : _raycastDown.GetCollisionPoint().Y;

            GlobalPosition = new Vector2(GlobalPosition.X, floor - groundedBottom);

            _shape.Size = _colliderBoundsGrounded;
            _collider.Position = _colliderOffsetGrounded;
        }
        else if (_shape.Size != _colliderBoundsAirborne)
        {
            _shape.Size = _colliderBoundsAirborne;
            _collider.Position = _colliderOffsetAirborne;
        }
    }

    private void InitializeSpriteAnimation()
    {
        _sprite.Play(_animationNameGrounded);
    }

    private void ProcessSpriteAnimation()
    {
        SetAnimation(GetAnimation());
        
        float speed = Mathf.Abs(Velocity.X);
        float t = Mathf.Clamp(Mathf.InverseLerp(0f, _maximumSpeed, speed), 0f, 1f);
        _sprite.SpeedScale = Mathf.Lerp(1f, 2f, t);
    }

    public void SetAnimation(string animName)
    {
        if (_sprite.Animation != animName)
            _sprite.Play(animName);
    }

    private string GetAnimation()
    {
        if (_isOnFloor)
        {
            return GetGroundedAnimationName();
        }
        else
        {
            return GetAirborneAnimationName();
        }
    }

    private string GetGroundedAnimationName()
    {
        if (WishDirection != 0)
        {
            return _animationNameWalking;
        }
        else if (Mathf.Abs(Velocity.X) > _maximumSpeed * _skiddingThreshold)
        {
            return _animationNameSkidding;
        }
        else
        {
            return _animationNameGrounded;
        }
    }

    private string GetAirborneAnimationName()
    {
        if (WishFlapping)
        {
            return _animationNameFlapping;
        }
        else
        {
            return _animationNameAirborne;
        }
    }
    #endregion

}
