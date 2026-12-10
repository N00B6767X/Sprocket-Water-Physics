Hello! idk what to put here so im just gonna do a few screenshots and tid bits about how to use the mod etc, if you have any issues shoot a dm to randomuser2electricboogaloo

This mod adds 3 main things, a (mostly) fully customizable water system, calculated buoyancy, and water propulsion

<img width="770" height="741" alt="image" src="https://github.com/user-attachments/assets/7c3c5d63-72e9-4f3d-9d9e-d47d52150f95" />

<img width="235" height="151" alt="image" src="https://github.com/user-attachments/assets/595fa764-2799-4e86-a124-c95683a072d1" />

<img width="415" height="195" alt="image" src="https://github.com/user-attachments/assets/d360349c-2fb5-452e-9221-80a1e1ca715c" />

Im not very good at explaining how you should use these so it will mostly be up to your own experimentation but like i said, any issues shoot me a dm and ill eventually fix it

## How to install
1. Download [BepInEx](https://docs.bepinex.dev/articles/user_guide/installation/index.html) and follow their installation guide
2. Download the .zip from [releases](https://github.com/N00B6767X/Sprocket-Water-Physics/releases/tag/Mod)
3. Extract the files from the .zip and throw the files into Sprocket game folder
4. Have fun
### Extra step for linux users:
1. copy this into sprocket's launch options:
      ```bash
   WINEDLLOVERRIDES="winhttp=n,b" %command%
      ```

## How to build

### Prerequisites
- [.NET SDK](https://dotnet.microsoft.com/)
- A copy of the game with **BepInEx** installed
- Required mod/game reference DLLs (such as `BepInEx.Core.dll`, `0Harmony.dll`, and the game's assembly/Unity DLLs — adjust paths to match your setup)

### Build Steps
1. Clone or download this repository.
2. Restore dependencies and build the project:
   ```bash
   dotnet build -c Release
Copy the compiled .dll from bin/Release/<TargetFramework> into Sprocket/BepInEx/plugins/ folder
#### In linux
1. copy this:
    ```bash
   dotnet build -c Release -p:SprocketDir="your/sprocket/folder/path/here" -p:EnableSourceControlManagerQueries=false
    ```
## Credits & Attribution

This project was developed with substantial assistance from Claude (Anthropic).

Claude contributed to the mod's architecture, implementation and code generation.
