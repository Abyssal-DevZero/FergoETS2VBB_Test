// Copies the telemetry values of the game to shared memory, where the button box reads them.
//
// The game loads this DLL and calls it on its main thread. It doesn't touch the disk or the network.
//
// Based on ets2-sdk-plugin by nlhans and Funbit (MIT license, see LICENSE).

#include <cmath>
#include <cstdint>
#include <cstring>
#include <limits>

#include "game_log.hpp"
#include "shared_map.hpp"
#include "telemetry_map.hpp"

#include "scssdk_telemetry.h"
#include "eurotrucks2/scssdk_telemetry_eut2.h"

namespace {

using namespace telemetry;

constexpr float kUnknownRange = -1.0f;
constexpr std::int32_t kUnknownRestStop = (std::numeric_limits<std::int32_t>::min)();

SharedMap<Map> sharedMap(kMapName);
GameLog gameLog;

bool hasLastTimestamp = false;
scs_timestamp_t lastTimestamp = 0;
scs_timestamp_t continuousTime = 0;

// Copies as much as fits without cutting a UTF-8 character in half. The rest is zeroed, so the result is always
// terminated and nothing is left over from a longer value.
template <std::size_t N>
void copyString(char (&target)[N], const char *source) {
	std::size_t length = 0;
	while (length < N - 1 && source[length] != '\0')
		++length;
	while (length > 0 && (static_cast<unsigned char>(source[length]) & 0xC0) == 0x80)
		--length;

	std::memcpy(target, source, length);
	std::memset(target + length, 0, N - length);
}

/******* Channels: values that change while driving *******/

// The overload is chosen by the type of the target, so a value can't be written to a field of another type

SCSAPI_VOID storeFloat(const scs_string_t, const scs_u32_t, const scs_value_t *const value, const scs_context_t context) {
	if (value != nullptr)
		*static_cast<float *>(context) = value->value_float.value;
}

SCSAPI_VOID storeS32(const scs_string_t, const scs_u32_t, const scs_value_t *const value, const scs_context_t context) {
	if (value != nullptr)
		*static_cast<std::int32_t *>(context) = value->value_s32.value;
}

SCSAPI_VOID storeU32(const scs_string_t, const scs_u32_t, const scs_value_t *const value, const scs_context_t context) {
	if (value != nullptr)
		*static_cast<std::uint32_t *>(context) = value->value_u32.value;
}

SCSAPI_VOID storeBool(const scs_string_t, const scs_u32_t, const scs_value_t *const value, const scs_context_t context) {
	*static_cast<bool *>(context) = value != nullptr && value->value_bool.value != 0;
}

SCSAPI_VOID storeVector(const scs_string_t, const scs_u32_t, const scs_value_t *const value, const scs_context_t context) {
	if (value != nullptr) {
		const scs_value_fvector_t &v = value->value_fvector;
		*static_cast<Vector *>(context) = {v.x, v.y, v.z};
	}
}

SCSAPI_VOID storePlacement(const scs_string_t, const scs_u32_t, const scs_value_t *const value, const scs_context_t context) {
	if (value != nullptr) {
		const scs_value_dvector_t &p = value->value_dplacement.position;
		const scs_value_euler_t &o = value->value_dplacement.orientation;
		*static_cast<Placement *>(context) = {
			{static_cast<float>(p.x), static_cast<float>(p.y), static_cast<float>(p.z)},
			{o.heading, o.pitch, o.roll}};
	}
}

// Unlike the other values, the last known range and rest stop must not stay when the game stops providing them
SCSAPI_VOID storeRange(const scs_string_t, const scs_u32_t, const scs_value_t *const value, const scs_context_t context) {
	const float range = value != nullptr ? value->value_float.value : kUnknownRange;
	*static_cast<float *>(context) = std::isfinite(range) && range >= 0.0f ? range : kUnknownRange;
}

SCSAPI_VOID storeRestStop(const scs_string_t, const scs_u32_t, const scs_value_t *const value, const scs_context_t context) {
	*static_cast<std::int32_t *>(context) = value != nullptr ? value->value_s32.value : kUnknownRestStop;
}

class ChannelRegistry {
public:
	explicit ChannelRegistry(const scs_telemetry_init_params_v100_t &params) : params_(params) {}

	void add(const char *name, float &target) { add(name, SCS_VALUE_TYPE_float, storeFloat, &target); }
	void add(const char *name, std::int32_t &target) { add(name, SCS_VALUE_TYPE_s32, storeS32, &target); }
	void add(const char *name, std::uint32_t &target) { add(name, SCS_VALUE_TYPE_u32, storeU32, &target); }
	void add(const char *name, bool &target) { add(name, SCS_VALUE_TYPE_bool, storeBool, &target); }
	void add(const char *name, Vector &target) { add(name, SCS_VALUE_TYPE_fvector, storeVector, &target); }
	void add(const char *name, Placement &target) { add(name, SCS_VALUE_TYPE_dplacement, storePlacement, &target); }
	void addRange(const char *name, float &target) { add(name, SCS_VALUE_TYPE_float, storeRange, &target); }
	void addRestStop(const char *name, std::int32_t &target) { add(name, SCS_VALUE_TYPE_s32, storeRestStop, &target); }

private:
	// A channel that the game doesn't know is not an error, its value just stays at the default
	void add(const char *name, scs_value_type_t type, scs_telemetry_channel_callback_t callback, void *target) {
		if (params_.register_for_channel(name, SCS_U32_NIL, type, SCS_TELEMETRY_CHANNEL_FLAG_no_value, callback, target) != SCS_RESULT_ok)
			gameLog.warning("The game does not provide ", name);
	}

	const scs_telemetry_init_params_v100_t &params_;
};

void registerChannels(const scs_telemetry_init_params_v100_t &params, Data &data) {
	ChannelRegistry channels(params);

	channels.add(SCS_TELEMETRY_CHANNEL_game_time, data.gameTime);
	channels.add(SCS_TELEMETRY_CHANNEL_local_scale, data.localScale);
	channels.addRestStop(SCS_TELEMETRY_CHANNEL_next_rest_stop, data.nextRestStop);

	channels.add(SCS_TELEMETRY_TRAILER_CHANNEL_connected, data.trailerAttached);
	channels.add(SCS_TELEMETRY_TRAILER_CHANNEL_world_placement, data.trailerPlacement);
	channels.add(SCS_TELEMETRY_TRAILER_CHANNEL_wear_chassis, data.wearTrailer);
	channels.add(SCS_TELEMETRY_TRAILER_CHANNEL_wear_body, data.wearTrailerBody);
	channels.add(SCS_TELEMETRY_TRAILER_CHANNEL_wear_wheels, data.wearTrailerWheels);
	channels.add(SCS_TELEMETRY_JOB_CHANNEL_cargo_damage, data.cargoDamage);

	channels.add(SCS_TELEMETRY_TRUCK_CHANNEL_speed, data.speed);
	channels.add(SCS_TELEMETRY_TRUCK_CHANNEL_local_linear_acceleration, data.acceleration);
	channels.add(SCS_TELEMETRY_TRUCK_CHANNEL_world_placement, data.placement);
	channels.add(SCS_TELEMETRY_TRUCK_CHANNEL_odometer, data.odometer);

	channels.add(SCS_TELEMETRY_TRUCK_CHANNEL_engine_gear, data.gear);
	channels.add(SCS_TELEMETRY_TRUCK_CHANNEL_displayed_gear, data.displayedGear);
	channels.add(SCS_TELEMETRY_TRUCK_CHANNEL_engine_rpm, data.engineRpm);
	channels.add(SCS_TELEMETRY_TRUCK_CHANNEL_cruise_control, data.cruiseControlSpeed);
	channels.add(SCS_TELEMETRY_TRUCK_CHANNEL_retarder_level, data.retarderLevel);
	channels.add(SCS_TELEMETRY_TRUCK_CHANNEL_hshifter_slot, data.shifterSlot);

	channels.add(SCS_TELEMETRY_TRUCK_CHANNEL_fuel, data.fuel);
	channels.add(SCS_TELEMETRY_TRUCK_CHANNEL_fuel_average_consumption, data.fuelAverageConsumption);
	channels.addRange(SCS_TELEMETRY_TRUCK_CHANNEL_fuel_range, data.fuelRange);
	channels.add(SCS_TELEMETRY_TRUCK_CHANNEL_fuel_warning, data.fuelWarning);
	channels.add(SCS_TELEMETRY_TRUCK_CHANNEL_adblue, data.adblue);
	channels.add(SCS_TELEMETRY_TRUCK_CHANNEL_adblue_average_consumption, data.adblueAverageConsumption);
	channels.add(SCS_TELEMETRY_TRUCK_CHANNEL_adblue_warning, data.adblueWarning);

	channels.add(SCS_TELEMETRY_TRUCK_CHANNEL_input_steering, data.userSteer);
	channels.add(SCS_TELEMETRY_TRUCK_CHANNEL_input_throttle, data.userThrottle);
	channels.add(SCS_TELEMETRY_TRUCK_CHANNEL_input_brake, data.userBrake);
	channels.add(SCS_TELEMETRY_TRUCK_CHANNEL_input_clutch, data.userClutch);
	channels.add(SCS_TELEMETRY_TRUCK_CHANNEL_effective_steering, data.gameSteer);
	channels.add(SCS_TELEMETRY_TRUCK_CHANNEL_effective_throttle, data.gameThrottle);
	channels.add(SCS_TELEMETRY_TRUCK_CHANNEL_effective_brake, data.gameBrake);
	channels.add(SCS_TELEMETRY_TRUCK_CHANNEL_effective_clutch, data.gameClutch);

	channels.add(SCS_TELEMETRY_TRUCK_CHANNEL_electric_enabled, data.electricEnabled);
	channels.add(SCS_TELEMETRY_TRUCK_CHANNEL_engine_enabled, data.engineEnabled);
	channels.add(SCS_TELEMETRY_TRUCK_CHANNEL_parking_brake, data.parkingBrake);
	channels.add(SCS_TELEMETRY_TRUCK_CHANNEL_motor_brake, data.motorBrake);
	channels.add(SCS_TELEMETRY_TRUCK_CHANNEL_wipers, data.wipers);
	channels.add(SCS_TELEMETRY_TRUCK_CHANNEL_differential_lock, data.differentialLock);
	channels.add(SCS_TELEMETRY_TRUCK_CHANNEL_lift_axle, data.liftAxle);
	channels.add(SCS_TELEMETRY_TRUCK_CHANNEL_trailer_lift_axle, data.trailerLiftAxle);

	channels.add(SCS_TELEMETRY_TRUCK_CHANNEL_lblinker, data.blinkerLeftActive);
	channels.add(SCS_TELEMETRY_TRUCK_CHANNEL_rblinker, data.blinkerRightActive);
	channels.add(SCS_TELEMETRY_TRUCK_CHANNEL_light_lblinker, data.blinkerLeftOn);
	channels.add(SCS_TELEMETRY_TRUCK_CHANNEL_light_rblinker, data.blinkerRightOn);
	channels.add(SCS_TELEMETRY_TRUCK_CHANNEL_light_parking, data.lightsParking);
	channels.add(SCS_TELEMETRY_TRUCK_CHANNEL_light_low_beam, data.lightsBeamLow);
	channels.add(SCS_TELEMETRY_TRUCK_CHANNEL_light_high_beam, data.lightsBeamHigh);
	channels.add(SCS_TELEMETRY_TRUCK_CHANNEL_light_aux_front, data.lightsAuxFront);
	channels.add(SCS_TELEMETRY_TRUCK_CHANNEL_light_aux_roof, data.lightsAuxRoof);
	channels.add(SCS_TELEMETRY_TRUCK_CHANNEL_light_beacon, data.lightsBeacon);
	channels.add(SCS_TELEMETRY_TRUCK_CHANNEL_light_brake, data.lightsBrake);
	channels.add(SCS_TELEMETRY_TRUCK_CHANNEL_light_reverse, data.lightsReverse);
	channels.add(SCS_TELEMETRY_TRUCK_CHANNEL_dashboard_backlight, data.dashboardBacklight);

	channels.add(SCS_TELEMETRY_TRUCK_CHANNEL_brake_air_pressure, data.airPressure);
	channels.add(SCS_TELEMETRY_TRUCK_CHANNEL_brake_air_pressure_warning, data.airPressureWarning);
	channels.add(SCS_TELEMETRY_TRUCK_CHANNEL_brake_air_pressure_emergency, data.airPressureEmergency);
	channels.add(SCS_TELEMETRY_TRUCK_CHANNEL_brake_temperature, data.brakeTemperature);
	channels.add(SCS_TELEMETRY_TRUCK_CHANNEL_oil_pressure, data.oilPressure);
	channels.add(SCS_TELEMETRY_TRUCK_CHANNEL_oil_pressure_warning, data.oilPressureWarning);
	channels.add(SCS_TELEMETRY_TRUCK_CHANNEL_oil_temperature, data.oilTemperature);
	channels.add(SCS_TELEMETRY_TRUCK_CHANNEL_water_temperature, data.waterTemperature);
	channels.add(SCS_TELEMETRY_TRUCK_CHANNEL_water_temperature_warning, data.waterTemperatureWarning);
	channels.add(SCS_TELEMETRY_TRUCK_CHANNEL_battery_voltage, data.batteryVoltage);
	channels.add(SCS_TELEMETRY_TRUCK_CHANNEL_battery_voltage_warning, data.batteryVoltageWarning);

	channels.add(SCS_TELEMETRY_TRUCK_CHANNEL_wear_engine, data.wearEngine);
	channels.add(SCS_TELEMETRY_TRUCK_CHANNEL_wear_transmission, data.wearTransmission);
	channels.add(SCS_TELEMETRY_TRUCK_CHANNEL_wear_cabin, data.wearCabin);
	channels.add(SCS_TELEMETRY_TRUCK_CHANNEL_wear_chassis, data.wearChassis);
	channels.add(SCS_TELEMETRY_TRUCK_CHANNEL_wear_wheels, data.wearWheels);

	channels.add(SCS_TELEMETRY_TRUCK_CHANNEL_navigation_distance, data.navigationDistance);
	channels.add(SCS_TELEMETRY_TRUCK_CHANNEL_navigation_time, data.navigationTime);
	channels.add(SCS_TELEMETRY_TRUCK_CHANNEL_navigation_speed_limit, data.navigationSpeedLimit);
}

/******* Configuration: values that change with the truck, trailer or job *******/

// Reads one attribute after the other. Attributes that nobody asks for, or that have an unexpected type, are skipped.
class Attribute {
public:
	explicit Attribute(const scs_named_value_t &attribute) : attribute_(attribute) {}

	void read(const char *name, float &target) const {
		if (is(name, SCS_VALUE_TYPE_float))
			target = attribute_.value.value_float.value;
	}

	void read(const char *name, std::uint32_t &target) const {
		if (is(name, SCS_VALUE_TYPE_u32))
			target = attribute_.value.value_u32.value;
	}

	void read(const char *name, Vector &target) const {
		if (is(name, SCS_VALUE_TYPE_fvector)) {
			const scs_value_fvector_t &v = attribute_.value.value_fvector;
			target = {v.x, v.y, v.z};
		}
	}

	template <std::size_t N>
	void read(const char *name, char (&target)[N]) const {
		if (is(name, SCS_VALUE_TYPE_string) && attribute_.value.value_string.value != nullptr)
			copyString(target, attribute_.value.value_string.value);
	}

	// The game uses 64 bits for the income, the map only has room for 32
	void readIncome(const char *name, std::int32_t &target) const {
		if (is(name, SCS_VALUE_TYPE_u64)) {
			constexpr std::int32_t limit = (std::numeric_limits<std::int32_t>::max)();
			const scs_u64_t income = attribute_.value.value_u64.value;
			target = income < static_cast<scs_u64_t>(limit) ? static_cast<std::int32_t>(income) : limit;
		}
	}

private:
	bool is(const char *name, scs_value_type_t type) const {
		return attribute_.value.type == type && std::strcmp(attribute_.name, name) == 0;
	}

	const scs_named_value_t &attribute_;
};

void readTruck(const Attribute &attribute, Map &map) {
	Data &data = map.data;

	attribute.read(SCS_TELEMETRY_CONFIG_ATTRIBUTE_brand_id, data.truckMakeId);
	attribute.read(SCS_TELEMETRY_CONFIG_ATTRIBUTE_brand, data.truckMake);
	attribute.read(SCS_TELEMETRY_CONFIG_ATTRIBUTE_id, map.truckId);
	attribute.read(SCS_TELEMETRY_CONFIG_ATTRIBUTE_name, data.truckModel);
	data.truckIdLength = static_cast<std::uint32_t>(std::strlen(map.truckId));

	attribute.read(SCS_TELEMETRY_CONFIG_ATTRIBUTE_fuel_capacity, data.fuelCapacity);
	attribute.read(SCS_TELEMETRY_CONFIG_ATTRIBUTE_fuel_warning_factor, data.fuelWarningFactor);
	attribute.read(SCS_TELEMETRY_CONFIG_ATTRIBUTE_adblue_capacity, data.adblueCapacity);
	attribute.read(SCS_TELEMETRY_CONFIG_ATTRIBUTE_air_pressure_warning, data.airPressureWarningValue);
	attribute.read(SCS_TELEMETRY_CONFIG_ATTRIBUTE_air_pressure_emergency, data.airPressureEmergencyValue);
	attribute.read(SCS_TELEMETRY_CONFIG_ATTRIBUTE_oil_pressure_warning, data.oilPressureWarningValue);
	attribute.read(SCS_TELEMETRY_CONFIG_ATTRIBUTE_water_temperature_warning, data.waterTemperatureWarningValue);
	attribute.read(SCS_TELEMETRY_CONFIG_ATTRIBUTE_battery_voltage_warning, data.batteryVoltageWarningValue);

	attribute.read(SCS_TELEMETRY_CONFIG_ATTRIBUTE_rpm_limit, data.engineRpmMax);
	attribute.read(SCS_TELEMETRY_CONFIG_ATTRIBUTE_forward_gear_count, data.forwardGears);
	attribute.read(SCS_TELEMETRY_CONFIG_ATTRIBUTE_reverse_gear_count, data.reverseGears);
	attribute.read(SCS_TELEMETRY_CONFIG_ATTRIBUTE_retarder_step_count, data.retarderStepCount);

	attribute.read(SCS_TELEMETRY_CONFIG_ATTRIBUTE_cabin_position, data.cabinPosition);
	attribute.read(SCS_TELEMETRY_CONFIG_ATTRIBUTE_head_position, data.headPosition);
	attribute.read(SCS_TELEMETRY_CONFIG_ATTRIBUTE_hook_position, data.hookPosition);
}

void readTrailer(const Attribute &attribute, Map &map) {
	attribute.read(SCS_TELEMETRY_CONFIG_ATTRIBUTE_cargo_accessory_id, map.cargoAccessoryId);
	map.data.cargoAccessoryIdLength = static_cast<std::uint32_t>(std::strlen(map.cargoAccessoryId));
}

void readJob(const Attribute &attribute, Map &map) {
	Data &data = map.data;

	attribute.read(SCS_TELEMETRY_CONFIG_ATTRIBUTE_cargo_mass, data.cargoMass);
	attribute.read(SCS_TELEMETRY_CONFIG_ATTRIBUTE_cargo_id, data.cargoId);
	attribute.read(SCS_TELEMETRY_CONFIG_ATTRIBUTE_cargo, data.cargoName);
	attribute.readIncome(SCS_TELEMETRY_CONFIG_ATTRIBUTE_income, data.jobIncome);
	attribute.read(SCS_TELEMETRY_CONFIG_ATTRIBUTE_delivery_time, data.jobDeliveryTime);
	attribute.read(SCS_TELEMETRY_CONFIG_ATTRIBUTE_source_city, data.jobSourceCity);
	attribute.read(SCS_TELEMETRY_CONFIG_ATTRIBUTE_destination_city, data.jobDestinationCity);
	attribute.read(SCS_TELEMETRY_CONFIG_ATTRIBUTE_source_company, data.jobSourceCompany);
	attribute.read(SCS_TELEMETRY_CONFIG_ATTRIBUTE_destination_company, data.jobDestinationCompany);
}

void clearJob(Data &data) {
	data.cargoMass = 0.0f;
	copyString(data.cargoId, "");
	copyString(data.cargoName, "");
	data.jobIncome = 0;
	data.jobDeliveryTime = 0;
	copyString(data.jobSourceCity, "");
	copyString(data.jobDestinationCity, "");
	copyString(data.jobSourceCompany, "");
	copyString(data.jobDestinationCompany, "");
}

void readControls(const Attribute &attribute, Map &map) {
	attribute.read(SCS_TELEMETRY_CONFIG_ATTRIBUTE_shifter_type, map.data.shifterType);
}

/******* Events *******/

SCSAPI_VOID onConfiguration(const scs_event_t, const void *const eventInfo, const scs_context_t) {
	Map *const map = sharedMap.get();
	if (map == nullptr)
		return;

	const auto &info = *static_cast<const scs_telemetry_configuration_t *>(eventInfo);

	// Truck and trailer share attribute names (brand, name, ...), so the id decides what they belong to
	void (*read)(const Attribute &, Map &) = nullptr;
	if (std::strcmp(info.id, SCS_TELEMETRY_CONFIG_truck) == 0) {
		read = readTruck;
	} else if (std::strcmp(info.id, SCS_TELEMETRY_CONFIG_trailer) == 0) {
		read = readTrailer;
	} else if (std::strcmp(info.id, SCS_TELEMETRY_CONFIG_controls) == 0) {
		read = readControls;
	} else if (std::strcmp(info.id, SCS_TELEMETRY_CONFIG_job) == 0) {
		// The game sends the complete job, or no attributes at all when there is none
		clearJob(map->data);
		read = readJob;
	}

	if (read != nullptr)
		for (const scs_named_value_t *current = info.attributes; current->name != nullptr; ++current)
			read(Attribute(*current), *map);
}

SCSAPI_VOID onPauseChanged(const scs_event_t event, const void *const, const scs_context_t) {
	if (Map *const map = sharedMap.get())
		map->data.paused = event == SCS_TELEMETRY_EVENT_paused ? 1 : 0;
}

SCSAPI_VOID onFrameStart(const scs_event_t, const void *const eventInfo, const scs_context_t) {
	Map *const map = sharedMap.get();
	if (map == nullptr)
		return;

	const auto &info = *static_cast<const scs_telemetry_frame_start_t *>(eventInfo);

	// The timer of the game restarts sometimes (e.g. after loading), but the time in the map never goes back
	if (!hasLastTimestamp) {
		hasLastTimestamp = true;
		lastTimestamp = info.paused_simulation_time;
	}
	if ((info.flags & SCS_TELEMETRY_FRAME_START_FLAG_timer_restart) != 0)
		lastTimestamp = 0;

	continuousTime += info.paused_simulation_time - lastTimestamp;
	lastTimestamp = info.paused_simulation_time;

	map->data.time = static_cast<std::uint32_t>(continuousTime);
	map->data.cruiseControl = map->data.cruiseControlSpeed > 0.0f;
}

} // namespace

/******* Functions that the game calls, see scssdk_telemetry.h *******/

SCSAPI_RESULT scs_telemetry_init(const scs_u32_t version, const scs_telemetry_init_params_t *const params) {
	// The game starts with its latest version and tries older ones until the plugin accepts
	if (version != SCS_TELEMETRY_VERSION_1_01 && version != SCS_TELEMETRY_VERSION_1_00)
		return SCS_RESULT_unsupported;

	const auto &init = *static_cast<const scs_telemetry_init_params_v100_t *>(params);
	gameLog.attach(init.common.log);

	if (!sharedMap.open()) {
		gameLog.error("Could not create the shared memory for the telemetry");
		return SCS_RESULT_generic_error;
	}

	hasLastTimestamp = false;
	lastTimestamp = 0;
	continuousTime = 0;

	Data &data = sharedMap.get()->data;
	data.paused = 1;
	data.gameVersionMajor = SCS_GET_MAJOR_VERSION(init.common.game_version);
	data.gameVersionMinor = SCS_GET_MINOR_VERSION(init.common.game_version);
	data.truckIdOffset = offsetof(Map, truckId);
	data.cargoAccessoryIdOffset = offsetof(Map, cargoAccessoryId);
	data.fuelRange = kUnknownRange;
	data.nextRestStop = kUnknownRestStop;

	const bool eventsRegistered =
		init.register_for_event(SCS_TELEMETRY_EVENT_frame_start, onFrameStart, nullptr) == SCS_RESULT_ok &&
		init.register_for_event(SCS_TELEMETRY_EVENT_paused, onPauseChanged, nullptr) == SCS_RESULT_ok &&
		init.register_for_event(SCS_TELEMETRY_EVENT_started, onPauseChanged, nullptr) == SCS_RESULT_ok &&
		init.register_for_event(SCS_TELEMETRY_EVENT_configuration, onConfiguration, nullptr) == SCS_RESULT_ok;

	if (!eventsRegistered) {
		gameLog.error("Could not register for the game events");
		sharedMap.close();
		return SCS_RESULT_generic_error;
	}

	registerChannels(init, data);

	data.pluginRevision = kRevision;

	char revision[16];
	std::snprintf(revision, sizeof(revision), "%u", static_cast<unsigned>(kRevision));
	gameLog.message("Telemetry is ready, revision ", revision);
	return SCS_RESULT_ok;
}

SCSAPI_VOID scs_telemetry_shutdown(void) {
	sharedMap.close();
}
