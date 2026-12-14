using Godot;

namespace Jousting;

public partial class NextStage : Control
{
    [ExportGroup("Node Paths")]
    [Export] private NodePath _arrowR1Path = "ArrowR1";
    [Export] private NodePath _arrowR2Path = "ArrowR2";
    [Export] private NodePath _arrowL1Path = "ArrowL1";
    [Export] private NodePath _arrowL2Path = "ArrowL2";

    private AnimatedSprite2D _arrowR1 = null;
    private AnimatedSprite2D _arrowR2 = null;
    private AnimatedSprite2D _arrowL1 = null;
    private AnimatedSprite2D _arrowL2 = null;

    private bool _visibilityBeforePause = false;

    public override void _EnterTree()
    {
        EventBus.Connect(EventName.Player1_Died, Callable.From(On_Player1_Died));
        EventBus.Connect(EventName.Player2_Died, Callable.From(On_Player2_Died));
        EventBus.Connect(EventName.Players_Died, Callable.From(On_Players_Died));
        EventBus.Connect(EventName.Stage_Leave, Callable.From<int>(On_Stage_Leave));
        EventBus.Connect(EventName.Game_Paused, Callable.From(On_Game_Paused));
        EventBus.Connect(EventName.Game_Resumed, Callable.From(On_Game_Resumed));
    }

    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;
        Visible = false;

        _arrowR1 = GetNode<AnimatedSprite2D>(_arrowR1Path);
        _arrowR2 = GetNode<AnimatedSprite2D>(_arrowR2Path);
        _arrowL1 = GetNode<AnimatedSprite2D>(_arrowL1Path);
        _arrowL2 = GetNode<AnimatedSprite2D>(_arrowL2Path);

        SetVisibilityRight(false);
        StopAnimationRight();
        
        SetVisibilityLeft(false);
        StopAnimationLeft();
    }

    public override void _ExitTree()
    {
        EventBus.Disconnect(EventName.Player1_Died, Callable.From(On_Player1_Died));
        EventBus.Disconnect(EventName.Player2_Died, Callable.From(On_Player2_Died));
        EventBus.Disconnect(EventName.Players_Died, Callable.From(On_Players_Died));
        EventBus.Disconnect(EventName.Stage_Leave, Callable.From<int>(On_Stage_Leave));
        EventBus.Disconnect(EventName.Game_Paused, Callable.From(On_Game_Paused));
        EventBus.Disconnect(EventName.Game_Resumed, Callable.From(On_Game_Resumed));
    }

    private void On_Player1_Died()
    {
        Visible = true;
        
        SetVisibilityRight(false);
        StopAnimationRight();

        SetVisibilityLeft(true);
        PlayAnimationLeft();
    }

    private void On_Player2_Died()
    {
        Visible = true;

        SetVisibilityRight(true);
        PlayAnimationRight();

        SetVisibilityLeft(false);
        StopAnimationLeft();
    }

    private void On_Players_Died()
    {
        On_Stage_Leave(0);
    }

    private void On_Stage_Leave(int stage)
    {
        Visible = false;

        SetVisibilityRight(false);
        StopAnimationRight();

        SetVisibilityLeft(false);
        StopAnimationLeft();
    }

    private void On_Game_Paused()
    {
        _visibilityBeforePause = Visible;
        Visible = false;
    }

    private void On_Game_Resumed()
    {
        Visible = _visibilityBeforePause;
    }

    private void SetVisibilityRight(bool visible)
    {
        _arrowR1.Visible = visible;
        _arrowR2.Visible = visible;
    }

    private void PlayAnimationRight()
    {
        _arrowR1.Play();
        _arrowR2.PlayBackwards();
    }

    private void StopAnimationRight()
    {
        _arrowR1.Stop();
        _arrowR2.Stop();
    }

    private void SetVisibilityLeft(bool visible)
    {
        _arrowL1.Visible = visible;
        _arrowL2.Visible = visible;
    }

    private void PlayAnimationLeft()
    {
        _arrowL1.Play();
        _arrowL2.PlayBackwards();
    }

    private void StopAnimationLeft()
    {
        _arrowL1.Stop();
        _arrowL2.Stop();
    }

}
