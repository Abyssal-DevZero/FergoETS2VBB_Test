# Telemetry plugin

Source of `ets2-telemetry-server.dll`. Euro Truck Simulator 2 loads it, and it copies the telemetry to shared memory (`Local\Ets2TelemetryServer`), where the button box reads it. It also lets the button box press actions of the game that have no key. It doesn't access the disk or the network.

It replaces the plugin by [nlhans](https://github.com/nlhans/ets2-sdk-plugin) and [Funbit](https://github.com/Funbit/ets2-sdk-plugin) and keeps its memory layout, so programs made for that plugin still work. What is different:

* Revision 11 adds `fuelRange`, the range in km as estimated by the game (`truck.fuel.range`).
* Revision 12 adds the differential lock, the lift axles and the damage of the trailer body, trailer wheels and cargo.
* It is also an input device for actions without a key, see below.
* Text from the game is always cut to the size of its field. Before, a long cargo or truck ID (e.g. from a mod) could write outside of the shared memory and crash the game.
* The trailer no longer overwrites the brand and name of the truck.
* The job data follows the job events of the game, instead of guessing from the trailer and the distance.
* The values are cleared when the game closes.
* Problems are written to the game log (`Documents\Euro Truck Simulator 2\game.log.txt`).

## Installation

Close the game and copy the DLL to `bin\win_x64\plugins` in the folder of the game. A compiled version is in `ETS2 Telemetry Plugins\win_x64\plugins`. The game log shows these lines when it works:

```
[ets2-telemetry-server] Telemetry is ready, revision 12
[ets2-telemetry-server] Game inputs are ready
```

## Game inputs

The plugin registers a "semantical" input device of the SCS Input SDK. Its inputs trigger the actions of the game with the same name, without any key assignment. The button box presses them through a second shared memory (`Local\Ets2ButtonBoxInputs`, see `src/input_map.hpp`).

The plugin releases all inputs when the button box closes or crashes. Presses are ignored while the game doesn't listen, e.g. because another window is in front.

To add an action, add it to `src/input.cpp` and `FergoETS2Dash/GameAction.cs`. The name must appear as `semantical.<name>` in the `controls.sii` of the game.

**Add only actions that have no key, and no related action with a key.** The game treats all registered inputs as assigned, even if they are never pressed, and this changes what the keys of the player do. For example, with `engineelect` the engine key no longer switches off the engine, and with `wipersback` the wiper key no longer switches off the wipers.

## Building

You need CMake and a C++17 compiler for 64-bit Windows. With Visual Studio, install the "Desktop development with C++" workload and run this in a developer command prompt:

```
cmake -S TelemetryPlugin -B build -A x64
cmake --build build --config Release
```

The compiled version in this repository was built with MinGW-w64.

If you change `src/telemetry_map.hpp`, change `EuroTruckSimulatorTelemetry/Data/Reader/Ets2TelemetryStructure.cs` in the same way. The same goes for `src/input_map.hpp` and `EuroTruckSimulatorTelemetry/Input/Ets2GameInputs.cs`.

`scs_sdk` contains the headers of the SCS Telemetry SDK, see `scs_sdk/sdk_license.txt`.
