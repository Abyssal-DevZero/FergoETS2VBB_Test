using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace FergoETS2Dash {
	//Settings and button mappings, stored in config.cfg. The file can still be read by older versions, which ignore
	//the settings that they don't know.
	public class Configuration {
		const int CurrentVersion = 2;
		const string DefaultPort = "8080";
		const string ActionPrefix = "action:";

		public string Port = DefaultPort;
		public bool UseGameInputs = true;
		public readonly List<EventMapping> Mappings = new List<EventMapping>();

		public EventMapping Find(string name) {
			return Mappings.Find(m => m.Nome == name);
		}

		//Adds a button that the user wants to map. Known buttons already get their action.
		public EventMapping Add(string name) {
			EventMapping mapping = new EventMapping { Nome = name, Action = DefaultMapping.FindAction(name) };
			Mappings.Add(mapping);
			return mapping;
		}

		public static Configuration Load(string path) {
			Configuration config = new Configuration();

			//Version 0 didn't store its version
			int version = DefaultMapping.NoVersion;
			Dictionary<string, string> actions = new Dictionary<string, string>();

			if (File.Exists(path)) {
				version = 0;

				foreach (string line in File.ReadAllLines(path)) {
					string[] split = line.Split('|');

					if (split.Length == 3) {
						if (int.TryParse(split[2], out int key) && config.Find(split[0]) == null)
							config.Mappings.Add(new EventMapping { Nome = split[0], FriendlyKey = split[1], KeyCode = (Keys)key });
					} else if (split.Length == 2) {
						if (split[0] == "port")
							config.Port = int.TryParse(split[1], out int port) ? port.ToString() : DefaultPort;
						else if (split[0] == "defaults")
							int.TryParse(split[1], out version);
						else if (split[0] == "gameinputs")
							config.UseGameInputs = split[1] != "0";
						else if (split[0].StartsWith(ActionPrefix))
							actions[split[0].Substring(ActionPrefix.Length)] = split[1];
					}
				}
			}

			foreach (EventMapping mapping in config.Mappings)
				if (actions.TryGetValue(mapping.Nome, out string action) && GameAction.Exists(action))
					mapping.Action = action;

			config.AddDefaults(version);
			return config;
		}

		//Adds what is new since the version that saved the configuration. This is done only once, so everything that the
		//user has changed or deleted stays that way.
		private void AddDefaults(int version) {
			//Actions exist since version 2
			if (version < 2)
				foreach (EventMapping mapping in Mappings)
					mapping.Action = DefaultMapping.FindAction(mapping.Nome);

			foreach (DefaultMapping preset in DefaultMapping.All.Where(p => p.Version > version && Find(p.Name) == null))
				Add(preset.Name).SetKey(preset.Key);
		}

		public void Save(string path) {
			List<string> lines = new List<string> {
				"port|" + Port,
				"defaults|" + CurrentVersion,
				"gameinputs|" + (UseGameInputs ? "1" : "0")
			};

			lines.AddRange(Mappings.Select(m => $"{m.Nome}|{m.FriendlyKey}|{(int)m.KeyCode}"));
			lines.AddRange(Mappings.Select(m => $"{ActionPrefix}{m.Nome}|{m.Action}"));

			File.WriteAllLines(path, lines);
		}
	}
}
