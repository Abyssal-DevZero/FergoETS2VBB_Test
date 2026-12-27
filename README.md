
# Fergo Virtual Button Box for Euro Truck Simulator 2

<p align="center">
  <img width="460" src="https://i.imgur.com/GP3LQxy.jpg">
</p>

Welcome to the Fergo ETS2 Virtual Button Box page. 

This project aims to create a virtual button box for Euro Truck Simulator 2 that you can use on any handheld device (smartphones, tablets). It has two main components:

* **Server:** C# application that retrieves data from Euro Truck Simulator 2, creates a web server and sends and receives data to/from clients. This must run in the same computer as your Euro Truck Simulator 2;
* **Client:** A local website that connects to the server and provides the user interface of the button box. You can access this from any browser on any device on your local network.

Fergo ETS2 VBB uses pieces of code already written by other fellow ETS fans:

https://github.com/Funbit/ets2-telemetry-server

https://github.com/logisticsmod/Ets2-Telemetry-Library

*Some of the code from the above repositores had to be updated in order to properly work with the current version of the telemetry library.*

**Official SCS forum post:**

https://forum.scssoft.com/viewtopic.php?f=34&t=283591

# Requirements

Fergo ETS2 VBB makes use of the `ets2-telemetry-server.dll` plugin. It is a modernized version of the plugin created by [nlhans](https://github.com/nlhans) and [Funbit](https://github.com/Funbit), and its source is in the `TelemetryPlugin` folder. If desired, the pre-compiled files are available in the `ETS2 Telemetry Plugins` folder of this repository. Just copy the contents of that folder into your ETS2 `bin` directory (e.g. `C:\Program Files\Steam\steamapps\common\Euro Truck Simulator 2\bin`)

You will also need `.NET Framework 4.8`, which is part of current Windows versions.

# Download 

Check the `Releases` page:

https://github.com/Fergo/FergoETS2Dash/releases

# Usage

Download and extract the release package to a directory of choice. Run `FergoETS2Dash.exe` (the first time, it's recommended to run it with elevated priviledges, as it needs to configure firewall rules and reserve the HTTP address.

With the program running, click `Start server` to start the HTTP and WebSocket listeners. You can then go to your device's web browser (Safari, Firefox, Chrome, etc.) and type in the local address of the server, as shown in the log window (e.g. http://192.168.1.100:8080). The virtual buttons will be shown on the page. 

To configure the action of each button, click `Map commands` on the server window and then push the desired button on the client. A new entry will be added to the command list, for which you can then assign a virtual keypress. When finished, just click `End mapping`. If both the server and the ETS2 connection are estabilished (shown in green in the server window), you should be good to.

PS.: The release already comes with a preset configuration compatible with the default ETS2 keybindings.

## Keys and game actions

The buttons press the same keys that you have on your keyboard, so you can use both at any time. Change the key with `Map commands` if you use other keys in the game.

ETS2 has no default key for the radio volume, the radio stations and the lift axles. With the telemetry plugin from this repository, the buttons press these actions in the game directly, so you don't need to assign anything. The `Game action` column of the command list shows which buttons do that.

If the plugin is missing or outdated, or when you uncheck `Use the selected game actions`, these buttons press their key too. You then have to assign it in the game. The radio volume is preset to `,` and `.`, the others have no key. The status in the window shows what is currently used.

## Pages

1. The main buttons.
2. Radio volume and stations, convoy map zoom (the map overlay must be open), differential lock and lift axles.
3. The job page, which follows the last page of the template: route, cargo, time left, income, distance, driving time, next rest, AdBlue and damage. The damage of the trailer is the one of its worst part.

## Arrival estimate

`ARRIVAL` in the sidebar and on the job page shows how long it takes in real time to reach the end of the route, and the time of your clock at the arrival, e.g. `38m · 21:45`.

It is based on how much the remaining distance of the route shrank during the last 20 seconds, so it follows how you actually drive. It shows `--` during the first seconds and while the truck stands or drives away from the destination. A new route or a ferry doesn't interrupt it, and the time while the game is paused doesn't count.

The route advisor of the game, shown on the job page, estimates the in-game time instead, which runs much faster and assumes the speed limits.

## Warnings

A value turns red when:

* the speed is above the limit.
* the fuel isn't enough for the remaining route. The sidebar then shows both distances, e.g. `320 / 512 km`. It also turns red when the truck shows its low fuel warning.
* the time left for the job is shorter than the driving time.
* the next rest is due within an hour.
* the truck shows its AdBlue warning.

The fuel range is the game's own estimate. With an older plugin, it is the current fuel divided by the average consumption. It shows `--` while the range is not known.

# Building

Open `FergoETS2Dash.sln` in Visual Studio with the ".NET desktop development" workload and build it. The result is in `FergoETS2Dash\bin\Release`, including the `web` folder. Your own `template.json` in that folder is replaced only when the default template has changed, and a copy of it is kept.

The plugin is already compiled, see `TelemetryPlugin` for its source.

# Template Tool

Since version 0.2a, the package now includes a templating tool that allows you to customize the client buttons to your own liking, including custom icons, text and colors. It also enables support for multiple pages, so you can now have more than 16 buttons to control your simulator.

Buttons without an ID are hidden on the client. If the newer icons show up as empty boxes in the tool, install `icones.otf` again.

# Screenshots

<p align="center">
  <img width="460" src="https://i.imgur.com/mQVDdgf.png">
</p>

<p align="center">
  <img width="460" src="https://i.imgur.com/e70hdUh.png">
</p>



