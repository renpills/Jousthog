namespace Jousting;

public enum Route
{
    Game_Started,       // Emitted when the countdown timer has elapsed
    Game_Paused,        // Emitted when a player pauses the game
    Game_Resumed,       // Emitted when a player resumes the game

    Player1_Died,       // Emitted when player 1 has been killed
    Player1_GotKill,
    Player2_Died,       // Emitted when player 2 has been killed
    Player2_GotKill,


    Stage_Leave,  // Emitted when the camera starts moving to the next stage
    Stage_Enter,  // Emitted after the camera finished moving to the next stage

}
