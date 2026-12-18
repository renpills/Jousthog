using Godot;

namespace Jousthog;

public partial class PlayerComputer : Node
{
    private enum States
    {
        Wander,
        Defend,
        Attack,
        Victor,
    }

    [Export] private int _playerIndex = 0;

    [ExportGroup("Perception")]
    [Export] private float _detectionRange = 110f;
    [Export] private float _escapeRange = 150f;
    [Export] private bool _considerWrapping = true;
    [Export] private float _opponentRefreshInterval = 0.25f;

    [ExportGroup("Flapping")]
    [Export] private float _flapInterval = 0.2f;
    [Export] private float _verticalDeadzone = 4f;

    [ExportGroup("Wander state")]
    [Export] private float _screenMargin = 24f;
    [Export] private float _arrivalToleranceX = 12f;
    [Export] private float _arrivalToleranceY = 16f;
    [Export] private float _wanderDuration = 5f;

    [ExportGroup("Defend state")]
    [Export] private float _defendHeightGain = 24f;

    [ExportGroup("Attaack")]
    [Export] private float _attackHeightOffset = 6f;
    [Export] private float _attackGracePeriod = 0.25f;
    [Export] private float _missTolerance = 8f;
    [Export] private float _advantageLostMargin = 8f;

    [ExportGroup("Node Paths")]
    [Export] private NodePath _jousterPath = "..";

    private readonly StateMachine<States> _stateMachine = new();
    private readonly RandomNumberGenerator _rng = new();

    private Jouster _jouster = null;
    private Jouster _opponent = null;
    
    private float _opponentRefreshTimer = 0f;

    private float _flapCooldown = 0f;

    // Wander
    private Vector2 _wanderTarget = Vector2.Zero;
    private float _wanderTimer = 0f;

    // Attack
    private float _attackTimer = 0f;

    #region Lifecycle
    public override void _Ready()
    {
        _jouster = GetNode<Jouster>(_jousterPath);
        _rng.Randomize();

        _stateMachine.AddState(States.Wander, ProcessWander, EnterWander);
        _stateMachine.AddState(States.Defend, ProcessDefend, EnterDefend, ExitDefend);
        _stateMachine.AddState(States.Attack, ProcessAttack, EnterAttack);
        _stateMachine.SetInitialState(States.Wander);
    }

    public override void _PhysicsProcess(double delta)
    {
        if (!_jouster.IsEnabled || _jouster.AtPodium)
        {
            ReleaseInputs();
            if (_stateMachine.CurrentState != States.Wander)
                _stateMachine.ChangeState(States.Wander);
            return;
        }

        RefreshOpponent((float)delta);
        _stateMachine.Process((float)delta);
    }
    #endregion

    #region Wander state
    private void EnterWander()
    {
        ChooseWanderTarget();
        GD.Print("Enter wander");
    }

    private void ProcessWander(float delta)
    {
        if (TryEngageOpponent()) return;

        Vector2 position = _jouster.GlobalPosition;
        float x = GetHorizontalDistance(position.X, _wanderTarget.X);
        float y = _wanderTarget.Y - position.Y;

        _wanderTimer -= delta;
        bool arrived = Mathf.Abs(x) <= _arrivalToleranceX && Mathf.Abs(y) <= _arrivalToleranceY;
        if (arrived || _wanderTimer <= 0f)
        {
            GD.Print("Chose new target");
            ChooseWanderTarget();
            x = GetHorizontalDistance(position.X, _wanderTarget.X);
        }

        _jouster.WishDirection = Mathf.Abs(x) > _arrivalToleranceX ? Mathf.Sign(x) : 0;

        TryFlap(_wanderTarget.Y, delta);
    }

    private void ChooseWanderTarget()
    {
        Vector2 size = GetViewport().GetVisibleRect().Size;
        float x = _rng.RandfRange(_screenMargin, size.X - _screenMargin);
        float y = _rng.RandfRange(_screenMargin, size.Y - _screenMargin);

        _wanderTarget = new Vector2(x, y);
        _wanderTimer = _wanderDuration;
    }

    private bool TryEngageOpponent()
    {
        if (!HasOpponent()) return false;
        
        if (GetDistanceToOpponent() > _detectionRange) return false;
        
        bool advantage = _jouster.GlobalPosition.Y < _opponent.GlobalPosition.Y - 1f;

        if (advantage)
        {
            if (_opponent.Invulnerable) return false;
            
            _stateMachine.ChangeState(States.Attack);
        }
        else
        {
            _stateMachine.ChangeState(States.Defend);
        }

        return true;
    }
    #endregion

    #region Defend state
    private void EnterDefend()
    {
        _flapCooldown = 0f;
        GD.Print("Enter defend");
    }

    private void ProcessDefend(float delta)
    {
        if (!HasOpponent() || GetDistanceToOpponent() > _escapeRange)
        {
            _stateMachine.ChangeState(States.Wander);
            return;
        }

        float x = GetHorizontalDistance(_jouster.GlobalPosition.X, _opponent.GlobalPosition.X);
        int direction = Mathf.Abs(x) < 1f ? -_jouster.Direction : -Mathf.Sign(x);
        _jouster.WishDirection = direction;

        TryFlap(_opponent.GlobalPosition.Y - _defendHeightGain, delta);
    }

    private void ExitDefend()
    {
        ReleaseInputs();
    }
    #endregion

    #region Attack state
    private void EnterAttack()
    {
        GD.Print("Enter attack");
        _attackTimer = 0f;
        _flapCooldown = 0f;
    }

    private void ProcessAttack(float delta)
    {
        if (!HasOpponent() || _opponent.Invulnerable || GetDistanceToOpponent() > _escapeRange)
        {
            _stateMachine.ChangeState(States.Wander);
            return;
        }

        _attackTimer += delta;

        Vector2 position = _jouster.GlobalPosition;
        float x = GetHorizontalDistance(position.X, _opponent.GlobalPosition.X);
        
        if (_attackTimer >= _attackGracePeriod)
        {
            bool missed = x * _jouster.Direction < -_missTolerance;

            float advantage = _opponent.GlobalPosition.Y - position.Y;
            bool advantageLost = advantage < -_advantageLostMargin;

            if (missed || advantageLost)
            {
                _stateMachine.ChangeState(States.Defend);
                return;
            }
        }

        _jouster.WishDirection = Mathf.Abs(x) < 2f ? _jouster.Direction : Mathf.Sign(x);

        TryFlap(_opponent.GlobalPosition.Y - _attackHeightOffset, delta);
    }
    #endregion

    #region Control helpers
    private void TryFlap(float target, float delta)
    {
        _flapCooldown -= delta;
        _jouster.WishFlapping = false;

        bool wantsToFlap = _jouster.GlobalPosition.Y > target  + _verticalDeadzone;
        if (!wantsToFlap || _flapCooldown > 0f) return;

        _jouster.WishFlapping = true;
        _flapCooldown = _flapInterval;
    }

    private void ReleaseInputs()
    {
        _jouster.WishDirection = 0;
        _jouster.WishFlapping = false;
    }
    #endregion

    #region Opponent helpers
    private bool HasOpponent()
    {
        return IsInstanceValid(_opponent)
            && _opponent != null
            && _opponent.IsEnabled
            && _opponent.Visible;
    }

    private float GetDistanceToOpponent()
    {
        Vector2 position = _jouster.GlobalPosition;
        Vector2 opponent = _opponent.GlobalPosition;

        float x = GetHorizontalDistance(position.X, opponent.X);
        float y = opponent.Y - position.Y;
        return Mathf.Sqrt(x * x + y * y);
    }
    
    private void RefreshOpponent(float delta)
    {
        _opponentRefreshTimer -= delta;
        if (_opponentRefreshTimer > 0f && _opponent != null && IsInstanceValid(_opponent))
            return;
        
        _opponentRefreshTimer = _opponentRefreshInterval;
    }

    private Jouster FindNearestJouster()
    {
        Jouster found = null;
        float distance = float.MaxValue;

        foreach (Node node in GetTree().GetNodesInGroup("Jousters"))
        {
            if (node is not Jouster jouster || jouster == _jouster)
                continue;
            
            float d = _jouster.GlobalPosition.DistanceTo(jouster.GlobalPosition);
            if (d < distance)
            {
                found = jouster;
                distance = d;
            }
        }

        return found;
    }
    #endregion

    #region Screen helpers
    /// <summary>
    /// Horizontal distance from [a] to [b], taking screen wrap into account.
    /// </summary>
    private float GetHorizontalDistance(float a, float b)
    {
        float deltax = b - a;
        if (!_considerWrapping)
            return deltax;
 
        float width = GetViewport().GetVisibleRect().Size.X;
        if (deltax > width / 2f)
            deltax -= width;
        else if (deltax < -width / 2f)
            deltax += width;
 
        return deltax;
    }
    #endregion
}
