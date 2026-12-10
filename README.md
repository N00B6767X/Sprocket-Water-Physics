# Sprocket Water Physics

A BepInEx 6 (IL2CPP) plugin for **Sprocket 0.2.55.5** that adds water to every map: a water level you choose, waves, buoyancy from the parts you mark as floatable, paddle tracks, propellers, and splashes.

## Features

- **Water and waves.** Set the water level and wave height, length, direction and speed. Floatable parts sample the actual wave surface, so tanks bob, pitch and roll on the swell.
- **Floatable parts.** In the designer's part inspector, tick **Floatable** on add-ons (or any part). Each part's volume is measured from its mesh and pushes up when submerged.
- **Propellers.** Tick **Propeller** on any add-on. It pushes from its own position when it's under water, with adjustable thrust (kN), reverse, and an option to push along the part's own axis. Power follows the tracks on that side of the hull, so throttle, reverse and steering all work. That also means AI tanks use them too.
- **Paddle tracks.** In the track editor, tick **Paddle track segments**. Submerged tracks then push the hull through the water based on how fast the belts run compared with the hull's speed. Steering works naturally from differential track speed.
- **Splashes and spray.** Splashes and ripples when tracks or floatable parts hit the water, bow spray when driving through it, plus paddle churn and propeller wash.
- **Settings in two places:** the game's **Settings → Gameplay** page, and an **F8** overlay that also shows a float check for every loaded vehicle (lift versus mass, how much is submerged, paddles and propellers fitted).

## Install

1. Sprocket 0.2.55.5 with BepInEx 6 IL2CPP (bleeding-edge build 788 or compatible) already set up.
2. Download the install zip from Releases and unzip it into your Sprocket folder, so the DLL ends up at `Sprocket\BepInEx\plugins\SprocketWaterPhysics\SprocketWaterPhysics.dll`.
3. Start the game. `BepInEx\LogOutput.log` should contain `Water Physics 0.2.0 loaded`.

## Making an amphibious tank

1. **Float it.** Select the add-ons or hull sections that should displace water and tick **Floatable**. The F8 overlay shows whether lift exceeds mass. 1 m³ of fresh water lifts 1 tonne.
2. **Drive it.** Either open the track editor and tick **Paddle track segments**, or place an add-on at the rear below the waterline and tick **Propeller**. Or do both.
3. **Test it.** Set the water level in Settings → Gameplay so the water is deep enough on your test map, then drive in.

Tips:
- If a propeller pushes the wrong way, tick **Reverse thrust**.
- Put propellers on both sides of the hull for tighter turning, since each follows its own side's track.
- Paddle direction is learned automatically while you drive on land. Drive forward on land briefly before entering the water.

## Configuration

Every setting is in `BepInEx\config\com.sprocketmods.waterphysics.cfg`. Per-design data (floatable parts, propellers, paddle tracks) is in `BepInEx\config\WaterPhysics.designs.json`. Data from 0.1.x is migrated automatically.

## Troubleshooting

`BepInEx\LogOutput.log` lines tagged `[Water Physics]` show what's working:

- `Patched VehicleObjectEditor.OnGUI, TrackEditor.OnGUI and GameplaySettingsMenu.DisplayGUI`: in-game UI hooks installed.
- `Water options added to the part inspector` / `Paddle track option added to the track editor` / `Water settings added to Settings → Gameplay`: printed the first time each appears.
- `Scan: ...`: vehicles found, their water parts and tracks, whether paddle tracks are on, and which one the player drives.
- `IMGUI never ran`: the F8 overlay can't draw in your setup. Use the Settings page instead.

If the water looks wrong, try turning off **Transparent surface** or **Lit surface**.

## Known limitations

- Paddle tracks and propellers are **roles you give existing parts**, not new catalog parts with their own models. Adding real new parts needs custom 3D models and Sprocket's part database, which is a much bigger job.
- Water is one level for every map. Set it below the ground where you don't want water.
- Data is keyed by design name, so renaming a design loses its water settings. Deleting and re-placing a part needs a fresh tick.
- The detailed animated water only covers the area around the camera. Further out the surface is flat (physics still uses waves everywhere).
- Splashes are simple mesh droplets and rings, not the game's own particle effects.

## Build from source

Requires the .NET 6 SDK (or newer) and a Sprocket install with BepInEx (its `BepInEx\interop` folder is generated on first launch).

```
dotnet build -c Release -p:SprocketDir="C:\Program Files (x86)\Steam\steamapps\common\Sprocket"
```

## License

MIT
