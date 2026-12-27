using System.Collections.Generic;
using System.Linq;

namespace FergoETS2Dash {
	//Messages for the clients (pattern: variable1@value1|variable2@value2 ... )
	public static class ClientMessage {
		public static string Create(IEnumerable<KeyValuePair<string, string>> values) {
			return string.Join("|", values.Select(v => v.Key + "@" + Clean(v.Value)));
		}

		//Names from the game, e.g. of a modded cargo, may contain the separators
		private static string Clean(string value) {
			return value.Replace('|', ' ').Replace('@', ' ');
		}
	}
}
