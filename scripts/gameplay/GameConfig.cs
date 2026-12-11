using Godot;

namespace Jousting;

[GlobalClass]
public partial class GameConfig : Resource
{
    [Export] public bool HumanPlayer1 { get; set; } = true;
    [Export] public bool HumanPlayer2 { get; set; } = true;


}
