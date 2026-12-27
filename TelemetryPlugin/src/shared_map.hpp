// Owns a named shared memory that holds a single Map structure.
#pragma once

#ifndef WIN32_LEAN_AND_MEAN
#define WIN32_LEAN_AND_MEAN
#endif
#include <windows.h>

#include <cstring>

template <typename Map>
class SharedMap {
public:
	explicit constexpr SharedMap(const wchar_t *name) : name_(name) {}

	// Creates the map, or takes over the one that a running button box still holds from an earlier game session
	bool open() {
		close();

		handle_ = CreateFileMappingW(INVALID_HANDLE_VALUE, nullptr, PAGE_READWRITE, 0, sizeof(Map), name_);
		if (handle_ == nullptr)
			return false;

		// Fails if someone else already created a smaller map with the same name, so writing to it is always in bounds
		map_ = static_cast<Map *>(MapViewOfFile(handle_, FILE_MAP_READ | FILE_MAP_WRITE, 0, 0, sizeof(Map)));
		if (map_ == nullptr) {
			close();
			return false;
		}

		std::memset(map_, 0, sizeof(Map));
		return true;
	}

	// Clears the map first, because a running button box keeps it alive and would go on using the last values
	void close() {
		if (map_ != nullptr) {
			std::memset(map_, 0, sizeof(Map));
			UnmapViewOfFile(map_);
			map_ = nullptr;
		}
		if (handle_ != nullptr) {
			CloseHandle(handle_);
			handle_ = nullptr;
		}
	}

	Map *get() const { return map_; }

private:
	const wchar_t *name_;
	HANDLE handle_ = nullptr;
	Map *map_ = nullptr;
};
