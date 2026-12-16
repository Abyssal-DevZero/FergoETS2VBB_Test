using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using Ets.Telemetry.Server.Input;
using InputManager;

namespace FergoETS2Dash {
	//Presses and releases what the buttons are mapped to
	public class ButtonPresser {
		class HeldButton {
			public int Count;
			public Action Release;
		}

		readonly Ets2GameInputs gameInputs;
		readonly Dictionary<string, HeldButton> heldButtons = new Dictionary<string, HeldButton>();

		public ButtonPresser(Ets2GameInputs gameInputs) {
			this.gameInputs = gameInputs;
		}

		//Several devices may hold the same button, it is released with the last one.
		//Returns what was pressed, or null if there was nothing to press.
		public string Press(EventMapping mapping, bool useGameInputs) {
			if (heldButtons.TryGetValue(mapping.Nome, out HeldButton held)) {
				held.Count++;
				return null;
			}

			//The mapping may change while the button is held, so remember now how to release it
			string action = mapping.Action;
			Keys key = mapping.KeyCode;
			Action release;
			string description;

			if (useGameInputs && gameInputs.Press(action)) {
				release = () => gameInputs.Release(action);
				description = "game action '" + action + "'";
			} else if (key != Keys.None) {
				Keyboard.KeyDown(key);
				release = () => Keyboard.KeyUp(key);
				description = "key " + key;
			} else {
				return null;
			}

			heldButtons.Add(mapping.Nome, new HeldButton { Count = 1, Release = release });
			return description;
		}

		public void Release(string name) {
			if (heldButtons.TryGetValue(name, out HeldButton held) && --held.Count <= 0) {
				heldButtons.Remove(name);
				held.Release();
			}
		}

		public void ReleaseAll() {
			foreach (HeldButton held in heldButtons.Values.ToList())
				held.Release();
			heldButtons.Clear();
		}
	}
}
