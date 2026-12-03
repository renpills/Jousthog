using Godot;

namespace Jousting;

public partial class Gameplay : Node
{
    [Export] private GameConfig _config = null;

    public override void _EnterTree()
    {
        // Create new config if null
        _config ??= new();
    }

    public override void _ExitTree()
    {
        
    }
    
}
