using Godot;

namespace Jousting;

[GlobalClass]
public partial class GameConfig : Resource
{
    [Export] private bool ComputerPlayer1 = false;
    [Export] private bool ComputerPlayer2 = false;


}
