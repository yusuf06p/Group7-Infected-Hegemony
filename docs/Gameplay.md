# Gameplay

Explore the facility, check the map, and use nearby doors and consoles to open a route forward. In combat, choose when to dash, switch weapons or hold a charged shot. Use night vision in dark passages and check the helmet display before the next encounter.

## Code guide

- Movement and weapons are in `Assets/Scripts/Port/PortPlayer.cs`. Combat tuning is in `Assets/Resources/Port/balance.json`.
- The helmet display and player status are handled by `HelmetHud.cs` and `SuitVitals.cs`.
- The partial `GroundWalk` class in `Assets/Scripts/Workspace` connects the menu, route, switches, locks and encounters. Read the related files together when changing progression.
