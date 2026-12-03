using Godot;

namespace Jousting;

public partial class PlayerController : Node
{
    [Export] private int _playerIndex = 0;

    [ExportGroup("Node Paths")]
    [Export] private NodePath _jousterPath = "..";

    private Jouster _jouster = null;

    public override void _Ready()
    {
        _jouster = GetNode<Jouster>(_jousterPath);
    }

    public override void _PhysicsProcess(double delta)
    {
        _jouster.WishDirection = GetDirection(); // left/right
        _jouster.WishFlapping = IsFlapPressed(); // up pressed
    }

    private int GetDirection()
    {
        string rightAction = $"player_{_playerIndex}_right";
        string leftAction = $"player_{_playerIndex}_left";
        return Mathf.RoundToInt(Input.GetAxis(leftAction, rightAction));
    }

    private bool IsFlapPressed()
    {
        string flapAction = $"player_{_playerIndex}_flap";
        return Input.IsActionPressed(flapAction);
    }

}
