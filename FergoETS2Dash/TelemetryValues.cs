using System;
using System.Collections.Generic;
using System.Linq;
using Ets.Telemetry.Server.Data;
using Ets.Telemetry.Server.Helpers;

namespace FergoETS2Dash {
	//Turns the telemetry of the game into the values that the client shows
	public static class TelemetryValues {
		const string Unknown = "--";
		const int RestWarningMinutes = 60;

		//The names of the values are the ids of the elements in index.html, except for:
		//  0, 1, 2...  state of a lamp, used by the "telemetry" number of the buttons in the template
		//  warn_x      1 if the element with the id x has to be highlighted
		//  game, job   1 if the game is running, or if there is a job
		//arrivalSeconds: real time until the destination, if known
		public static Dictionary<string, string> Create(IEts2TelemetryData data, double? arrivalSeconds = null) {
			Dictionary<string, string> values = new Dictionary<string, string>();

			AddFlag(values, "game", data != null);
			AddLamps(values, data?.Truck);

			if (data != null) {
				AddTruck(values, data);
				AddJob(values, data);
				AddArrival(values, data, arrivalSeconds);
				AddDamage(values, data);
			}

			return values;
		}

		private static void AddLamps(Dictionary<string, string> values, IEts2Truck truck) {
			//The order must match the list of the template tool (frmTemplate.cs)
			bool[] lamps = truck == null ? new bool[28] : new[] {
				truck.CruiseControlOn,
				truck.WipersOn,
				truck.ParkBrakeOn,
				truck.MotorBrakeOn,
				truck.EngineOn,
				truck.ElectricOn,
				truck.BlinkerLeftActive,
				truck.BlinkerRightActive,
				truck.BlinkerLeftOn,
				truck.BlinkerRightOn,
				truck.LightsParkingOn,
				truck.LightsBeamLowOn,
				truck.LightsBeamHighOn && truck.LightsBeamLowOn,
				truck.LightsAuxFrontOn,
				truck.LightsAuxRoofOn,
				truck.LightsBeaconOn,
				truck.LightsBrakeOn,
				truck.LightsReverseOn,
				truck.BatteryVoltageWarningOn,
				truck.AirPressureWarningOn,
				truck.AirPressureEmergencyOn,
				truck.AdblueWarningOn,
				truck.OilPressureWarningOn,
				truck.WaterTemperatureWarningOn,
				truck.BlinkerLeftOn && truck.BlinkerRightOn,
				truck.DifferentialLockOn,
				truck.LiftAxleOn,
				truck.TrailerLiftAxleOn
			};

			for (int i = 0; i < lamps.Length; i++)
				AddFlag(values, i.ToString(), lamps[i]);
		}

		private static void AddTruck(Dictionary<string, string> values, IEts2TelemetryData data) {
			IEts2Truck truck = data.Truck;
			double speed = Math.Round(truck.Speed);
			int limit = data.Navigation.SpeedLimit;

			values["data_speed"] = speed.ToString("N0");
			values["data_limit"] = limit.ToString("N0");
			AddFlag(values, "warn_data_speed", limit > 0 && speed > limit);

			values["data_cruise"] = truck.CruiseControlSpeed.ToString("N0");
			values["data_oilp"] = truck.OilPressure.ToString("N0") + " psi";
			values["data_oilt"] = truck.OilTemperature.ToString("N0") + " ºC";
			values["data_watert"] = truck.WaterTemperature.ToString("N0") + " ºC";
			values["data_airpr"] = truck.AirPressure.ToString("N0") + " psi";

			values["data_fuel"] = truck.Fuel.ToString("N0") + " / " + truck.FuelCapacity.ToString("N0") + " liters";

			//The distance to the destination is shown only when the fuel isn't enough for it
			double range = truck.FuelRange;
			double route = data.Navigation.EstimatedDistance / 1000.0;
			bool isRangeTooShort = range >= 0 && range < route;

			values["data_range"] = range < 0 ? Unknown + " km left" :
				isRangeTooShort ? range.ToString("N0") + " / " + route.ToString("N0") + " km" :
				range.ToString("N0") + " km left";
			AddFlag(values, "warn_data_range", isRangeTooShort || truck.FuelWarningOn);

			values["info_adblue"] = truck.AdblueCapacity > 0 ?
				truck.Adblue.ToString("N0") + " / " + truck.AdblueCapacity.ToString("N0") + " liters" : Unknown;
			AddFlag(values, "warn_info_adblue", truck.AdblueWarningOn);

			int? rest = data.Game.MinutesToRestStop;
			values["info_rest"] = rest == null ? Unknown : rest < 0 ? "overdue" : FormatMinutes(rest.Value);
			AddFlag(values, "warn_info_rest", rest <= RestWarningMinutes);
		}

		private static void AddJob(Dictionary<string, string> values, IEts2TelemetryData data) {
			IEts2Job job = data.Job;
			IEts2Navigation navigation = data.Navigation;

			bool hasJob = job.DestinationCity != "";
			AddFlag(values, "job", hasJob);

			bool hasRoute = navigation.EstimatedDistance > 0;
			double travelMinutes = ToMinutes(navigation.EstimatedTime);
			values["job_distance"] = hasRoute ? (navigation.EstimatedDistance / 1000.0).ToString("N0") + " km" : Unknown;
			values["job_travel"] = "Route advisor: " + (hasRoute && travelMinutes > 0 ? FormatMinutes(travelMinutes) : Unknown);

			if (!hasJob)
				return;

			values["job_from"] = job.SourceCity;
			values["job_from_company"] = job.SourceCompany;
			values["job_to"] = job.DestinationCity;
			values["job_to_company"] = job.DestinationCompany;
			values["job_cargo"] = data.Trailer.Mass > 0 ?
				data.Trailer.Name + ", " + (data.Trailer.Mass / 1000).ToString("N1") + " t" : data.Trailer.Name;
			values["job_income"] = job.Income.ToString("N0") + (Ets2ProcessHelper.LastRunningGameName == "ATS" ? " $" : " €");

			double deadline = ToMinutes(job.DeadlineTime);
			double timeLeft = deadline - ToMinutes(data.Game.Time);
			values["job_time"] = deadline <= 0 ? Unknown : timeLeft < 0 ? "late" : FormatMinutes(timeLeft);
			AddFlag(values, "warn_job_time", deadline > 0 && timeLeft < (hasRoute ? travelMinutes : 0));
		}

		//Shown in real time, with the time of the clock at the arrival
		private static void AddArrival(Dictionary<string, string> values, IEts2TelemetryData data, double? arrivalSeconds) {
			bool hasRoute = data.Navigation.EstimatedDistance > 0;
			string text = Unknown;

			if (hasRoute && arrivalSeconds.HasValue) {
				double minutes = Math.Ceiling(arrivalSeconds.Value / 60);
				string arrivalTime = DateTime.Now.AddSeconds(arrivalSeconds.Value).ToString("HH:mm");
				text = (minutes < 1 ? "<1m" : FormatMinutes(minutes)) + " · " + arrivalTime;
			}

			values["data_eta"] = hasRoute ? text : "no route";
			values["job_eta"] = values["data_eta"];
		}

		private static void AddDamage(Dictionary<string, string> values, IEts2TelemetryData data) {
			IEts2Truck truck = data.Truck;
			IEts2Trailer trailer = data.Trailer;

			values["dmg_engine"] = FormatPercent(truck.WearEngine);
			values["dmg_transmission"] = FormatPercent(truck.WearTransmission);
			values["dmg_cabin"] = FormatPercent(truck.WearCabin);
			values["dmg_chassis"] = FormatPercent(truck.WearChassis);
			values["dmg_wheels"] = FormatPercent(truck.WearWheels);

			//The worst part of the trailer
			values["dmg_trailer"] = trailer.Attached ?
				FormatPercent(new[] { trailer.Wear, trailer.WearBody, trailer.WearWheels }.Max()) : Unknown;
			values["dmg_cargo"] = trailer.Attached ? FormatPercent(trailer.CargoDamage) : Unknown;
		}

		private static void AddFlag(Dictionary<string, string> values, string name, bool isSet) {
			values[name] = isSet ? "1" : "0";
		}

		private static string FormatPercent(float factor) {
			return Math.Round(factor * 100) + " %";
		}

		private static double ToMinutes(DateTime time) {
			return TimeSpan.FromTicks(time.Ticks).TotalMinutes;
		}

		//The two largest units are enough: "2d 4h", "5h 12m", "45m"
		private static string FormatMinutes(double minutes) {
			TimeSpan time = TimeSpan.FromMinutes(Math.Floor(minutes));
			if (time.TotalDays >= 1)
				return (int)time.TotalDays + "d " + time.Hours + "h";
			if (time.TotalHours >= 1)
				return time.Hours + "h " + time.Minutes + "m";
			return time.Minutes + "m";
		}
	}
}
