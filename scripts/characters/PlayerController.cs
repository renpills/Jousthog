using Godot;

namespace Jousthog;

public partial class PlayerController : Node
{
    [Export] private int _playerIndex = 0;

    [ExportGroup("Node paths")]
    [Export] private NodePath _jousterPath = "..";

    private Jouster _jouster = null;

    private const float _runbackDuration = 0.5f;
    private float _runbackTimer = 0f;
    private const int _runbackThreshold = 4;
    private int _runbackCounter = 0;
    private bool _runbackPressed = false;

    public override void _Ready()
    {
        _jouster = GetNode<Jouster>(_jousterPath);
        _jouster.KilledAnotherJouster += IncreaseKillCount;

        _jouster.AddToGroup("Players");
    }

    public override void _PhysicsProcess(double delta)
    {
        _jouster.WishDirection = GetDirection(); // left/right
        _jouster.WishFlapping = IsFlapPressed(); // up pressed

        if (_jouster.AtPodium) HandleRunbackInput((float)delta);
    }

    public override void _Input(InputEvent @event)
    {
        if (IsInputEventEscape(@event) || IsInputEventStart(@event))
            EventBus.Trigger(EventName.Game_Paused);
    }

    private static bool IsInputEventEscape(InputEvent evt)
    {
        return evt is InputEventKey escape
            && escape.IsPressed()
            && !escape.IsEcho()
            && escape.Keycode == Key.Escape;
    }

    private static bool IsInputEventStart(InputEvent evt)
    {
        return evt is InputEventJoypadButton start
            && start.IsPressed()
            && !start.IsEcho()
            && start.ButtonIndex == JoyButton.Start;
    }

    private int GetDirection()
    {
        string rightAction = $"player_{_playerIndex}_right";
        string leftAction = $"player_{_playerIndex}_left";
        return Mathf.RoundToInt(Input.GetAxis(leftAction, rightAction));
    }

    private bool IsFlapPressed()
    {
        string flapAction = $"player_{_playerIndex}_flap";
        return Input.IsActionPressed(flapAction);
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

    private void HandleRunbackInput(float delta)
    {
        if (!_jouster.AtPodium || !_jouster.IsEnabled)
            return;

        if (_runbackTimer > 0f)
            _runbackTimer -= delta;
        else if (_runbackCounter != 0)
            _runbackCounter = 0;

        string flapAction = $"player_{_playerIndex}_flap";
        if (Input.IsActionJustReleased(flapAction))
        {
            GD.Print($"Runback incremented ({_runbackCounter})");
            _runbackCounter += 1;
            _runbackTimer = _runbackDuration;
        }
        
        if (_runbackCounter >= _runbackThreshold)
        {
            GetTree().Paused = false;
            GetTree().ChangeSceneToFile("uid://bev31b44jfrni");
        }
    }

}
