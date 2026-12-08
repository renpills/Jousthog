namespace Jousting;

public enum Route
{
    GameStarted,              // Emitted when the countdown timer has elapsed
    GamePaused,              // Emitted when a player pauses the game

    TransitionedToStage,    // Emitted after the camera finished moving to the next stage

    Player1_Died,           // Emitted when player 1 has been killed
    Player2_Died,           // Emitted when player 2 has been killed

}
