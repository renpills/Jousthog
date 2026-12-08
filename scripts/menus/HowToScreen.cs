using Godot;

namespace Jousting;

public partial class HowToScreen : Control
{
    [Signal] public delegate void ClosedEventHandler();

    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;
        Visible = false;
    }

}
