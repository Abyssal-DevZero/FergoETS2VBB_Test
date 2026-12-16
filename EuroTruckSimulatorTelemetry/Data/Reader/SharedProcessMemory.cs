using System;
using System.IO.MemoryMappedFiles;
using System.Runtime.InteropServices;

namespace Ets.Telemetry.Server.Data.Reader {
	class SharedProcessMemory<T> : IDisposable {
		readonly NamedMemory _memory;

		public T Data { get; set; }

		public bool IsConnected => _memory.Accessor != null;

		public SharedProcessMemory(string mapName) {
			_memory = new NamedMemory(mapName, Marshal.SizeOf(typeof(T)), MemoryMappedFileAccess.Read);
			Data = default(T);
		}

		public void Read() {
			MemoryMappedViewAccessor accessor = _memory.Accessor;
			if (accessor == null)
				return;

			byte[] rawData = new byte[Marshal.SizeOf(typeof(T))];

			accessor.ReadArray(0, rawData, 0, rawData.Length);

			IntPtr reservedMemPtr = Marshal.AllocHGlobal(rawData.Length);
			try {
				Marshal.Copy(rawData, 0, reservedMemPtr, rawData.Length);
				Data = (T)Marshal.PtrToStructure(reservedMemPtr, typeof(T));
			} finally {
				Marshal.FreeHGlobal(reservedMemPtr);
			}
		}

		public void Dispose() {
			_memory.Dispose();
		}
	}
}
