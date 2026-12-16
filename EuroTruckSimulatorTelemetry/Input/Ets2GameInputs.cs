using System;
using System.IO.MemoryMappedFiles;
using System.Text;
using Ets.Telemetry.Server.Data.Reader;

namespace Ets.Telemetry.Server.Input {
	/// <summary>
	/// Presses the inputs of the game directly, with the help of the telemetry plugin. No key is simulated, so nothing
	/// has to be assigned in the game and no other window can receive it.
	/// </summary>
	public class Ets2GameInputs : IDisposable {
		//Must match TelemetryPlugin/src/input_map.hpp byte by byte
		const string MapName = "Local\\Ets2ButtonBoxInputs";
		const uint SupportedRevision = 1;
		const int MaxInputs = 128;
		const int NameSize = 32;

		const int RevisionOffset = 0;
		const int InputCountOffset = 4;
		const int IsActiveOffset = 8;
		const int HeartbeatOffset = 12;
		const int NamesOffset = 16;
		const int StepsOffset = NamesOffset + MaxInputs * NameSize;
		const int MapSize = StepsOffset + MaxInputs * sizeof(uint);

		readonly NamedMemory _memory = new NamedMemory(MapName, MapSize, MemoryMappedFileAccess.ReadWrite);
		bool _isInitialized;

		/// <summary>
		/// The memory, or null while there is no game with a plugin that supports inputs.
		/// </summary>
		MemoryMappedViewAccessor Map {
			get {
				MemoryMappedViewAccessor map = _memory.Accessor;
				if (map == null || map.ReadUInt32(RevisionOffset) != SupportedRevision)
					return null;

				if (!_isInitialized) {
					//An earlier run may have been closed while a button was held
					_isInitialized = true;
					ReleaseAll();
				}
				return map;
			}
		}

		/// <summary>
		/// True if the game accepts inputs from the plugin.
		/// </summary>
		public bool IsAvailable => Map != null;

		/// <summary>
		/// True if the game listens right now. It doesn't while another window is in front.
		/// </summary>
		public bool IsActive => Map != null && Map.ReadUInt32(IsActiveOffset) != 0;

		/// <summary>
		/// Has to be called several times per second. The plugin releases all inputs when it stops.
		/// </summary>
		public void Beat() {
			MemoryMappedViewAccessor map = Map;
			if (map != null)
				map.Write(HeartbeatOffset, unchecked(map.ReadUInt32(HeartbeatOffset) + 1));
		}

		/// <summary>
		/// Presses an input until it is released.
		/// </summary>
		/// <returns>False if the game doesn't know the input.</returns>
		public bool Press(string name) {
			return SetPressed(name, true);
		}

		public bool Release(string name) {
			return SetPressed(name, false);
		}

		public void ReleaseAll() {
			MemoryMappedViewAccessor map = Map;
			if (map != null)
				for (int i = 0; i < MaxInputs; i++)
					SetPressed(map, i, false);
		}

		bool SetPressed(string name, bool isPressed) {
			MemoryMappedViewAccessor map = Map;
			int index = map != null ? FindInput(map, name) : -1;
			if (index < 0)
				return false;

			SetPressed(map, index, isPressed);
			return true;
		}

		//Each press and each release adds one step, so odd numbers are pressed inputs
		static void SetPressed(MemoryMappedViewAccessor map, int index, bool isPressed) {
			int offset = StepsOffset + index * sizeof(uint);
			uint step = map.ReadUInt32(offset);
			if ((step % 2 == 1) != isPressed)
				map.Write(offset, unchecked(step + 1));
		}

		static int FindInput(MemoryMappedViewAccessor map, string name) {
			byte[] wanted = new byte[NameSize];
			if (string.IsNullOrEmpty(name) || Encoding.ASCII.GetByteCount(name) >= NameSize)
				return -1;
			Encoding.ASCII.GetBytes(name, 0, name.Length, wanted, 0);

			byte[] current = new byte[NameSize];
			uint count = Math.Min(map.ReadUInt32(InputCountOffset), MaxInputs);
			for (int i = 0; i < count; i++) {
				map.ReadArray(NamesOffset + i * NameSize, current, 0, NameSize);
				if (AreEqual(wanted, current))
					return i;
			}
			return -1;
		}

		static bool AreEqual(byte[] a, byte[] b) {
			for (int i = 0; i < a.Length; i++)
				if (a[i] != b[i])
					return false;
			return true;
		}

		public void Dispose() {
			ReleaseAll();
			_memory.Dispose();
		}
	}
}
