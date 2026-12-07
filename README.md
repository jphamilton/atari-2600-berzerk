# Berzerk

A C# port of *Berzerk* for the Atari 2600. 

![Screenshot description](assets/screenshot-1.png)![Screenshot description](assets/screenshot-2.png)![Screenshot description](assets/screenshot-3.png)

## Play

```text
dotnet run --project src/Berzerk.Game
```

The game targets .NET 10 and MonoGame DesktopGL. Tests:

```text
dotnet test src/Berzerk.Core.Tests
```

| Key | 2600 control |
| --- | --- |
| Arrows or WASD | Joystick |
| Space | Button |
| Enter | Reset |
| Tab | Select |

Alt+Enter toggles fullscreen. The window can also be resized or maximized.