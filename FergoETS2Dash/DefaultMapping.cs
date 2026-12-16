using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;

namespace FergoETS2Dash {
	//What the buttons of the default template do. The keys are the default ones of ETS2, they are only used when the
	//game action isn't available. Actions without a default key use keys that ETS2 leaves free, or none.
	public class DefaultMapping {
		//Used when there is no configuration yet, so everything is new
		public const int NoVersion = -1;

		public readonly int Version;
		public readonly string Name;
		public readonly Keys Key;
		public readonly string Action;

		//Version: the first version of the configuration that has the button
		DefaultMapping(int version, string name, Keys key, string action) {
			Version = version;
			Name = name;
			Key = key;
			Action = action;
		}

		public static string FindAction(string name) {
			return All.FirstOrDefault(p => p.Name == name)?.Action ?? GameAction.None;
		}

		public static readonly IReadOnlyList<DefaultMapping> All = new List<DefaultMapping> {
			new DefaultMapping(0, "btn_starter", Keys.E, "engine"),
			new DefaultMapping(0, "btn_parkinglight", Keys.L, "light"),
			new DefaultMapping(0, "btn_mirrors", Keys.F2, "showmirrors"),
			new DefaultMapping(0, "btn_map", Keys.M, "navmap"),
			new DefaultMapping(0, "btn_brake", Keys.Space, "parkingbrake"),
			new DefaultMapping(0, "btn_lowbeam", Keys.L, "light"),
			new DefaultMapping(0, "btn_hazard", Keys.F, "flasher4way"),
			new DefaultMapping(0, "btn_camint", Keys.D1, "cam1"),
			new DefaultMapping(0, "btn_trailer", Keys.T, "attach"),
			new DefaultMapping(0, "btn_highbeam", Keys.K, "hblight"),
			new DefaultMapping(0, "btn_horn", Keys.H, "horn"),
			new DefaultMapping(0, "btn_camtop", Keys.D3, "cam3"),
			new DefaultMapping(0, "btn_wipers", Keys.P, "wipers"),
			new DefaultMapping(0, "btn_airhorn", Keys.N, "airhorn"),

			new DefaultMapping(1, "btn_convoyzoom", Keys.Tab, "cycl_zoom"),
			new DefaultMapping(1, "btn_radiovolup", Keys.OemPeriod, "radioup"),
			new DefaultMapping(1, "btn_radiovoldown", Keys.Oemcomma, "radiodown"),

			new DefaultMapping(2, "btn_radionext", Keys.None, "radionext"),
			new DefaultMapping(2, "btn_radioprev", Keys.None, "radioprev"),
			new DefaultMapping(2, "btn_diflock", Keys.V, "diflock"),
			new DefaultMapping(2, "btn_liftaxle", Keys.None, "liftaxle"),
			new DefaultMapping(2, "btn_liftaxletrailer", Keys.None, "liftaxlet")
		};
	}
}
