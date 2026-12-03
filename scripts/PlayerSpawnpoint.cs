using Godot;

namespace Jousting;

[GlobalClass, Tool]
public partial class PlayerSpawnpoint : Node2D
{
    private int _player = 1;
    [Export] private int Player
    {
        get => _player;
        set
        {
            value = Mathf.Clamp(value, 1, 2);
            _player = value;
            if (_sprite != null)
            {
                _sprite.Texture = value == 1 ? GetYellowTexture() : GetCyanTexture();
                _sprite.FlipH = value == 2;
            }
        }
    }
    
    private Sprite2D _sprite = null;

    private static Texture2D GetYellowTexture() => GD.Load<Texture2D>("uid://24s421sfg3ho");
    private static Texture2D GetCyanTexture() => GD.Load<Texture2D>("uid://b72ejlvykh7rf");

    public override void _EnterTree()
    {
        if (!Engine.IsEditorHint())
            return;

        if (_sprite == null)
        {
            _sprite = new Sprite2D();
            AddChild(_sprite, @internal: InternalMode.Disabled);
        }

        _sprite.Texture = _player == 1 ? GetYellowTexture() : GetCyanTexture();
        _sprite.FlipH = _player == 2;
        _sprite.Hframes = 7;
    }

    public override void _ExitTree()
    {
        _sprite?.QueueFree();
        _sprite = null;
    }

}
