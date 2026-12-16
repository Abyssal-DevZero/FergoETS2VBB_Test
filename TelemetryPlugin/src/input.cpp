// Lets the button box press the inputs of the game directly, without simulating a keyboard.
//
// The plugin registers a "semantical" input device. Its inputs trigger the actions of the game with the same name, so
// no key needs to be assigned. Only the buttons listed below can be pressed, steering and pedals are not included.

#include <cstdint>

#include "game_log.hpp"
#include "input_map.hpp"
#include "shared_map.hpp"

#include "scssdk_input.h"

namespace {

using namespace input;

struct Action {
	const char *name; // "semantical.<name>" in the controls.sii of the game
	const char *displayName; // letters, digits, underscores, spaces and dots only
};

// The button box shows the same list, see FergoETS2Dash/GameAction.cs
constexpr Action kActions[] = {
	{"engine", "Engine"},
	{"engineelect", "Electricity"},
	{"parkingbrake", "Parking brake"},
	{"motorbrake", "Engine brake"},
	{"engbraketog", "Engine brake toggle"},
	{"trailerbrake", "Trailer brake"},
	{"retarderup", "Retarder increase"},
	{"retarderdown", "Retarder decrease"},
	{"gearup", "Shift up"},
	{"geardown", "Shift down"},
	{"drive", "Shift to drive"},
	{"reverse", "Shift to reverse"},
	{"transemi", "Transmission mode"},
	{"diflock", "Differential lock"},
	{"liftaxle", "Truck lift axle"},
	{"liftaxlet", "Trailer lift axle"},
	{"attach", "Attach trailer"},
	{"cruiectrl", "Cruise control"},
	{"cruiectrlinc", "Cruise control increase"},
	{"cruiectrldec", "Cruise control decrease"},
	{"cruiectrlres", "Cruise control resume"},
	{"light", "Light modes"},
	{"lightoff", "Lights off"},
	{"lightpark", "Parking lights on"},
	{"lighton", "Low beam on"},
	{"hblight", "High beam"},
	{"lighthorn", "Light horn"},
	{"beacon", "Beacon"},
	{"lblinker", "Left blinker"},
	{"rblinker", "Right blinker"},
	{"flasher4way", "Hazard lights"},
	{"wipers", "Wipers"},
	{"wipersback", "Wipers back"},
	{"horn", "Horn"},
	{"airhorn", "Air horn"},
	{"rwinopen", "Open right window"},
	{"rwinclose", "Close right window"},
	{"lwinopen", "Open left window"},
	{"lwinclose", "Close left window"},
	{"radio", "Audio player"},
	{"radionext", "Next radio station"},
	{"radioprev", "Previous radio station"},
	{"radioup", "Radio volume up"},
	{"radiodown", "Radio volume down"},
	{"navmap", "World map"},
	{"cycl_zoom", "Convoy map zoom"},
	{"name_tags", "Convoy name tags"},
	{"mpptt", "Convoy push to talk"},
	{"display", "Dashboard display"},
	{"dashmapzoom", "Dashboard map zoom"},
	{"tripreset", "Trip reset"},
	{"showmirrors", "Mirrors"},
	{"showhud", "Route advisor"},
	{"advpagen", "Route advisor next page"},
	{"advpagep", "Route advisor previous page"},
	{"adjuster", "Adjuster"},
	{"cam1", "Interior camera"},
	{"cam2", "Chase camera"},
	{"cam3", "Top down camera"},
	{"cam4", "Roof camera"},
	{"cam5", "Window camera"},
	{"cam6", "Bumper camera"},
	{"cam7", "Wheel camera"},
	{"cam8", "Drive by camera"},
	{"camcycle", "Next camera"},
	{"quickpark", "Quick park"},
	{"activate", "Activate"},
	{"quicksave", "Quick save"},
	{"quickload", "Quick load"},
	{"screenshot", "Screenshot"},
};
constexpr std::uint32_t kActionCount = sizeof(kActions) / sizeof(kActions[0]);
static_assert(kActionCount <= kMaxInputs);

// The button box beats ten times per second
constexpr ULONGLONG kHeartbeatTimeout = 2000;

SharedMap<Map> sharedMap(kMapName);
GameLog gameLog;

struct InputState {
	std::uint32_t step; // the last step of the button box that was processed
	bool isPressed; // what the game knows
};
InputState states[kActionCount];

std::uint32_t nextInput = 0;
std::uint32_t lastHeartbeat = 0;
ULONGLONG lastHeartbeatTime = 0;

bool isButtonBoxAlive(const Map &map) {
	const std::uint32_t heartbeat = map.heartbeat;
	if (heartbeat != lastHeartbeat) {
		lastHeartbeat = heartbeat;
		lastHeartbeatTime = GetTickCount64();
	}
	return lastHeartbeatTime != 0 && GetTickCount64() - lastHeartbeatTime < kHeartbeatTimeout;
}

// Forgets what the button box did while the game wasn't listening. The game knows no pressed inputs after that.
void skipToCurrentSteps(const Map &map) {
	for (std::uint32_t i = 0; i < kActionCount; ++i)
		states[i] = {map.steps[i], false};
}

// Follows the button box by one step. Returns true if the game has to know about it.
bool advance(InputState &state, std::uint32_t targetStep, bool isAlive) {
	if (isAlive) {
		if (state.step == targetStep)
			return false;
		++state.step;
	} else {
		state.step = targetStep;
	}

	const bool isPressed = isAlive && (state.step & 1) != 0;
	const bool hasChanged = isPressed != state.isPressed;
	state.isPressed = isPressed;
	return hasChanged;
}

/******* Callbacks *******/

SCSAPI_VOID onActiveChanged(const scs_u8_t active, const scs_context_t) {
	if (Map *const map = sharedMap.get())
		map->isActive = active != 0 ? 1 : 0;
}

// The game calls this in every frame again and again, until there is no further event
SCSAPI_RESULT onNextEvent(scs_input_event_t *const event, const scs_u32_t flags, const scs_context_t) {
	const Map *const map = sharedMap.get();
	if (map == nullptr)
		return SCS_RESULT_not_found;

	if ((flags & SCS_INPUT_EVENT_CALLBACK_FLAG_first_after_activation) != 0)
		skipToCurrentSteps(*map);
	if ((flags & SCS_INPUT_EVENT_CALLBACK_FLAG_first_in_frame) != 0)
		nextInput = 0;

	const bool isAlive = isButtonBoxAlive(*map);

	while (nextInput < kActionCount) {
		const std::uint32_t index = nextInput++;
		if (advance(states[index], map->steps[index], isAlive)) {
			event->input_index = index;
			event->value_bool.value = states[index].isPressed ? 1 : 0;
			return SCS_RESULT_ok;
		}
	}

	return SCS_RESULT_not_found;
}

bool registerDevice(const scs_input_init_params_v100_t &params) {
	scs_input_device_input_t inputs[kActionCount] = {};
	for (std::uint32_t i = 0; i < kActionCount; ++i) {
		inputs[i].name = kActions[i].name;
		inputs[i].display_name = kActions[i].displayName;
		inputs[i].value_type = SCS_VALUE_TYPE_bool;
	}

	scs_input_device_t device = {};
	device.name = "fergo_button_box";
	device.display_name = "Fergo Virtual Button Box";
	device.type = SCS_INPUT_DEVICE_TYPE_semantical;
	device.input_count = kActionCount;
	device.inputs = inputs;
	device.input_active_callback = onActiveChanged;
	device.input_event_callback = onNextEvent;

	return params.register_device(&device) == SCS_RESULT_ok;
}

} // namespace

/******* Functions that the game calls, see scssdk_input.h *******/

SCSAPI_RESULT scs_input_init(const scs_u32_t version, const scs_input_init_params_t *const params) {
	if (version != SCS_INPUT_VERSION_1_00)
		return SCS_RESULT_unsupported;

	const auto &init = *static_cast<const scs_input_init_params_v100_t *>(params);
	gameLog.attach(init.common.log);

	if (!sharedMap.open()) {
		gameLog.error("Could not create the shared memory for the inputs");
		return SCS_RESULT_generic_error;
	}

	Map &map = *sharedMap.get();
	map.inputCount = kActionCount;
	for (std::uint32_t i = 0; i < kActionCount; ++i)
		std::snprintf(map.names[i], kNameSize, "%s", kActions[i].name);

	skipToCurrentSteps(map);
	nextInput = 0;
	lastHeartbeat = 0;
	lastHeartbeatTime = 0;

	if (!registerDevice(init)) {
		gameLog.error("The game did not accept the input device. The button box uses keys instead");
		sharedMap.close();
		return SCS_RESULT_generic_error;
	}

	map.pluginRevision = kRevision;

	gameLog.message("Game inputs are ready");
	return SCS_RESULT_ok;
}

SCSAPI_VOID scs_input_shutdown(void) {
	sharedMap.close();
}
