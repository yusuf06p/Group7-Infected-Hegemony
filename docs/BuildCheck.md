# Windows build check

Unity 6000.6.8f1 successfully built a Windows x64 player from a clean copy of Assets, Packages and ProjectSettings. The batch run used `StudioBuilder.Build` and exited with code 0. It included ZeminKat and KoridorTam.

Unity reported serialization warnings for PortSound fields and shader warnings including VisorNight and DeckGloss. The build completed with these warnings.

## Manual checks still open

- Start the player, check the controls menu and enter the facility.
- Verify a locked door before and after collecting the required access card.
- Try night vision, weapon switching and charged fire.
- Restart from the pause menu and check that player state resets.
- Complete the arena and check the transition to the next floor.
