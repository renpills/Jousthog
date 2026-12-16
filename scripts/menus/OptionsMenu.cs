using System;
using Godot;
using Godot.Collections;

namespace Jousthog;

public partial class OptionsMenu : Control
{
    [Signal] public delegate void ClosedEventHandler();

    [ExportGroup("Node Paths")]
    [Export] private NodePath _settingsPath = "Settings";
    [Export] private NodePath _rebindsPath = "Rebinds";

    [ExportSubgroup("Settings")]
    [Export] private NodePath _resolutionScalePath = "Settings/ResolutionScale/HBoxContainer/OptionButton";
    [Export] private NodePath _soundVolumePath = "Settings/SoundVolume/Panel/Container/HSlider";
    [Export] private NodePath _musicVolumePath = "Settings/MusicVolume/Panel/Container/HSlider";
    [Export] private NodePath _rebindInputsPath = "Settings/RebindInputs";
    [Export] private NodePath _saveAndReturnPath = "Settings/SaveAndReturn";
    [Export] private NodePath _setToDefaultsPath = "Settings/SetToDefaults";

    [ExportSubgroup("Rebinds")]
    [Export] private NodePath _inputDevicePath = "Rebinds/InputDevice";
    [Export] private Array<NodePath> _rebindButtonPaths = [
        "Rebinds/Player1_Right/RebindButton",
        "Rebinds/Player1_Left/RebindButton",
        "Rebinds/Player1_Flap/RebindButton",
        "Rebinds/Player2_Right/RebindButton",
        "Rebinds/Player2_Left/RebindButton",
        "Rebinds/Player2_Flap/RebindButton",
    ];
    [Export] private NodePath _goBackPath = "Rebinds/GoBack";
    [Export] private NodePath _resetPath = "Rebinds/Reset";

    private Control _settings = null;
    private Control _rebinds = null;

    private OptionButton _resolutionScale = null;
    private HSlider _soundVolume = null;
    private HSlider _musicVolume = null;
    private Button _rebindInputs = null;
    private Button _saveAndReturn = null;
    private Button _setToDefaults = null;

    private OptionButton _inputDevice = null;
    private Array<RebindButton> _rebindButtons = [];
    private Button _goBack = null;
    private Button _reset = null;

    #region Initialization
    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;
        Visible = false;

        _settings = GetNode<Control>(_settingsPath);
        _settings.Visible = true;

        _rebinds = GetNode<Control>(_rebindsPath);
        _rebinds.Visible = false;

        _resolutionScale = GetNode<OptionButton>(_resolutionScalePath);
        _resolutionScale.Clear();
        foreach (string resolutionScale in ConfigSettings.ResolutionScales)
            _resolutionScale.AddItem(resolutionScale);
        _resolutionScale.Selected = ConfigSettings.ResolutionScale - 1;
        _resolutionScale.ItemSelected += (arg) => ConfigSettings.SetResolutionScale((int)arg + 1);
        
        _soundVolume = GetNode<HSlider>(_soundVolumePath);
        _soundVolume.MinValue = ConfigSettings.VolumeRange.X;
        _soundVolume.MaxValue = ConfigSettings.VolumeRange.Y;
        _soundVolume.Step = 1f;
        _soundVolume.Rounded = true;
        _soundVolume.Value = ConfigSettings.SoundVolume;
        _soundVolume.ValueChanged += (arg) => ConfigSettings.SetSoundVolume((int)arg);
        
        _musicVolume = GetNode<HSlider>(_musicVolumePath);
        _musicVolume.MinValue = ConfigSettings.VolumeRange.X;
        _musicVolume.MaxValue = ConfigSettings.VolumeRange.Y;
        _musicVolume.Step = 1f;
        _musicVolume.Rounded = true;
        _musicVolume.Value = ConfigSettings.MusicVolume;
        _musicVolume.ValueChanged += (arg) => ConfigSettings.SetMusicVolume((int)arg);
        
        _rebindInputs = GetNode<Button>(_rebindInputsPath);
        _rebindInputs.Pressed += OpenRebindsPage;
        
        _saveAndReturn = GetNode<Button>(_saveAndReturnPath);
        _saveAndReturn.Pressed += SaveAndReturn;
        
        _setToDefaults = GetNode<Button>(_setToDefaultsPath);
        _setToDefaults.Pressed += SetToDefaults;

        _inputDevice = GetNode<OptionButton>(_inputDevicePath);
        _inputDevice.Clear();
        foreach (string device in Enum.GetNames<InputDevice>())
            _inputDevice.AddItem(device);
        _inputDevice.Selected = 0;

        foreach (NodePath rebindButtonPath in _rebindButtonPaths)
            _rebindButtons.Add(GetNode<RebindButton>(rebindButtonPath));
        foreach (RebindButton rebindButton in _rebindButtons)
            rebindButton.UndoChanges();

        _goBack = GetNode<Button>(_goBackPath);
        _goBack.Pressed += CloseRebindsPage;

        _reset = GetNode<Button>(_resetPath);
        _reset.Pressed += ResetRebinds;
    }
    #endregion

    #region Visibility
    public void Open()
    {
        Visible = true;
        _saveAndReturn.GrabFocus();
    }
    #endregion

    #region Rebinds Page
    private void OpenRebindsPage()
    {
        _inputDevice.Selected = 1;
        foreach (var rebindButton in _rebindButtons)
            rebindButton.RefreshDevice();
            
        _settings.Visible = false;
        _rebinds.Visible = true;

        _goBack.GrabFocus();
    }

    private void CloseRebindsPage()
    {
        foreach (RebindButton rebindButton in _rebindButtons)
            rebindButton.PushChanges();
        
        _settings.Visible = true;
        _rebinds.Visible = false;
        _rebindInputs.GrabFocus();
    }
    #endregion

    #region Misc Buttons
    private void SaveAndReturn()
    {
        ConfigSettings.SaveToFile();
        Visible = false;

        EmitSignal(SignalName.Closed);
    }

    private void SetToDefaults()
    {
        _resolutionScale.Selected = ConfigSettings.DefaultResolutionScale;
        _soundVolume.Value = ConfigSettings.DefaultSoundVolume;
        _musicVolume.Value = ConfigSettings.DefaultMusicVolume;
        
        ConfigSettings.SetResolutionScale(ConfigSettings.DefaultResolutionScale);
        ConfigSettings.SetSoundVolume(ConfigSettings.DefaultSoundVolume);
        ConfigSettings.SetMusicVolume(ConfigSettings.DefaultMusicVolume);

        foreach (RebindButton rebindButton in _rebindButtons)
            rebindButton.SetToDefault();
    }

    private void ResetRebinds()
    {
        foreach (RebindButton rebindButton in _rebindButtons)
            rebindButton.UndoChanges();
    }
    #endregion

}
