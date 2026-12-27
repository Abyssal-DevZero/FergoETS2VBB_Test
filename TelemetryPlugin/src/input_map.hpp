// Layout of the memory through which the button box presses the inputs of the game.
//
// The C# side of this is EuroTruckSimulatorTelemetry/Input/Ets2GameInputs.cs. Both have to match byte by byte.
#pragma once

#include <cstddef>
#include <cstdint>

namespace input {

inline constexpr wchar_t kMapName[] = L"Local\\Ets2ButtonBoxInputs";

// Revision 1 registered actions that changed the behavior of the player's keys
inline constexpr std::uint32_t kRevision = 2;
inline constexpr std::size_t kMaxInputs = 128;
inline constexpr std::size_t kNameSize = 32;

struct Map {
	// Written by the plugin
	std::uint32_t pluginRevision; // 0 while no game is connected
	std::uint32_t inputCount;
	std::uint32_t isActive; // 1 while the game accepts inputs, e.g. not while another window is in front

	// Written by the button box. Changes all the time while it runs, so held inputs can be released if it crashes
	std::uint32_t heartbeat;

	char names[kMaxInputs][kNameSize]; // written by the plugin

	// Written by the button box. Each press and each release adds one, so odd numbers are held inputs. The plugin
	// follows one step per frame, which makes sure that the game sees even the shortest press.
	std::uint32_t steps[kMaxInputs];
};

static_assert(offsetof(Map, heartbeat) == 12);
static_assert(offsetof(Map, names) == 16);
static_assert(offsetof(Map, steps) == 4112);
static_assert(sizeof(Map) == 4624);

} // namespace input
