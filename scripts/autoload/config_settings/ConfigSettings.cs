using System;
using System.Collections.Generic;
using Godot;

namespace Jousting;

public partial class ConfigSettings : Node
{
    public static ConfigSettings Singleton { get; private set; } = null;

    // Resolution settings
    public const int DefaultResolutionScale = 3;
    public static int ResolutionScale { get; private set; } = DefaultResolutionScale;
    public static readonly Vector2I BaseResolution = new(256, 192);
    public static readonly string[] ResolutionScales = ["1x", "2x", "3x", "4x", "5x", "6x"];

    // Volume settings
    public const int DefaultSoundVolume = 10;
    public const int DefaultMusicVolume = 10;
    public static int SoundVolume { get; private set; } = DefaultSoundVolume;
    public static int MusicVolume { get; private set; } = DefaultMusicVolume;
    public static readonly Vector2 VolumeRange = new(0, 10);

    // Bind settings
    private static readonly Dictionary<string, InputEvent[]> _controls = [];
    private static readonly Dictionary<string, InputEvent[]> _defaults = [];

    private static readonly string[] _InputActions = [
        "player_1_right",
        "player_1_left",
        "player_1_flap",
        "player_2_right",
        "player_2_left",
        "player_2_flap",
    ];

    // Configuration file
    private const string _FilePath = "user://settings.cfg";
    private const string _SettingsKey = "settings";
    private const string _ControlsKey = "controls";
    private const string _ResolutionScaleKey = "resolution_scale";
    private const string _SoundVolumeKey = "sound_volume";
    private const string _MusicVolumeKey = "music_volume";

    #region Setters
    public static void SetResolutionScale(int value)
    {
        if (value < 1 || value > ResolutionScales.Length)
        {
            GD.PushError($"Issue setting resolution scale, value must be between 1 and {ResolutionScales.Length} inclusive.");
            return;
        }

        ResolutionScale = value;

        if (!Engine.IsEmbeddedInEditor())
            DisplayServer.WindowSetSize(BaseResolution * ResolutionScale);
    }

    public static void SetSoundVolume(int value)
    {
        if (value < VolumeRange.X || value > VolumeRange.Y)
        {
            GD.PushError($"Issue setting sound volume, value must be between {VolumeRange.X} and {VolumeRange.Y} inclusive.");
            return;
        }

        SoundVolume = value;
        SetAudioBusVolume("Sound", SoundVolume);

    }

    public static void SetMusicVolume(int value)
    {
        if (value < VolumeRange.X || value > VolumeRange.Y)
        {
            GD.PushError($"Issue setting music volume, value must be between {VolumeRange.X} and {VolumeRange.Y} inclusive.");
            return;
        }

        MusicVolume = value;
        SetAudioBusVolume("Music", MusicVolume);
    }

    public static void SetInputEvents(string action, InputEvent[] inputEvents)
    {
        if (!InputMap.HasAction(action))
        {
            GD.PushError($"Issue binding inputs to '{action}', the input action does not exist.");
            return;
        }

        if (inputEvents == null || inputEvents.Length != Enum.GetValues<InputDevice>().Length)
        {
            GD.PushError($"Issue binding inputs to '{action}', the array of input events is invalid.");
            return;
        }

        _controls[action] = inputEvents.Clone() as InputEvent[];
        ActionApplyEvents(action);

    }
    #endregion

    #region Getters
    public static InputEvent[] GetDefaultInputEvents(string action)
    {
        return _defaults.TryGetValue(action, out var inputEvents)
            ? inputEvents.Clone() as InputEvent[]
            : new InputEvent[Enum.GetValues<InputDevice>().Length];
    }

    public static InputEvent[] GetInputEvents(string action)
    {
        return _controls.TryGetValue(action, out var inputEvents)
            ? inputEvents.Clone() as InputEvent[]
            : new InputEvent[Enum.GetValues<InputDevice>().Length];
    }

    #endregion

    #region Save/Load
    public static void LoadFromFile()
    {
        ConfigFile file = new();

        Error error = file.Load(_FilePath);
        if (error != Error.Ok && error != Error.FileNotFound)
            GD.PrintErr($"Failed to load settings file from '{_FilePath}'. ({error})");
        
        SetResolutionScale(file.GetValue(_SettingsKey, _ResolutionScaleKey, DefaultResolutionScale).AsInt32());
        SetSoundVolume(file.GetValue(_SettingsKey, _SoundVolumeKey, DefaultSoundVolume).AsInt32());
        SetMusicVolume(file.GetValue(_SettingsKey, _MusicVolumeKey, DefaultMusicVolume).AsInt32());

        int deviceCount = Enum.GetValues<InputDevice>().Length;
        foreach (string action in _InputActions)
        {
            if (!_controls.TryGetValue(action, out InputEvent[] inputEvents))
                continue;

            if (!file.HasSectionKey(_ControlsKey, action))
                continue;

            string[] inputStrings = file.GetValue(_ControlsKey, action).AsString().Split(",");
            for (int i = 0; i < deviceCount; i++)
            {
                string inputString = i < inputStrings.Length ? inputStrings[i].Trim() : "";
                if (!InputSerializer.TryParse(inputString, out var inputEvent) || DeviceOf(inputEvent) != (InputDevice)i)
                {
                    inputEvent = null;
                    if (!string.IsNullOrWhiteSpace(inputString))
                        GD.PrintErr($"Cannot parse the saved bind '{inputString}' for input action '{action}'.");
                }

                inputEvents[i] = inputEvent;
            }

            ActionApplyEvents(action);
        }
    }

    public static void SaveToFile()
    {
        ConfigFile file = new();

        file.SetValue(_SettingsKey, _ResolutionScaleKey, ResolutionScale);
        file.SetValue(_SettingsKey, _SoundVolumeKey, SoundVolume);
        file.SetValue(_SettingsKey, _MusicVolumeKey, MusicVolume);

        foreach (string action in _InputActions)
        {
            if (!_controls.TryGetValue(action, out InputEvent[] inputEvents))
                continue;


            int deviceCount = Enum.GetValues<InputDevice>().Length;
            string[] parsedInputs = new string[deviceCount];
            for (int i = 0; i < deviceCount; i++)
                parsedInputs[i] = InputSerializer.Parse(inputEvents[i]);

            file.SetValue(_ControlsKey, action, string.Join(",", parsedInputs));
        }

        Error error = file.Save(_FilePath);
        if (error != Error.Ok)
            GD.PushError($"Failed to save settings file to '{_FilePath}'. ({error})");
    }
    #endregion

    #region Lifecycle
    public override void _EnterTree()
    {
        if (Singleton != null && IsInstanceValid(Singleton))
        {
            QueueFree();
            return;
        }

        Singleton = this;
        ProcessMode = ProcessModeEnum.Always;
    }

    public override void _Ready()
    {
        if (Singleton != this)
            return;
        
        ActionGetEvents();

        LoadFromFile();
        SaveToFile();
    }

    public override void _ExitTree()
    {
        if (Singleton != this && IsInstanceValid(Singleton))
            return;
        
        Singleton = null;
    }
    #endregion

    #region Helpers
    private static void ActionGetEvents()
    {
        int deviceCount = Enum.GetValues<InputDevice>().Length;
        foreach (string action in _InputActions)
        {
            if (!InputMap.HasAction(action))
            {
                GD.PushError($"Error setting default bind for '{action}', the input action does not exist.");
                continue;
            }

            InputEvent[] inputEvents = new InputEvent[deviceCount];
            foreach (InputEvent evt in InputMap.ActionGetEvents(action))
            {
                int index = (int)DeviceOf(evt);
                if (inputEvents[index] != null)
                    continue;
                
                inputEvents[index] = evt;
            }

            _defaults[action] = inputEvents;
            _controls[action] = inputEvents.Clone() as InputEvent[];
        }
    }

    private static void ActionApplyEvents(string action)
    {
        InputMap.ActionEraseEvents(action);
            foreach (InputEvent inputEvent in _controls[action])
                if (inputEvent != null)
                    InputMap.ActionAddEvent(action, inputEvent);
    }

    private static void SetAudioBusVolume(string bus, int volume)
    {
        AudioServer.SetBusVolumeLinear(
            AudioServer.GetBusIndex(bus),
            Mathf.Clamp(volume / VolumeRange.Y, 0f, 1f)
        );
    }
    public static InputDevice DeviceOf(InputEvent evt)
    {
        return evt is InputEventJoypadButton or InputEventJoypadMotion
            ? InputDevice.Gamepad : InputDevice.Keyboard;
    }
    #endregion
}
