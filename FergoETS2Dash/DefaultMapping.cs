using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;

namespace FergoETS2Dash {
	//What the buttons of the default template do. Most of them press the default key of ETS2. Where the game has none,
	//they press the game action. The key is then only used if that isn't available, and ETS2 leaves it free.
	public class DefaultMapping {
		//Used when there is no configuration yet, so everything is new
		public const int NoVersion = -1;

		public readonly int Version;
		public readonly string Name;
		public readonly Keys Key;
		public readonly string Action;

		//Version: the first version of the configuration that has the button
		DefaultMapping(int version, string name, Keys key, string action = GameAction.None) {
			Version = version;
			Name = name;
			Key = key;
			Action = action;
		}

		public static string FindAction(string name) {
			return All.FirstOrDefault(p => p.Name == name)?.Action ?? GameAction.None;
		}

		public static readonly IReadOnlyList<DefaultMapping> All = new List<DefaultMapping> {
			new DefaultMapping(0, "btn_starter", Keys.E),
			new DefaultMapping(0, "btn_parkinglight", Keys.L),
			new DefaultMapping(0, "btn_mirrors", Keys.F2),
			new DefaultMapping(0, "btn_map", Keys.M),
			new DefaultMapping(0, "btn_brake", Keys.Space),
			new DefaultMapping(0, "btn_lowbeam", Keys.L),
			new DefaultMapping(0, "btn_hazard", Keys.F),
			new DefaultMapping(0, "btn_camint", Keys.D1),
			new DefaultMapping(0, "btn_trailer", Keys.T),
			new DefaultMapping(0, "btn_highbeam", Keys.K),
			new DefaultMapping(0, "btn_horn", Keys.H),
			new DefaultMapping(0, "btn_camtop", Keys.D3),
			new DefaultMapping(0, "btn_wipers", Keys.P),
			new DefaultMapping(0, "btn_airhorn", Keys.N),

			new DefaultMapping(1, "btn_convoyzoom", Keys.Tab),
			new DefaultMapping(1, "btn_radiovolup", Keys.OemPeriod, "radioup"),
			new DefaultMapping(1, "btn_radiovoldown", Keys.Oemcomma, "radiodown"),

			new DefaultMapping(2, "btn_radionext", Keys.None, "radionext"),
			new DefaultMapping(2, "btn_radioprev", Keys.None, "radioprev"),
			new DefaultMapping(2, "btn_diflock", Keys.V),
			new DefaultMapping(2, "btn_liftaxle", Keys.None, "liftaxle"),
			new DefaultMapping(2, "btn_liftaxletrailer", Keys.None, "liftaxlet")
		};
	}
}
