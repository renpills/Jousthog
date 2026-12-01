using Godot;
using System;

public partial class PlayerController : Node
{
    [Export] private Jouster _jouster = null;
    [Export] private int _playerIndex = 0;

    public override void _PhysicsProcess(double delta)
    {
        _jouster.WishDirection = GetMovementInput();
        _jouster.WishFlapping = IsFlappingPressed();
    }

    private int GetMovementInput()
    {
        string leftAction = $"left_p{_playerIndex}";
        string rightAction = $"right_p{_playerIndex}";
        return Mathf.RoundToInt(Input.GetAxis(leftAction, rightAction));
    }

    private bool IsFlappingPressed()
    {
        string flapAction = $"flap_p{_playerIndex}";
        return Input.IsActionPressed(flapAction);
    }

}
