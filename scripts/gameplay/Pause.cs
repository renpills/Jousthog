using Godot;

namespace Jousthog;

public partial class Pause : Node
{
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
}
