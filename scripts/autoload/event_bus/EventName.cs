namespace Jousting;

/// <summary>
/// 
/// </summary>
public enum EventName
{
    Game_Started,       // Emitted when the countdown timer has elapsed
    Game_Paused,        // Emitted when a player pauses the game
    Game_Resumed,       // Emitted when a player resumes the game

    Players_Died,       // Emitted when both players have been killed
    Player1_Died,       // Emitted when player 1 has been killed
    Player2_Died,       // Emitted when player 2 has been killed
    Player1_GotKill,    // Emitted when player 1 got a kill
    Player2_GotKill,    // Emitted when player 2 got a kill

    Stage_Leave,  // Emitted when the camera starts moving to the next stage
    Stage_Enter,  // Emitted after the camera finished moving to the next stage

}
