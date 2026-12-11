using Godot;

namespace Jousting;

public partial class PlayerController : Node
{
    [Export] private int _playerIndex = 0;

    [ExportGroup("Node Paths")]
    [Export] private NodePath _jousterPath = "..";

    private Jouster _jouster = null;

    public override void _Ready()
    {
        _jouster = GetNode<Jouster>(_jousterPath);
        _jouster.KilledAnotherJouster += IncreaseKillCount;
    }

    public override void _PhysicsProcess(double delta)
    {
        _jouster.WishDirection = GetDirection(); // left/right
        _jouster.WishFlapping = IsFlapPressed(); // up pressed
    }

    public override void _Input(InputEvent @event)
    {
        if (IsInputEventEscape(@event) || IsInputEventStart(@event))
            Event.Trigger(Route.Game_Paused);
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
                Event.Trigger(Route.Player1_GotKill);
                break;
            case 2:
                Event.Trigger(Route.Player2_GotKill);
                break;
        }
    }

}
