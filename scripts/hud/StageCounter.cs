using Godot;

namespace Jousting;

public partial class StageCounter : Control
{
    [Export] private int _stagesOnEachSide = 2;
    [Export] private int _stepDistance = 16;

    [ExportGroup("Node Paths")]
    [Export] private NodePath _texturePath = "TextureRect";

    private TextureRect _texture = null;

    private Vector2 _origin = Vector2.Zero;

    public override void _EnterTree()
    {
        EventBus.Connect(EventName.Stage_Leave, Callable.From<int>(On_Stage_Leave));
        EventBus.Connect(EventName.Stage_Enter, Callable.From<int>(On_Stage_Enter));
    }

    public override void _Ready()
    {
        _texture = GetNode<TextureRect>(_texturePath);
        _origin = _texture.Position;
    }

    public override void _ExitTree()
    {
        EventBus.Disconnect(EventName.Stage_Leave, Callable.From<int>(On_Stage_Leave));
        EventBus.Disconnect(EventName.Stage_Enter, Callable.From<int>(On_Stage_Enter));
    }

    private void On_Stage_Leave(int position)
    {
        Visible = false;
    }

    private void On_Stage_Enter(int position)
    {
        if (Mathf.Abs(position) > _stagesOnEachSide)
            return;

        Visible = true;

        _texture.Position = new(_origin.X + (_stepDistance * position), _origin.Y);
    }
    
}
