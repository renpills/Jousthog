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
        string leftAction = $"left_p{_playerIndex}";
        string rightAction = $"right_p{_playerIndex}";
        return Mathf.RoundToInt(Input.GetAxis(leftAction, rightAction));
    }

    private bool IsFlapPressed()
    {
        string flapAction = $"flap_p{_playerIndex}";
        return Input.IsActionPressed(flapAction);
    }

}
