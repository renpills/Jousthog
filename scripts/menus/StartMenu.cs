using Godot;

namespace Jousting;

public partial class StartMenu : Control
{
    [Signal] public delegate void ClosedEventHandler();

    [ExportGroup("Node Paths")]
    [Export] private NodePath _playerVsPlayerPath = "VBoxContainer/PlayerVsPlayer";
    [Export] private NodePath _playerVsCpuPath = "VBoxContainer/PlayerVsCpu";
    [Export] private NodePath _cpuVsPlayerPath = "VBoxContainer/CpuVsPlayer";
    [Export] private NodePath _cpuVsCpuPath = "VBoxContainer/CpuVsCpu";
    [Export] private NodePath _goBackPath = "VBoxContainer/GoBack";

    private Button _playerVsPlayer = null;
    private Button _playerVsCpu = null;
    private Button _cpuVsPlayer = null;
    private Button _cpuVsCpu = null;
    private Button _goBack = null;

    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;
        Visible = false;

        _playerVsPlayer = GetNode<Button>(_playerVsPlayerPath);
        _playerVsCpu = GetNode<Button>(_playerVsCpuPath);
        _cpuVsPlayer = GetNode<Button>(_cpuVsPlayerPath);
        _cpuVsCpu = GetNode<Button>(_cpuVsCpuPath);
        _goBack = GetNode<Button>(_goBackPath);

        _playerVsPlayer.Pressed += PressedPlayerVsPlayer;
        _playerVsCpu.Pressed += PressedPlayerVsCpu;
        _cpuVsPlayer.Pressed += PressedCpuVsPlayer;
        _cpuVsCpu.Pressed += PressedCpuVsCpu;
        _goBack.Pressed += PressedGoBack;
    }

    private void PressedPlayerVsPlayer()
    {
        
        ChangeToGameplayScene();
    }

    private void PressedPlayerVsCpu()
    {
        
        ChangeToGameplayScene();
    }

    private void PressedCpuVsPlayer()
    {
        
        ChangeToGameplayScene();
    }

    private void PressedCpuVsCpu()
    {
        
        ChangeToGameplayScene();
    }

    private void PressedGoBack()
    {
        Visible = false;
        EmitSignal(SignalName.Closed);
    }

    private void ChangeToGameplayScene()
    {
        GetTree().ChangeSceneToFile("uid://bev31b44jfrni");
    }
}
