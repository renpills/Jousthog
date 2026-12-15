using Godot;

namespace Jousthog;

public static class InputSerializer
{
    #region Format
    public static string Format(InputEvent evt)
    {
        if (evt == null) return "Unbound";

        return evt switch
        {
            InputEventKey key => key.AsTextPhysicalKeycode(),
            InputEventMouseButton mbutton => FormatMouseButton(mbutton.ButtonIndex),
            InputEventJoypadButton jbutton => FormatJoyButton(jbutton.ButtonIndex),
            InputEventJoypadMotion jmotion => FormatJoyAxis(jmotion.Axis, jmotion.AxisValue),
            _ => evt.AsText()
        };
    }

    public static string FormatMouseButton(MouseButton button)
    {
        return button switch
        {
            MouseButton.Left => "Mouse left",
            MouseButton.Right => "Mouse right",
            MouseButton.Middle => "Mouse middle",
            MouseButton.WheelUp => "Mouse wheel up",
            MouseButton.WheelDown => "Mouse wheel down",
            MouseButton.WheelLeft => "Mouse wheel left",
            MouseButton.WheelRight => "Mouse wheel right",
            MouseButton.Xbutton1 => "Mouse 4",
            MouseButton.Xbutton2 => "Mouse 5",
            _ => $"Mouse button {(int)button}"
        };
    }

    public static string FormatJoyButton(JoyButton button)
    {
        return button switch
        {
            JoyButton.A => "A",
            JoyButton.B => "B",
            JoyButton.X => "X",
            JoyButton.Y => "Y",
            JoyButton.LeftShoulder => "Left bumper",
            JoyButton.RightShoulder => "Right bumper",
            JoyButton.LeftStick => "Left stick click",
            JoyButton.RightStick => "Right stick click",
            JoyButton.Back => "Back",
            JoyButton.Start => "Start",
            JoyButton.Guide => "Guide",
            JoyButton.DpadUp => "Dpad up",
            JoyButton.DpadDown => "Dpad down",
            JoyButton.DpadLeft => "Dpad left",
            JoyButton.DpadRight => "Dpad right",
            JoyButton.Paddle1 => "Paddle 1",
            JoyButton.Paddle2 => "Paddle 2",
            JoyButton.Paddle3 => "Paddle 3",
            JoyButton.Paddle4 => "Paddle 4",
            JoyButton.Misc1 => "Misc 1",
            JoyButton.Misc2 => "Misc 2",
            JoyButton.Misc3 => "Misc 3",
            JoyButton.Misc4 => "Misc 4",
            JoyButton.Misc5 => "Misc 5",
            JoyButton.Misc6 => "Misc 6",
            JoyButton.Touchpad => "Touchpad",
            _ => $"Gamepad button {(int)button}"
        };
    }

    public static string FormatJoyAxis(JoyAxis axis, float value)
    {
        bool isPositive = value > 0f;
        return axis switch
        {
            JoyAxis.LeftX => isPositive ? "Left stick right" : "Left stick left",
            JoyAxis.LeftY => isPositive ? "Left stick down" : "Left stick up",
            JoyAxis.RightX => isPositive ? "Right stick right" : "Right stick left",
            JoyAxis.RightY => isPositive ? "Right stick down" : "Right stick up",
            JoyAxis.TriggerLeft => "Left trigger",
            JoyAxis.TriggerRight => "Right trigger",
            _ => $"Joypad axis {(int)axis} {(isPositive ? "+" : "-")}"
        };
    }
    #endregion

    #region Parse
    public static string Parse(InputEvent evt)
    {
        return evt switch
        {
            InputEventKey key => key.AsTextPhysicalKeycode().ToLower().Trim(),
            InputEventMouseButton mbutton => ParseMouseButton(mbutton.ButtonIndex),
            InputEventJoypadButton jbutton => ParseJoyButton(jbutton.ButtonIndex, evt.Device),
            InputEventJoypadMotion jmotion => ParseJoyAxis(jmotion.Axis, jmotion.AxisValue, evt.Device),
            _ => null
        };
    }

    private static string ParseMouseButton(MouseButton button)
    {
        return button switch
        {
            MouseButton.Left => "mouse_left",
            MouseButton.Right => "mouse_right",
            MouseButton.Middle => "mouse_middle",
            MouseButton.WheelUp => "mouse_wheelup",
            MouseButton.WheelDown => "mouse_wheeldown",
            MouseButton.WheelLeft => "mouse_wheelleft",
            MouseButton.WheelRight => "mouse_wheelright",
            MouseButton.Xbutton1 => "mouse_4",
            MouseButton.Xbutton2 => "mouse_5",
            _ => "input_invalid"
        };
    }

    private static string ParseJoyButton(JoyButton button, int device)
    {
        return (device > -1 ? $"{device}/" : "") + button switch
        {
            JoyButton.A => "gamepad_a",
            JoyButton.B => "gamepad_b",
            JoyButton.X => "gamepad_x",
            JoyButton.Y => "gamepad_y",
            JoyButton.LeftShoulder => "gamepad_lb",
            JoyButton.RightShoulder => "gamepad_rb",
            JoyButton.LeftStick => "gamepad_lstickpress",
            JoyButton.RightStick => "gamepad_rstickpress",
            JoyButton.Back => "gamepad_back",
            JoyButton.Start => "gamepad_start",
            JoyButton.Guide => "gamepad_guide",
            JoyButton.DpadUp => "gamepad_dpadup",
            JoyButton.DpadDown => "gamepad_dpaddown",
            JoyButton.DpadLeft => "gamepad_dpadleft",
            JoyButton.DpadRight => "gamepad_dpadright",
            JoyButton.Paddle1 => "gamepad_paddle1",
            JoyButton.Paddle2 => "gamepad_paddle2",
            JoyButton.Paddle3 => "gamepad_paddle3",
            JoyButton.Paddle4 => "gamepad_paddle4",
            JoyButton.Misc1 => "gamepad_misc1",
            JoyButton.Misc2 => "gamepad_misc2",
            JoyButton.Misc3 => "gamepad_misc3",
            JoyButton.Misc4 => "gamepad_misc4",
            JoyButton.Misc5 => "gamepad_misc5",
            JoyButton.Misc6 => "gamepad_misc6",
            JoyButton.Touchpad => "gamepad_touchpad",
            _ => $"input_invalid"
        };
    }

    private static string ParseJoyAxis(JoyAxis axis, float value, int device)
    {
        bool isPositive = value > 0f;
        return (device > -1 ? $"{device}/" : "") + axis switch
        {
            JoyAxis.LeftX => isPositive ? "gamepad_lstickright" : "gamepad_lstickleft",
            JoyAxis.LeftY => isPositive ? "gamepad_lstickdown" : "gamepad_lstickup",
            JoyAxis.RightX => isPositive ? "gamepad_rstickright" : "gamepad_rstickleft",
            JoyAxis.RightY => isPositive ? "gamepad_rstickdown" : "gamepad_rstickup",
            JoyAxis.TriggerLeft => "gamepad_lt",
            JoyAxis.TriggerRight => "gamepad_rt",
            _ => $"input_invalid"
        };
    }
    #endregion

    #region Try parse
    public static bool TryParse(string input, out InputEvent evt)
    {
        evt = null;
        if (string.IsNullOrWhiteSpace(input))
            return false;

        string normalized = input.Trim();

        if (TryParseJoyAxis(normalized, out JoyAxis joyAxis, out float joyAxisValue, out int joyMotionDevice))
        {
            evt = new InputEventJoypadMotion
            {
                Device = joyMotionDevice,
                Axis = joyAxis,
                AxisValue = joyAxisValue
            };
            return true;
        }

        if (TryParseJoyButton(normalized, out JoyButton joyButton, out int joyButtonDevice))
        {
            evt = new InputEventJoypadButton
            {
                Device = joyButtonDevice,
                ButtonIndex = joyButton,
                Pressed = true
            };
            return true;
        }

        if (TryParseMouseButton(normalized, out MouseButton mouseButton))
        {
            evt = new InputEventMouseButton
            {
                Device = -1,
                ButtonIndex = mouseButton,
                Pressed = true
            };
            return true;
        }

        Key key = OS.FindKeycodeFromString(normalized.ToLower());
        if (key != Key.None)
        {
            evt = new InputEventKey
            {
                Device = -1,
                PhysicalKeycode = key,
                Pressed = true
            };
            return true;
        }

        return false;
    }

    private static bool TryParseJoyAxis(string input, out JoyAxis axis, out float value, out int device)
    {
        string[] split = input.Split('/');
        device = -1;
        if (split.Length == 2)
        {
            input = split[1];
            if (!int.TryParse(split[0], out device))
                device = -1;
        }

        switch (input.ToLower())
        {
            case "gamepad_lstickright": axis = JoyAxis.LeftX; value = 1f; break;
            case "gamepad_lstickleft": axis = JoyAxis.LeftX; value = -1f; break;
            case "gamepad_lstickdown": axis = JoyAxis.LeftY; value = 1f; break;
            case "gamepad_lstickup": axis = JoyAxis.LeftY; value = -1f; break;
            case "gamepad_rstickright": axis = JoyAxis.RightX; value = 1f; break;
            case "gamepad_rstickleft": axis = JoyAxis.RightX; value = -1f; break;
            case "gamepad_rstickdown": axis = JoyAxis.RightY; value = 1f; break;
            case "gamepad_rstickup": axis = JoyAxis.RightY; value = -1f; break;
            case "gamepad_lt": axis = JoyAxis.TriggerLeft; value = 1f; break;
            case "gamepad_rt": axis = JoyAxis.TriggerRight; value = 1f; break;
            default: axis = JoyAxis.Invalid; value = 0f; return false;
        }

        return true;
    }

    private static bool TryParseJoyButton(string input, out JoyButton button, out int device)
    {
        string[] split = input.Split('/');
        device = -1;
        if (split.Length == 2)
        {
            input = split[1];
            if (!int.TryParse(split[0], out device))
                device = -1;
        }

        switch (input.ToLower())
        {
            case "gamepad_a": button = JoyButton.A; break;
            case "gamepad_b": button = JoyButton.B; break;
            case "gamepad_x": button = JoyButton.X; break;
            case "gamepad_y": button = JoyButton.Y; break;
            case "gamepad_lb": button = JoyButton.LeftShoulder; break;
            case "gamepad_rb": button = JoyButton.RightShoulder; break;
            case "gamepad_lstickpress": button = JoyButton.LeftStick; break;
            case "gamepad_rstickpress": button = JoyButton.RightStick; break;
            case "gamepad_back": button = JoyButton.Back; break;
            case "gamepad_start": button = JoyButton.Start; break;
            case "gamepad_guide": button = JoyButton.Guide; break;
            case "gamepad_dpadup": button = JoyButton.DpadUp; break;
            case "gamepad_dpaddown": button = JoyButton.DpadDown; break;
            case "gamepad_dpadleft": button = JoyButton.DpadLeft; break;
            case "gamepad_dpadright": button = JoyButton.DpadRight; break;
            case "gamepad_paddle1": button = JoyButton.Paddle1; break;
            case "gamepad_paddle2": button = JoyButton.Paddle2; break;
            case "gamepad_paddle3": button = JoyButton.Paddle3; break;
            case "gamepad_paddle4": button = JoyButton.Paddle4; break;
            case "gamepad_misc1": button = JoyButton.Misc1; break;
            case "gamepad_misc2": button = JoyButton.Misc2; break;
            case "gamepad_misc3": button = JoyButton.Misc3; break;
            case "gamepad_misc4": button = JoyButton.Misc4; break;
            case "gamepad_misc5": button = JoyButton.Misc5; break;
            case "gamepad_misc6": button = JoyButton.Misc6; break;
            case "gamepad_touchpad": button = JoyButton.Touchpad; break;
            default: button = JoyButton.Invalid; return false;
        }

        return true;
    }

    private static bool TryParseMouseButton(string input, out MouseButton button)
    {
        switch (input.ToLower())
        {
            case "mouse_left": button = MouseButton.Left; return true;
            case "mouse_right": button = MouseButton.Right; return true;
            case "mouse_middle": button = MouseButton.Middle; return true;
            case "mouse_wheelup": button = MouseButton.WheelUp; return true;
            case "mouse_wheeldown": button = MouseButton.WheelDown; return true;
            case "mouse_wheelleft": button = MouseButton.WheelLeft; return true;
            case "mouse_wheelright": button = MouseButton.WheelRight; return true;
            case "mouse_4": button = MouseButton.Xbutton1; return true;
            case "mouse_5": button = MouseButton.Xbutton2; return true;
            default: button = MouseButton.None; return false;
        }
    }
    #endregion

}