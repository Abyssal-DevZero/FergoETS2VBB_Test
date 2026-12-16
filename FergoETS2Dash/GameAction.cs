using System.Collections.Generic;
using System.Linq;

namespace FergoETS2Dash {
	//Action that the telemetry plugin can press in the game. This is the same list as in TelemetryPlugin/src/input.cpp
	public class GameAction {
		public const string None = "";

		public string Name { get; }
		public string Description { get; }

		GameAction(string name, string description) {
			Name = name;
			Description = description;
		}

		public static bool Exists(string name) {
			return All.Any(a => a.Name == name);
		}

		public static string FindDescription(string name) {
			return All.First(a => a.Name == name).Description;
		}

		public static string FindName(string description) {
			return All.FirstOrDefault(a => a.Description == description)?.Name ?? None;
		}

		public static readonly IReadOnlyList<GameAction> All = new List<GameAction> {
			new GameAction(None, "(press the key)"),
			new GameAction("engine", "Engine"),
			new GameAction("engineelect", "Electricity"),
			new GameAction("parkingbrake", "Parking brake"),
			new GameAction("motorbrake", "Engine brake"),
			new GameAction("engbraketog", "Engine brake toggle"),
			new GameAction("trailerbrake", "Trailer brake"),
			new GameAction("retarderup", "Retarder increase"),
			new GameAction("retarderdown", "Retarder decrease"),
			new GameAction("gearup", "Shift up"),
			new GameAction("geardown", "Shift down"),
			new GameAction("drive", "Shift to drive"),
			new GameAction("reverse", "Shift to reverse"),
			new GameAction("transemi", "Transmission mode"),
			new GameAction("diflock", "Differential lock"),
			new GameAction("liftaxle", "Truck lift axle"),
			new GameAction("liftaxlet", "Trailer lift axle"),
			new GameAction("attach", "Attach trailer"),
			new GameAction("cruiectrl", "Cruise control"),
			new GameAction("cruiectrlinc", "Cruise control increase"),
			new GameAction("cruiectrldec", "Cruise control decrease"),
			new GameAction("cruiectrlres", "Cruise control resume"),
			new GameAction("light", "Light modes"),
			new GameAction("lightoff", "Lights off"),
			new GameAction("lightpark", "Parking lights on"),
			new GameAction("lighton", "Low beam on"),
			new GameAction("hblight", "High beam"),
			new GameAction("lighthorn", "Light horn"),
			new GameAction("beacon", "Beacon"),
			new GameAction("lblinker", "Left blinker"),
			new GameAction("rblinker", "Right blinker"),
			new GameAction("flasher4way", "Hazard lights"),
			new GameAction("wipers", "Wipers"),
			new GameAction("wipersback", "Wipers back"),
			new GameAction("horn", "Horn"),
			new GameAction("airhorn", "Air horn"),
			new GameAction("rwinopen", "Open right window"),
			new GameAction("rwinclose", "Close right window"),
			new GameAction("lwinopen", "Open left window"),
			new GameAction("lwinclose", "Close left window"),
			new GameAction("radio", "Audio player"),
			new GameAction("radionext", "Next radio station"),
			new GameAction("radioprev", "Previous radio station"),
			new GameAction("radioup", "Radio volume up"),
			new GameAction("radiodown", "Radio volume down"),
			new GameAction("navmap", "World map"),
			new GameAction("cycl_zoom", "Convoy map zoom"),
			new GameAction("name_tags", "Convoy name tags"),
			new GameAction("mpptt", "Convoy push to talk"),
			new GameAction("display", "Dashboard display"),
			new GameAction("dashmapzoom", "Dashboard map zoom"),
			new GameAction("tripreset", "Trip reset"),
			new GameAction("showmirrors", "Mirrors"),
			new GameAction("showhud", "Route advisor"),
			new GameAction("advpagen", "Route advisor next page"),
			new GameAction("advpagep", "Route advisor previous page"),
			new GameAction("adjuster", "Adjuster"),
			new GameAction("cam1", "Interior camera"),
			new GameAction("cam2", "Chase camera"),
			new GameAction("cam3", "Top down camera"),
			new GameAction("cam4", "Roof camera"),
			new GameAction("cam5", "Window camera"),
			new GameAction("cam6", "Bumper camera"),
			new GameAction("cam7", "Wheel camera"),
			new GameAction("cam8", "Drive by camera"),
			new GameAction("camcycle", "Next camera"),
			new GameAction("quickpark", "Quick park"),
			new GameAction("activate", "Activate"),
			new GameAction("quicksave", "Quick save"),
			new GameAction("quickload", "Quick load"),
			new GameAction("screenshot", "Screenshot")
		};
	}
}
