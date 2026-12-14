using Godot;

namespace Jousting;

public partial class Camera : Camera2D
{
    [Export] private float _transitionTime = 2f;

    [ExportGroup("Node Paths")]
    [Export] private NodePath _offScreenLeftPath = "Area2D_1";
    [Export] private NodePath _offScreenRightPath = "Area2D_2";

    private Area2D _offScreenLeft = null;
    private Area2D _offScreenRight = null;

    private int _currentStage = 0;

    private enum State
    {
        Jousting,
        AwaitExitRight,
        AwaitExitLeft,
        Transitioning,
    }

    private State _gameState = State.Jousting;

    public override void _EnterTree()
    {
        EventBus.Connect(EventName.Player1_Died, Callable.From(On_Player1_Died));
        EventBus.Connect(EventName.Player2_Died, Callable.From(On_Player2_Died));
        EventBus.Connect(EventName.Players_Died, Callable.From(On_Players_Died));
    }

    public override void _Ready()
    {
        _offScreenLeft = GetNode<Area2D>(_offScreenLeftPath);
        _offScreenRight = GetNode<Area2D>(_offScreenRightPath);

        _offScreenLeft.BodyEntered += BodyOutOfBounds;
        _offScreenRight.BodyEntered += BodyOutOfBounds;
    }

    public override void _ExitTree()
    {
        EventBus.Disconnect(EventName.Player1_Died, Callable.From(On_Player1_Died));
        EventBus.Disconnect(EventName.Player2_Died, Callable.From(On_Player2_Died));
    }

    private void On_Player1_Died() => _gameState = State.AwaitExitLeft;
    private void On_Player2_Died() => _gameState = State.AwaitExitRight;
    private void On_Players_Died() => _gameState = State.Jousting;

    private void BodyOutOfBounds(Node2D body)
    {
        switch (_gameState)
        {
            case State.Jousting:
                WrapAcrossScreen(body);
                break;
            case State.AwaitExitRight:
                if (body.GlobalPosition.X < GlobalPosition.X)
                {
                    WrapAcrossScreen(body);
                    break;
                }
                StartCameraTween(body, CreateTween(), 1);
                break;
            case State.AwaitExitLeft:
                if (body.GlobalPosition.X > GlobalPosition.X)
                {
                    WrapAcrossScreen(body);
                    break;
                }
                StartCameraTween(body, CreateTween(), -1);
                break;
            case State.Transitioning:
                break;
        }
    }

    private void WrapAcrossScreen(Node2D node)
    {
        if (!node.IsInGroup("Wrappable"))
            return;

        float sign = Mathf.Sign(GlobalPosition.X - node.GlobalPosition.X);
        float xpos = (GetViewportRect().Size.X / 2) + Jouster.LoopingMargin / 2;
        node.GlobalPosition = new((xpos * sign) + GlobalPosition.X, node.GlobalPosition.Y);
    }

    private async void StartCameraTween(Node2D node, Tween tween, int direction)
    {
        if (node is not Jouster jouster)
        {
            WrapAcrossScreen(node);
            return;
        }

        EventBus.Trigger(EventName.Stage_Leave, _currentStage);

        jouster.Disable();

        direction = Mathf.Sign(direction);

        float xposition = GlobalPosition.X + (GetViewportRect().Size.X * direction);
        Vector2 targetPosition = new(xposition, GlobalPosition.Y);

        tween.SetTrans(Tween.TransitionType.Linear);
        tween.TweenProperty(this, "global_position", targetPosition, _transitionTime);

        _gameState = State.Transitioning;

        GD.Print($"Leaving stage {_currentStage}");
        
        await ToSignal(tween, Tween.SignalName.Finished);

        _gameState = State.Jousting;
        _currentStage += direction;

        jouster.Enable();
        
        EventBus.Trigger(EventName.Stage_Enter, _currentStage);
        GD.Print($"Entered stage {_currentStage}");
    }

}
