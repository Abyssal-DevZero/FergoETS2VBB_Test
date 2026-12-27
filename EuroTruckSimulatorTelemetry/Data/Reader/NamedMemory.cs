using System;
using System.IO.MemoryMappedFiles;

namespace Ets.Telemetry.Server.Data.Reader {
	/// <summary>
	/// Memory that the telemetry plugin shares under a name. It exists as soon as the game has loaded the plugin.
	/// </summary>
	class NamedMemory : IDisposable {
		const int RetryInterval = 1000;

		readonly string _name;
		readonly long _size;
		readonly MemoryMappedFileAccess _access;

		//The file has to stay open too: without it, the name would disappear and a restarted game would use other memory
		MemoryMappedFile _file;
		MemoryMappedViewAccessor _accessor;
		int _lastAttempt = Environment.TickCount - RetryInterval;

		public NamedMemory(string name, long size, MemoryMappedFileAccess access) {
			_name = name;
			_size = size;
			_access = access;
		}

		/// <summary>
		/// Access to the memory, or null while it doesn't exist.
		/// </summary>
		public MemoryMappedViewAccessor Accessor {
			get {
				if (_accessor == null && Environment.TickCount - _lastAttempt >= RetryInterval) {
					_lastAttempt = Environment.TickCount;
					TryOpen();
				}
				return _accessor;
			}
		}

		void TryOpen() {
			try {
				_file = MemoryMappedFile.OpenExisting(_name,
					_access == MemoryMappedFileAccess.Read ? MemoryMappedFileRights.Read : MemoryMappedFileRights.ReadWrite);
				_accessor = _file.CreateViewAccessor(0, _size, _access);
			} catch {
				//The game isn't running, or it runs as administrator and this application doesn't
				Dispose();
			}
		}

		public void Dispose() {
			_accessor?.Dispose();
			_accessor = null;
			_file?.Dispose();
			_file = null;
		}
	}
}
