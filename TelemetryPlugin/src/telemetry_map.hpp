// Layout of the memory that the plugin shares with the button box.
//
// The C# side of this is EuroTruckSimulatorTelemetry/Data/Reader/Ets2TelemetryStructure.cs. Both have to match
// byte by byte, so never move, resize or remove a field. New fields go to the end, together with a new revision.
#pragma once

#include <cstddef>
#include <cstdint>

namespace telemetry {

inline constexpr wchar_t kMapName[] = L"Local\\Ets2TelemetryServer";

// Funbit's versions end at 10
inline constexpr std::uint32_t kRevision = 12;

inline constexpr std::size_t kStringSize = 64;
using String = char[kStringSize];

struct Vector {
	float x, y, z;
};

struct Placement {
	Vector position;
	Vector rotation; // heading, pitch, roll
};

struct Data {
	std::uint32_t time;
	std::uint32_t paused;

	std::uint32_t pluginRevision; // 0 while no game is connected
	std::uint32_t gameVersionMajor;
	std::uint32_t gameVersionMinor;

	bool unusedEngineEnabled;
	bool trailerAttached;

	float speed;
	Vector acceleration;
	Placement placement;

	std::int32_t gear;
	std::uint32_t forwardGears;
	std::int32_t unusedGearRanges;
	std::int32_t unusedGearRangeActive;

	float engineRpm;
	float engineRpmMax;

	float fuel;
	float fuelCapacity;
	float unusedFuelRate;
	float fuelAverageConsumption;

	float userSteer;
	float userThrottle;
	float userBrake;
	float userClutch;

	float gameSteer;
	float gameThrottle;
	float gameBrake;
	float gameClutch;

	float unusedTruckWeight;
	float unusedTrailerWeight;

	// Position and length of the two ids at the end of the map
	std::uint32_t truckIdOffset;
	std::uint32_t truckIdLength;
	std::uint32_t cargoAccessoryIdOffset;
	std::uint32_t cargoAccessoryIdLength;

	std::uint32_t gameTime; // in minutes
	std::uint32_t reverseGears;

	float cargoMass;
	String cargoId;
	String cargoName;

	std::int32_t jobIncome;
	std::uint32_t jobDeliveryTime;
	String jobSourceCity;
	String jobDestinationCity;
	String jobSourceCompany;
	String jobDestinationCompany;

	std::uint32_t retarderLevel;
	std::uint32_t shifterSlot;
	std::int32_t unusedShifterToggle;
	std::int32_t unused;

	bool cruiseControl;
	bool wipers;
	bool parkingBrake;
	bool motorBrake;
	bool electricEnabled;
	bool engineEnabled;

	bool blinkerLeftActive;
	bool blinkerRightActive;
	bool blinkerLeftOn;
	bool blinkerRightOn;

	bool lightsParking;
	bool lightsBeamLow;
	bool lightsBeamHigh;
	std::uint32_t lightsAuxFront;
	std::uint32_t lightsAuxRoof;
	bool lightsBeacon;
	bool lightsBrake;
	bool lightsReverse;

	bool batteryVoltageWarning;
	bool airPressureWarning;
	bool airPressureEmergency;
	bool adblueWarning;
	bool oilPressureWarning;
	bool waterTemperatureWarning;

	float airPressure;
	float brakeTemperature;
	bool fuelWarning;
	bool unusedFuelWarning[3]; // the reader takes the four bytes as one number
	float adblue;
	float adblueAverageConsumption;
	float oilPressure;
	float oilTemperature;
	float waterTemperature;
	float batteryVoltage;
	float dashboardBacklight;
	float wearEngine;
	float wearTransmission;
	float wearCabin;
	float wearChassis;
	float wearWheels;
	float wearTrailer;
	float odometer;
	float cruiseControlSpeed;

	String truckMake;
	String truckMakeId;
	String truckModel;

	float fuelWarningFactor;
	float adblueCapacity;
	float airPressureWarningValue;
	float airPressureEmergencyValue;
	float oilPressureWarningValue;
	float waterTemperatureWarningValue;
	float batteryVoltageWarningValue;

	std::uint32_t retarderStepCount;

	Vector cabinPosition;
	Vector headPosition;
	Vector hookPosition;

	char shifterType[16];

	float localScale;
	std::int32_t nextRestStop; // in minutes, the lowest possible number while it is unknown (since revision 12)
	Placement trailerPlacement;

	std::int32_t displayedGear;
	float navigationDistance;
	float navigationTime;
	float navigationSpeedLimit;

	// Revision 11
	float fuelRange; // in km, as estimated by the game. Negative while the game has no estimate

	// Revision 12
	bool differentialLock;
	bool liftAxle;
	bool trailerLiftAxle;
	bool unusedRevision12;
	float wearTrailerBody;
	float wearTrailerWheels;
	float cargoDamage;
};

inline constexpr std::size_t kMapSize = 16 * 1024;
inline constexpr std::size_t kIdsOffset = 15 * 1024;

struct Map {
	Data data;
	unsigned char reserved[kIdsOffset - sizeof(Data)];
	String truckId;
	String cargoAccessoryId;
	unsigned char tail[kMapSize - kIdsOffset - 2 * kStringSize];
};

static_assert(sizeof(bool) == 1);
static_assert(offsetof(Data, pluginRevision) == 8);
static_assert(offsetof(Data, trailerAttached) == 21);
static_assert(offsetof(Data, speed) == 24);
static_assert(offsetof(Data, fuel) == 88);
static_assert(offsetof(Data, gameTime) == 160);
static_assert(offsetof(Data, retarderLevel) == 564);
static_assert(offsetof(Data, lightsAuxFront) == 596);
static_assert(offsetof(Data, airPressure) == 616);
static_assert(offsetof(Data, truckMake) == 688);
static_assert(offsetof(Data, fuelWarningFactor) == 880);
static_assert(offsetof(Data, displayedGear) == 996);
static_assert(offsetof(Data, fuelRange) == 1012);
static_assert(offsetof(Data, differentialLock) == 1016);
static_assert(offsetof(Data, cargoDamage) == 1028);
static_assert(offsetof(Map, truckId) == kIdsOffset);
static_assert(sizeof(Map) == kMapSize);

} // namespace telemetry
