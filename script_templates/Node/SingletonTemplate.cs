using Godot;

public partial class _CLASS_ : Node
{
    public static _CLASS_ Singleton { get; private set; } = null;

    public override void _EnterTree()
    {
        if (Singleton != null)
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

    }

    public override void _ExitTree()
    {
        if (Singleton != this)
            return;
        
        Singleton = null;
    }

}