# Telemetry plugin

Source of `ets2-telemetry-server.dll`. Euro Truck Simulator 2 loads it, and it copies the telemetry to shared memory (`Local\Ets2TelemetryServer`), where the button box reads it. It doesn't access the disk or the network.

It replaces the plugin by [nlhans](https://github.com/nlhans/ets2-sdk-plugin) and [Funbit](https://github.com/Funbit/ets2-sdk-plugin) and keeps its memory layout, so programs made for that plugin still work. What is different:

* Revision 11 adds `fuelRange`, the range in km as estimated by the game (`truck.fuel.range`).
* Text from the game is always cut to the size of its field. Before, a long cargo or truck ID (e.g. from a mod) could write outside of the shared memory and crash the game.
* The trailer no longer overwrites the brand and name of the truck.
* The job data follows the job events of the game, instead of guessing from the trailer and the distance.
* The values are cleared when the game closes.
* Problems are written to the game log (`Documents\Euro Truck Simulator 2\game.log.txt`).

## Installation

Close the game and copy the DLL to `bin\win_x64\plugins` in the folder of the game. A compiled version is in `ETS2 Telemetry Plugins\win_x64\plugins`. The game log shows `[ets2-telemetry-server] Ready, revision 11` when it works.

## Building

You need CMake and a C++17 compiler for 64-bit Windows. With Visual Studio, install the "Desktop development with C++" workload and run this in a developer command prompt:

```
cmake -S TelemetryPlugin -B build -A x64
cmake --build build --config Release
```

The compiled version in this repository was built with MinGW-w64.

If you change `src/telemetry_map.hpp`, change `EuroTruckSimulatorTelemetry/Data/Reader/Ets2TelemetryStructure.cs` in the same way.

`scs_sdk` contains the headers of the SCS Telemetry SDK, see `scs_sdk/sdk_license.txt`.
