using System.Threading.Tasks;
using Godot;
using Jousting;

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
        Event.Listen(Route.Player1_Died, Callable.From(On_Player1_Died));
        Event.Listen(Route.Player2_Died, Callable.From(On_Player2_Died));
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
        Event.Forget(Route.Player1_Died, Callable.From(On_Player1_Died));
        Event.Forget(Route.Player2_Died, Callable.From(On_Player2_Died));
    }

    private void On_Player1_Died() => _gameState = State.AwaitExitLeft;
    private void On_Player2_Died() => _gameState = State.AwaitExitRight;

    private void BodyOutOfBounds(Node2D body)
    {
        switch (_gameState)
        {
            case State.Jousting:
                WrapAcrossScreen(body);
                break;
            case State.AwaitExitRight:
                StartCameraTween(1);
                break;
            case State.AwaitExitLeft:
                StartCameraTween(-1);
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
        GD.Print($"Wrapped {node.Name} to {xpos * sign}.");
    }

    private async void StartCameraTween(int direction)
    {
        direction = Mathf.Sign(direction);

        float target = GetViewportRect().Size.X * direction;
        Vector2 targetPosition = new(target, GlobalPosition.Y);

        Tween tween = CreateTween();
        tween.SetTrans(Tween.TransitionType.Linear);
        tween.TweenProperty(this, "GlobalPosition", targetPosition, _transitionTime);

        _gameState = State.Transitioning;
        
        await ToSignal(tween, Tween.SignalName.Finished);

        _gameState = State.Jousting;
        _currentStage += direction;
        Event.Trigger(Route.TransitionedToStage, _currentStage);
    }

}
