using System;
using Godot;

namespace Jousting;

[GlobalClass]
public partial class RebindButton : Button
{
    [Export] private string _inputAction = "";

    private InputEvent[] _inputEvents = new InputEvent[Enum.GetValues<InputDevice>().Length];

    private int _listeningIndex = -1;

    [ExportGroup("Node Paths")]
    [Export] private NodePath _devicePath = "../../InputDevice";

    private OptionButton _device = null;
    private int _selectedDevice = 0;

    #region Settings
    public void PushChanges()
    {
        ConfigSettings.SetInputEvents(_inputAction, _inputEvents);
        StopListening();
    }

    public void UndoChanges()
    {
        _inputEvents = ConfigSettings.GetInputEvents(_inputAction);
        StopListening();
    }

    public void SetToDefault()
    {
        _inputEvents = ConfigSettings.GetDefaultInputEvents(_inputAction);
        StopListening();
    }
    #endregion

    #region Lifecycle
    public override void _Ready()
    {
        _device = GetNode<OptionButton>(_devicePath);
        _device.ItemSelected += DeviceChanged;

        Pressed += StartListening;
        GuiInput += EraseInputEvent;

        StopListening();
    }

    public override void _Input(InputEvent @event)
    {
        if (!IsListening())
            return;
        
        if (IsEscapePressed(@event) || IsStartPressed(@event))
        {
            StopListening();
            AcceptEvent();
            return;
        }

        InputEvent inputEvent;
        if (_selectedDevice == 0)
            inputEvent = CaptureKeyboard(@event);
        else
            inputEvent = CaptureGamepad(@event);
        
        if (inputEvent == null)
            return;
        
        _inputEvents[_selectedDevice] = inputEvent;
        StopListening();
        AcceptEvent();
    }
    #endregion

    #region Updating
    public void RefreshDevice()
    {
        DeviceChanged(_device.Selected);
    }

    private void DeviceChanged(long selected)
    {
        _selectedDevice = (int)selected;
        UpdateButtonText();
    }

    private void UpdateButtonText()
    {
        Text = InputSerializer.Format(_inputEvents[_selectedDevice]);
    }
    #endregion

    #region Listening
    private bool IsListening() => _listeningIndex >= 0;

    private void StartListening()
    {
        if (IsListening())
            return;
        
        _listeningIndex = _selectedDevice;
        SetProcessInput(true);
        Text = "Press input...";
    }

    private void StopListening()
    {
        _listeningIndex = -1;
        SetProcessInput(false);
        UpdateButtonText();
    }
    #endregion

    #region Capturing
    private void EraseInputEvent(InputEvent evt)
    {
        if (IsListening())
            return;

        if (IsMiddleMousePressed(evt))
        {
            _inputEvents[_selectedDevice] = null;
            UpdateButtonText();
            AcceptEvent();
        }
    }

    private static InputEvent CaptureKeyboard(InputEvent evt)
    {
        return evt switch
        {
            InputEventKey k when k.Pressed && !k.Echo => new InputEventKey
            {
                Device = -1,
                PhysicalKeycode = k.PhysicalKeycode != Key.None ? k.PhysicalKeycode : k.Keycode,
                Pressed = true,
            },
            InputEventMouseButton m when m.Pressed => new InputEventMouseButton
            {
                Device = -1,
                ButtonIndex = m.ButtonIndex,
                Pressed = true,
            },
            _ => null
        };
    }

    private static InputEvent CaptureGamepad(InputEvent evt)
    {
        return evt switch
        {
            InputEventJoypadButton jb when jb.Pressed => new InputEventJoypadButton
            {
                Device = evt.Device,
                ButtonIndex = jb.ButtonIndex,
                Pressed = true,
            },
            InputEventJoypadMotion jm when Mathf.Abs(jm.AxisValue) > 0.5f => new InputEventJoypadMotion
            {
                Device = evt.Device,
                Axis = jm.Axis,
                AxisValue = Mathf.Sign(jm.AxisValue),
            },
            _ => null
        };
    }
    #endregion

    #region Misc Input
    private static bool IsEscapePressed(InputEvent evt)
    {
        return evt is InputEventKey { Keycode: Key.Escape, Pressed: true, Echo: false };
    }

    private static bool IsStartPressed(InputEvent evt)
    {
        return evt is InputEventJoypadButton { ButtonIndex: JoyButton.Start, Pressed: true };
    }

    private static bool IsMiddleMousePressed(InputEvent evt)
    {
        return evt is InputEventMouseButton { ButtonIndex: MouseButton.Middle, Pressed: true };
    }
    #endregion

}
