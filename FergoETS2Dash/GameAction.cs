using System.Collections.Generic;
using System.Linq;

namespace FergoETS2Dash {
	//Action that the telemetry plugin can press in the game. This is the same list as in TelemetryPlugin/src/input.cpp,
	//where it is explained why it has only actions without a key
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
			new GameAction("radioup", "Radio volume up"),
			new GameAction("radiodown", "Radio volume down"),
			new GameAction("radionext", "Next radio station"),
			new GameAction("radioprev", "Previous radio station"),
			new GameAction("liftaxle", "Truck lift axle"),
			new GameAction("liftaxlet", "Trailer lift axle")
		};
	}
}
