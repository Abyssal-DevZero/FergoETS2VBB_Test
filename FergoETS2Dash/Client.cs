using System;
using System.Collections.Generic;
using Fleck;

namespace FergoETS2Dash {
	//A connected device
	public class Client {
		readonly IWebSocketConnection socket;

		//Null until the device shows that it sends signs of life. An outdated page in the browser cache doesn't.
		DateTime? lastSignOfLife;

		//Names of the buttons that the device holds down
		public readonly HashSet<string> HeldButtons = new HashSet<string>();

		//A new device needs all values once, after that only those that changed
		public bool NeedsAllValues = true;

		public string Address => socket.ConnectionInfo.ClientIpAddress;

		public Client(IWebSocketConnection socket) {
			this.socket = socket;
		}

		public bool IsSameConnection(IWebSocketConnection other) {
			return ReferenceEquals(socket, other);
		}

		public void ShowSignOfLife() {
			lastSignOfLife = DateTime.UtcNow;
		}

		public TimeSpan SilentTime => lastSignOfLife.HasValue ? DateTime.UtcNow - lastSignOfLife.Value : TimeSpan.Zero;

		public void Send(string message) {
			try {
				if (socket.IsAvailable)
					socket.Send(message);
			} catch (ConnectionNotAvailableException) {
				//It was closed just now, the close event follows
			}
		}

		public void Close() {
			socket.Close();
		}
	}
}
