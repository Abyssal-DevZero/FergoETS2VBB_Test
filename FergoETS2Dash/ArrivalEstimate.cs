using System;
using System.Collections.Generic;
using System.Diagnostics;

namespace FergoETS2Dash {
	//Estimates the real time until the destination, from how fast the remaining distance of the route shrank during the
	//last seconds. The route advisor of the game only estimates the in-game time, which runs much faster than the real
	//time and assumes that the truck drives at the speed limits.
	public class ArrivalEstimate {
		//How far back the estimate looks. A shorter time reacts faster, a longer one is calmer.
		public const double WindowSeconds = 20;

		//Until then the estimate would jump around too much
		const double MinimumSeconds = 5;

		//Slower than this, in km of the route per second, the estimate means nothing (e.g. waiting at traffic lights)
		const double MinimumRate = 0.01;

		//A change of the remaining distance that is faster than driving: a new route, a ferry, a train or a teleport.
		//The trucks reach about 1 km of the route per second at most, the game scales its distances.
		const double MaximumRate = 2;
		const double JumpTolerance = 0.5;

		struct Sample {
			public double Time;
			public double Progress;
		}

		readonly Func<double> clock;
		readonly Queue<Sample> samples = new Queue<Sample>();

		double lastClock;
		double activeTime;
		double progress;
		double lastDistance = -1;
		double lastRate;

		//The clock returns seconds. It can be replaced for tests.
		public ArrivalEstimate(Func<double> clock = null) {
			if (clock == null) {
				Stopwatch stopwatch = Stopwatch.StartNew();
				clock = () => stopwatch.Elapsed.TotalSeconds;
			}
			this.clock = clock;
			lastClock = clock();
		}

		/// <summary>
		/// Seconds until the destination, or null while there is no estimate.
		/// </summary>
		public double? SecondsLeft { get; private set; }

		/// <summary>
		/// Has to be called regularly, several times per second.
		/// </summary>
		/// <param name="distanceKm">Remaining distance of the route, 0 or less without a route.</param>
		public void Update(bool isGameRunning, bool isPaused, double distanceKm) {
			double now = clock();
			double elapsed = now - lastClock;
			lastClock = now;

			if (!isGameRunning || distanceKm <= 0) {
				Reset();
				return;
			}

			//The truck stands still while the game is paused, that time doesn't count
			if (isPaused)
				return;

			activeTime += elapsed;

			if (lastDistance >= 0) {
				double change = lastDistance - distanceKm;

				//A jump hides how far the truck drove meanwhile, so it is assumed to keep its pace
				if (Math.Abs(change) <= MaximumRate * elapsed + JumpTolerance) {
					progress += change;
					lastRate = elapsed > 0 ? change / elapsed : lastRate;
				} else {
					progress += lastRate * elapsed;
				}
			}
			lastDistance = distanceKm;

			samples.Enqueue(new Sample { Time = activeTime, Progress = progress });

			//Keeps the newest sample that is at least as old as the window
			while (samples.Count > 2 && activeTime - SecondOldest().Time >= WindowSeconds)
				samples.Dequeue();

			SecondsLeft = Estimate(distanceKm);
		}

		double? Estimate(double distanceKm) {
			Sample oldest = samples.Peek();
			double span = activeTime - oldest.Time;
			if (span < MinimumSeconds)
				return null;

			double rate = (progress - oldest.Progress) / span;
			return rate >= MinimumRate ? distanceKm / rate : (double?)null;
		}

		Sample SecondOldest() {
			using (Queue<Sample>.Enumerator e = samples.GetEnumerator()) {
				e.MoveNext();
				e.MoveNext();
				return e.Current;
			}
		}

		void Reset() {
			samples.Clear();
			activeTime = 0;
			progress = 0;
			lastDistance = -1;
			lastRate = 0;
			SecondsLeft = null;
		}
	}
}
