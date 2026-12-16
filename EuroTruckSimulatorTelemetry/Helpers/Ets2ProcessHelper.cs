using System;
using System.Diagnostics;

namespace Ets.Telemetry.Server.Helpers {
	public static class Ets2ProcessHelper {
		const int CheckInterval = 1000;

		static int _lastCheckTime = Environment.TickCount - CheckInterval;
		static bool _cachedRunningFlag;

		/// <summary>
		/// Returns last running game name: "ETS2", "ATS" or null if undefined.
		/// </summary>
		public static string LastRunningGameName { get; set; }

		/// <summary>
		/// Checks whether ETS2 game process is running right now. The maximum check frequency is restricted to 1 second.
		/// </summary>
		/// <returns>True if ETS2 process is run, false otherwise.</returns>
		public static bool IsEts2Running {
			get {
				if (Environment.TickCount - _lastCheckTime >= CheckInterval) {
					_lastCheckTime = Environment.TickCount;

					if (IsProcessRunning("eurotrucks2"))
						LastRunningGameName = "ETS2";
					else if (IsProcessRunning("amtrucks"))
						LastRunningGameName = "ATS";
					else
						return _cachedRunningFlag = false;

					_cachedRunningFlag = true;
				}
				return _cachedRunningFlag;
			}
		}

		static bool IsProcessRunning(string name) {
			Process[] processes = Process.GetProcessesByName(name);
			foreach (Process process in processes)
				process.Dispose();
			return processes.Length > 0;
		}
	}
}
