# Granny Practice mod

Practice mod for Granny Legacy speedruns. Made for v1.9.2.
also works with GL Speedrun mod by menzofr 
Install: close the game, run `SETUP.bat`, pick `Granny Legacy.exe`. `UNINSTALL.bat` removes it.

Press F6 in the main menu, turn practice mode on and start a game. Granny is frozen at the start so you can set things up. Set a checkpoint, then rewind as much as you want from the keybind or menu

- F6 menu
- F7 set checkpoint
- F8 rewind
- F9 freeze / unfreeze Granny
- Mouse 5 walk faster

You can change the keys in the menu under KEYBINDS.

If you want to keep a setup, save it under SCENARIOS. The files are in `BepInEx\config\GrannyPractice scenarios`, you can share them with the file

Restarting or going back to the main menu deletes your checkpoint, but saved scenarios stay. no coins or achievements for escaping in practice mode.

If something breaks, send the `BepInEx\LogOutput.log` file to @yb7h in discord

## Building it yourself

You need the .NET SDK, and the game with BepInEx started at least once. Put your game folder in `GrannyPractice.csproj`, then run `dotnet build` in this folder. The new `GrannyPractice.dll` ends up next to `SETUP.bat`.

MIT license, do what you want with it.
