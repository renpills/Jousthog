using System.Collections.Generic;
using Godot;
using Godot.Collections;

namespace Jousthog;

public partial class PlayerComputer : Node
{
    private enum States
    {
        Wander,
        Defend,
        Attack,
    }

    [Export] private int _playerIndex = 0;

    [ExportGroup("Perception")]
    [Export] private float _detectionRange = 48f;
    [Export] private float _escapeRange = 64f;
    [Export] private bool _considerWrapping = true;
    [Export] private float _opponentRefreshInterval = 0.25f;

    [ExportGroup("Flapping")]
    [Export] private float _flapInterval = 0.144f;
    [Export] private float _verticalDeadzone = 4f;

    [ExportGroup("Wander state")]
    [Export] private float _screenMargin = 24f;
    [Export] private float _arrivalToleranceX = 12f;
    [Export] private float _arrivalToleranceY = 16f;
    [Export] private float _wanderDuration = 5f;

    [ExportGroup("Defend state")]
    [Export] private float _defendHeightGain = 48f;
    [Export] private float _defendMaxDuration = 4f;

    [ExportGroup("Attack state")]
    [Export] private float _attackHeightOffset = 6f;
    [Export] private float _attackGracePeriod = 0.25f;
    [Export] private float _attackMissTolerance = 8f;
    [Export] private float _advantageLostMargin = 8f;
    [Export] private float _attackMaxPathLength = 256f;
    [Export] private float _attackRetryDelay = 1f;

    [ExportGroup("Pathfinding")]
    [Export(PropertyHint.Layers2DPhysics)] private uint _collisionMask = 1;
    [Export] private float _cellSize = 8f;
    [Export] private Vector2 _agentSize = new(12f, 16f);
    [Export] private float _wallPenalty = 2f;
    [Export] private float _repathInterval = 0.25f;
    [Export] private float _waypointRadius = 10f;
    [Export] private float _lookAhead = 0.15f;
    [Export] private float _pathTolerance = 3f;

    [ExportGroup("Stuck detection")]
    [Export] private float _stuckCheckInterval = 0.5f;
    [Export] private float _stuckDistance = 4f;
    [Export] private float _forcePathDuration = 2f;
    [Export] private float _unstuckClimbHeight = 24f;
    [Export] private float _unstuckMaxDuration = 1.5f;
    [Export] private float _unstuckFlapWindow = 4f;
    [Export] private int _unstuckMaxEscalation = 4;
    // [Export] private float _blockedCellDuration = 3f;

    [ExportGroup("Node Paths")]
    [Export] private NodePath _jousterPath = "..";

    private readonly StateMachine<States> _stateMachine = new();
    private readonly RandomNumberGenerator _rng = new();

    private Jouster _jouster = null;
    private Jouster _opponent = null;

    private float _opponentRefreshTimer = 0f;

    private bool _wantsToFlap = false;
    private float _flapCooldown = 0f;

    // Wander
    private Vector2 _wanderTarget = Vector2.Zero;
    private float _wanderTimer = 0f;

    // Defend
    private float _defendTimer = 0f;

    // Attack
    private float _attackTimer = 0f;
    private float _attackRetryTimer = 0f;
    private bool _isForcedAttack = false;

    // Winner
    private bool _isAdvancing = false;

    // Pathfinding
    private AStarGrid2D _grid = null;
    private int _gridFirstStage = 0;
    private int _gridLastStage = 0;
    private Vector2[] _path = [];
    private int _pathIndex = 0;
    private float _pathLength = 0f;
    private Vector2 _pathGoal = Vector2.Zero;
    private float _repathTimer = 0f;

    // Stuck detection
    private Vector2 _stuckCheckPosition = Vector2.Zero;
    private float _checkTimer = 0f;
    private float _stuckTimer = 0f;
    private float _unstuckTimer = 0f;
    private float _unstuckTarget = 0f;
    private int _stuckCount = 0;
    private float _timeSinceStuck = 9001f;



    #region Lifecycle
    public override void _EnterTree()
    {
        EventBus.Connect(EventName.Player1_Died, Callable.From(On_Player1_Died));
        EventBus.Connect(EventName.Player2_Died, Callable.From(On_Player2_Died));
    }

    public override void _Ready()
    {
        _jouster = GetNode<Jouster>(_jousterPath);
        _jouster.KilledAnotherJouster += IncreaseKillCount;

        _rng.Randomize();

        _stateMachine.AddState(States.Wander, ProcessWander, EnterWander);
        _stateMachine.AddState(States.Defend, ProcessDefend, EnterDefend, ExitDefend);
        _stateMachine.AddState(States.Attack, ProcessAttack, EnterAttack);
        _stateMachine.SetInitialState(States.Wander);
    }

    public override void _ExitTree()
    {
        EventBus.Disconnect(EventName.Player1_Died, Callable.From(On_Player1_Died));
        EventBus.Disconnect(EventName.Player2_Died, Callable.From(On_Player2_Died));
    }

    public override void _PhysicsProcess(double delta)
    {
        if (!_jouster.IsEnabled || _jouster.AtPodium)
        {
            _isAdvancing = false;
            ReleaseInputs();
            if (_stateMachine.CurrentState != States.Wander)
                _stateMachine.ChangeState(States.Wander);
            return;
        }

        _attackRetryTimer -= (float)delta;
        _timeSinceStuck += (float)delta;

        RefreshOpponent((float)delta);
        UpdatePathfinding();

        if (_unstuckTimer > 0f)
        {
            ProcessUnsticking((float)delta);
            return;
        }

        _wantsToFlap = false;

        _stateMachine.Process((float)delta);

        CheckIfStuck((float)delta);
    }
    #endregion

    #region Player died
    private void On_Player1_Died() => PlayerDied(1);
    private void On_Player2_Died() => PlayerDied(2);

    private void PlayerDied(int index)
    {
        if (index == _playerIndex) return;

        Vector2 size = GetViewport().GetVisibleRect().Size;
        int direction = _playerIndex == 1 ? 1 : -1;
        int nextStage = GetStageIndex(_jouster.GlobalPosition.X) + direction;

        _wanderTarget = new Vector2((nextStage + 0.5f) * size.X, _jouster.GlobalPosition.Y);
        _isAdvancing = true;

        if (_stateMachine.CurrentState != States.Wander)
            _stateMachine.ChangeState(States.Wander);
    }

    private void IncreaseKillCount()
    {
        switch (_playerIndex)
        {
            case 1:
                EventBus.Trigger(EventName.Player1_GotKill);
                break;
            case 2:
                EventBus.Trigger(EventName.Player2_GotKill);
                break;
        }
    }
    #endregion

    #region Wander state
    private void EnterWander()
    {
        GD.Print("Enter wander");

        // Keep the manually set target if advancing
        if (!_isAdvancing) ChooseWanderTarget();
    }

    private void ProcessWander(float delta)
    {
        if (TryEngageOpponent()) return;

        Vector2 position = _jouster.GlobalPosition;
        float x = GetHorizontalWrap(position.X, _wanderTarget.X);
        float y = _wanderTarget.Y - position.Y;

        if (_isAdvancing)
        {
            if (Mathf.Abs(x) <= _arrivalToleranceX)
            {
                _isAdvancing = false;
                _wanderTimer = 0f;
            }
        }
        else
        {
            _wanderTimer -= delta;
            if (Mathf.Abs(x) <= _arrivalToleranceX && Mathf.Abs(y) <= _arrivalToleranceY)
                _wanderTimer = 0f;
        }

        if (!_isAdvancing && _wanderTimer <= 0f)
        {
            GD.Print("Chose new target");
            ChooseWanderTarget();
        }

        if (!NavigateTo(_wanderTarget, delta) && !_isAdvancing)
            _wanderTimer = 0f;
    }

    private void ChooseWanderTarget()
    {
        Rect2 stage = GetStageRect(_jouster.GlobalPosition.X);
        Vector2 point = stage.GetCenter();

        for (int i = 0; i < 16; i++)
        {
            point = new Vector2(
                _rng.RandfRange(stage.Position.X + _screenMargin, stage.End.X - _screenMargin),
                _rng.RandfRange(stage.Position.Y + _screenMargin, stage.End.Y - _screenMargin)
            );

            if (!IsSolidAt(point)) break;
        }

        _wanderTarget = point;
        _wanderTimer = _wanderDuration;
    }

    private bool TryEngageOpponent()
    {
        if (!HasOpponent()) return false;

        if (GetDistanceToOpponent() > _detectionRange) return false;

        bool advantage = _jouster.GlobalPosition.Y < _opponent.GlobalPosition.Y;

        if (advantage)
        {
            if (_opponent.Invulnerable || _attackRetryTimer > 0f) return false;

            _isForcedAttack = false;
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
        GD.Print("Enter defend");

        _flapCooldown = 0f;
        _defendTimer = 0f;
    }

    private void ProcessDefend(float delta)
    {
        if (!HasOpponent() || GetDistanceToOpponent() > _escapeRange)
        {
            _stateMachine.ChangeState(States.Wander);
            return;
        }

        _defendTimer += delta;
        if (_defendTimer >= _defendMaxDuration && !_opponent.Invulnerable && _attackRetryTimer <= 0f)
        {
            _isForcedAttack = true;
            _stateMachine.ChangeState(States.Attack);
        }

        float x = GetHorizontalWrap(_jouster.GlobalPosition.X, _opponent.GlobalPosition.X);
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
        Vector2 opponent = _opponent.GlobalPosition;

        if (!HasLineOfSight(position, opponent))
        {
            Vector2 goal = new(opponent.X, opponent.Y - _attackHeightOffset);

            if (!FollowPathTo(goal, delta) || _pathLength > _attackMaxPathLength)
            {
                // no path found or it was too far away
                _attackRetryTimer = _attackRetryDelay;
                _stateMachine.ChangeState(States.Wander);
                return;
            }

            _attackTimer = 0f;
            return;
        }

        float x = GetHorizontalWrap(position.X, opponent.X);

        if (_attackTimer >= _attackGracePeriod)
        {
            bool missed = x * _jouster.Direction < -_attackMissTolerance;

            float advantage = opponent.Y - position.Y;
            bool advantageLost = !_isForcedAttack && advantage < -_advantageLostMargin;

            if (missed || advantageLost)
            {
                _stateMachine.ChangeState(States.Defend);
                return;
            }
        }

        _jouster.WishDirection = Mathf.Abs(x) < 2f ? _jouster.Direction : Mathf.Sign(x);

        TryFlap(opponent.Y - _attackHeightOffset, delta);
    }
    #endregion

    #region Pathfinding
    private bool NavigateTo(Vector2 target, float delta)
    {
        if (HasLineOfSight(_jouster.GlobalPosition, target))
        {
            MoveToward(target, _arrivalToleranceX, delta);
            return true;
        }

        if (FollowPathTo(target, delta))
            return true;

        MoveToward(target, _arrivalToleranceX, delta);
        return false;
    }

    private bool FollowPathTo(Vector2 target, float delta)
    {
        _repathTimer -= delta;
        if (_repathTimer <= 0f || target.DistanceTo(_pathGoal) > _cellSize * 2f)
            BuildPath(target);

        if (_path.Length == 0)
            return false;

        Vector2 position = _jouster.GlobalPosition;
        while (_pathIndex < _path.Length - 1 && position.DistanceTo(_path[_pathIndex]) <= _waypointRadius)
            _pathIndex++;

        MoveToward(_path[_pathIndex], _pathTolerance, delta);
        return true;
    }

    private void MoveToward(Vector2 point, float tolerance, float delta)
    {
        float x = GetHorizontalWrap(_jouster.GlobalPosition.X, point.X);

        x -= _jouster.Velocity.X * _lookAhead;

        _jouster.WishDirection = Mathf.Abs(x) > tolerance ? Mathf.Sign(x) : 0;

        TryFlap(point.Y, delta);
    }
    #endregion

    #region Check stuck
    private void CheckIfStuck(float delta)
    {
        _checkTimer += delta;

        if (_jouster.WishDirection != 0 || _wantsToFlap)
            _stuckTimer += delta;
        
        if (_checkTimer < _stuckCheckInterval)
            return;
        
        Vector2 position = _jouster.GlobalPosition;
        bool tried = _stuckTimer >= _stuckCheckInterval * 0.8f;
        bool stuck = tried && position.DistanceTo(_stuckCheckPosition) < _stuckDistance;

        _checkTimer = 0f;
        _stuckTimer = 0f;
        _stuckCheckPosition = position;
        
        _repathTimer = 0f;

        if (stuck && _jouster.WishDirection != 0) StartUnsticking();
    }

    private void StartUnsticking()
    {
        GD.Print($"Unsticking from {_jouster.GlobalPosition}");

        _stuckCount = _timeSinceStuck <= _unstuckFlapWindow ? Mathf.Min(_stuckCount + 1, _unstuckMaxEscalation) : 1;
        _timeSinceStuck = 0f;

        _unstuckTarget = _jouster.GlobalPosition.Y - _unstuckClimbHeight * _stuckCount;
        _unstuckTimer = _unstuckMaxDuration;
    }

    private void ProcessUnsticking(float delta)
    {
        _unstuckTimer -= delta;

        _jouster.WishDirection = 0;
        TryFlap(_unstuckTarget, delta);

        bool unstuck = _jouster.GlobalPosition.Y <= _unstuckTarget + _verticalDeadzone;
        if (unstuck || _unstuckTimer <= 0f)
            StopUnsticking();
    }

    private void StopUnsticking()
    {
        _unstuckTimer = 0f;
        _repathTimer = 0f;
    }
    #endregion

    
    #region Control helpers
    private void TryFlap(float target, float delta)
    {
        _flapCooldown -= delta;
        _jouster.WishFlapping = false;

        _wantsToFlap = _jouster.GlobalPosition.Y > target + _verticalDeadzone;
        if (!_wantsToFlap || _flapCooldown > 0f) return;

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

        float x = GetHorizontalWrap(position.X, opponent.X);
        float y = opponent.Y - position.Y;
        return Mathf.Sqrt(x * x + y * y);
    }

    private void RefreshOpponent(float delta)
    {
        _opponentRefreshTimer -= delta;
        if (_opponentRefreshTimer > 0f && _opponent != null && IsInstanceValid(_opponent))
            return;

        _opponentRefreshTimer = _opponentRefreshInterval;
        _opponent = FindNearestOpponent();
    }

    private Jouster FindNearestOpponent()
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

    #region Astar helpers
    private void UpdatePathfinding()
    {
        float minimum = _jouster.GlobalPosition.X;
        float maximum = minimum;

        if (_isAdvancing)
        {
            minimum = Mathf.Min(minimum, _wanderTarget.X);
            maximum = Mathf.Max(maximum, _wanderTarget.X);
        }

        if (HasOpponent() && GetDistanceToOpponent() <= _escapeRange)
        {
            float opponent = _opponent.GlobalPosition.X;
            minimum = Mathf.Min(minimum, opponent);
            maximum = Mathf.Max(maximum, opponent);
        }

        int first = GetStageIndex(minimum);
        int last = GetStageIndex(maximum);

        if (_grid != null && first >= _gridFirstStage && last <= _gridLastStage)
            return;

        BuildGrid(first, last);
    }

    private void BuildGrid(int firstStage, int lastStage)
    {
        Vector2 stage = GetViewport().GetVisibleRect().Size;

        int left = Mathf.FloorToInt(firstStage * stage.X / _cellSize);
        int right = Mathf.CeilToInt((lastStage + 1) * stage.X / _cellSize);
        int bottom = Mathf.CeilToInt(stage.Y / _cellSize);
        var region = new Rect2I(left, 0, right - left, bottom);

        _grid = new AStarGrid2D
        {
            Region = region,
            CellSize = new Vector2(_cellSize, _cellSize),
            Offset = new Vector2(_cellSize, _cellSize) / 2f,
            DiagonalMode = AStarGrid2D.DiagonalModeEnum.OnlyIfNoObstacles,
            DefaultComputeHeuristic = AStarGrid2D.Heuristic.Octile,
            DefaultEstimateHeuristic = AStarGrid2D.Heuristic.Octile,
        };

        _grid.Update();

        MarkSolids(region);
        if (_wallPenalty > 1f) ApplyWallPenalty(region);

        _gridFirstStage = firstStage;
        _gridLastStage = lastStage;

        _path = [];
        _repathTimer = 0f;
    }

    private void MarkSolids(Rect2I region)
    {
        PhysicsDirectSpaceState2D space = _jouster.GetWorld2D().DirectSpaceState;

        Array<Rid> exclude = [];
        foreach (Node node in GetTree().GetNodesInGroup("Jousters"))
            if (node is CollisionObject2D body)
                exclude.Add(body.GetRid());

        var query = new PhysicsShapeQueryParameters2D
        {
            Shape = new RectangleShape2D { Size = _agentSize },
            CollisionMask = _collisionMask,
            Exclude = exclude,
        };

        for (int x = region.Position.X; x < region.End.X; x++)
        {
            for (int y = region.Position.Y; y < region.End.Y; y++)
            {
                query.Transform = new Transform2D(0f, new Vector2(x + 0.5f, y + 0.5f) * _cellSize);
                if (space.IntersectShape(query, 1).Count > 0) _grid.SetPointSolid(new Vector2I(x, y));
            }
        }
    }

    private void ApplyWallPenalty(Rect2I region)
    {
        for (int x = region.Position.X; x < region.End.X; x++)
        {
            for (int y = region.Position.Y; y < region.End.Y; y++)
            {
                var cell = new Vector2I(x, y);
                if (!_grid.IsPointSolid(cell) && IsTouchingSolid(cell))
                    _grid.SetPointWeightScale(cell, _wallPenalty);
            }
        }
    }

    private bool IsTouchingSolid(Vector2I cell)
    {
        for (int x = -1; x <= 1; x++)
        {
            for (int y = -1; y <= 1; y++)
            {
                Vector2I neighbour = cell + new Vector2I(x, y);
                if (_grid.IsInBoundsv(neighbour) && _grid.IsPointSolid(neighbour))
                    return true;
            }
        }

        return false;
    }

    private void BuildPath(Vector2 target)
    {
        _repathTimer = _repathInterval;
        _pathGoal = target;
        _pathIndex = 0;
        _pathLength = 0f;
        _path = FindPath(_jouster.GlobalPosition, target);

        for (int i = 1; i < _path.Length; i++)
            _pathLength += _path[i - 1].DistanceTo(_path[i]);
    }

    private Vector2[] FindPath(Vector2 from, Vector2 to)
    {
        if (_grid == null) return [];

        Vector2I? start = FindOpenCell(WorldToCell(from));
        Vector2I? goal = FindOpenCell(WorldToCell(to));
        if (start == null || goal == null) return [];

        return _grid.GetPointPath(start.Value, goal.Value);
    }

    private Vector2I? FindOpenCell(Vector2I cell)
    {
        if (!_grid.IsPointSolid(cell))
            return cell;

        for (int radius = 1; radius <= 4; radius++)
        {
            Vector2I best = cell;
            float bestDistance = float.MaxValue;
            for (int x = -radius; x <= radius; x++)
            {
                for (int y = -radius; y <= radius; y++)
                {
                    if (Mathf.Max(Mathf.Abs(x), Mathf.Abs(y)) != radius)
                        continue;

                    Vector2I candidate = cell + new Vector2I(x, y);
                    if (!_grid.IsInBoundsv(candidate) || _grid.IsPointSolid(candidate))
                        continue;
                    
                    float distance = x * x + y * y;
                    if (distance < bestDistance)
                    {
                        best = candidate;
                        bestDistance = distance;
                    }
                }
            }

            if (bestDistance < float.MaxValue)
                return best;
        }

        return null;
    }

    private Vector2I WorldToCell(Vector2 position)
    {
        Rect2I region = _grid.Region;
        return new Vector2I(
            Mathf.Clamp(Mathf.FloorToInt(position.X / _cellSize), region.Position.X, region.End.X - 1),
            Mathf.Clamp(Mathf.FloorToInt(position.Y / _cellSize), region.Position.Y, region.End.Y - 1)
        );
    }

    private bool IsSolidAt(Vector2 point)
    {
        if (_grid == null)
            return false;
        
        var cell = new Vector2I(
            Mathf.FloorToInt(point.X / _cellSize),
            Mathf.FloorToInt(point.Y / _cellSize)
        );

        return _grid.IsInBoundsv(cell) && _grid.IsPointSolid(cell);
    }

    private bool HasLineOfSight(Vector2 from, Vector2 to)
    {
        if (_grid == null)
            return true;
        
        to.X = from.X + GetHorizontalWrap(from.X, to.X);

        Vector2 offset = to - from;
        float distance = offset.Length();

        float checkDistance = distance - _cellSize * 1.5f;
        if (checkDistance <= 0f) return true;

        Vector2 direction = offset / distance;
        float step = _cellSize / 2f;

        for (float d = step; d <= checkDistance; d += step)
        {
            if (IsSolidAt(from + direction * d))
                return false;
        }

        return true;
    }
    #endregion

    #region Screen helpers
    private Rect2 GetStageRect(float x)
    {
        Vector2 size = GetViewport().GetVisibleRect().Size;
        return new Rect2(GetStageIndex(x) * size.X, 0f, size.X, size.Y);
    }

    /// <summary>
    /// Index of the stage that contains [x]. Each stage is one viewport wide.
    /// </summary>
    private int GetStageIndex(float x)
    {
        return Mathf.FloorToInt(x / GetViewport().GetVisibleRect().Size.X);
    }

    /// <summary>
    /// Horizontal distance from [a] to [b], taking screen wrap into account.
    /// </summary>
    private float GetHorizontalWrap(float a, float b)
    {
        float deltax = b - a;
        if (!_considerWrapping || _isAdvancing)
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
