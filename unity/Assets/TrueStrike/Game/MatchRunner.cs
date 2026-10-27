using System;
using System.Collections.Generic;
using TrueStrike.Core;
using UnityEngine;

namespace TrueStrike.Game
{
    /// <summary>
    /// Runs the combat simulation at a fixed 60 frames per second, whatever the screen's frame
    /// rate, and passes each frame's events on to the views, sound and match log.
    /// </summary>
    public sealed class MatchRunner : MonoBehaviour
    {
        const double SecondsPerFrame = 1.0 / Tuning.FramesPerSecond;
        const int MaxFramesPerUpdate = 8;
        const int RecentEventCount = 8;

        public FormId Player1Form = FormId.Heron;
        public FormId Player2Form = FormId.Tiger;
        public int CleanHitsToWin = 1;

        public readonly IInputSource[] Inputs = new IInputSource[2];

        public Simulation Sim { get; private set; }
        public MatchState State { get; private set; }
        public MatchState PreviousState { get; private set; }

        /// <summary>How far the screen is between the previous and current simulation frame, 0 to 1.</summary>
        public float Blend { get; private set; }

        public readonly List<MatchEvent> RecentEvents = new List<MatchEvent>();

        public event Action<MatchEvent> EventRaised;
        public event Action MatchRestarted;

        double _accumulator;

        void Awake()
        {
            Restart();
        }

        public void Restart()
        {
            Sim = new Simulation(new MatchConfig { CleanHitsToWin = CleanHitsToWin });
            State = Sim.CreateMatch(Player1Form, Player2Form);
            PreviousState = State.Clone();
            RecentEvents.Clear();
            _accumulator = 0;
            MatchRestarted?.Invoke();
        }

        void Update()
        {
            for (int i = 0; i < 2; i++) Inputs[i]?.Poll();

            _accumulator += Math.Min(Time.deltaTime, 0.25);
            int steps = 0;
            while (_accumulator >= SecondsPerFrame && steps < MaxFramesPerUpdate)
            {
                StepOnce();
                _accumulator -= SecondsPerFrame;
                steps++;
            }
            if (steps == MaxFramesPerUpdate) _accumulator = 0;
            Blend = (float)(_accumulator / SecondsPerFrame);
        }

        void StepOnce()
        {
            PreviousState = State.Clone();
            var input0 = Inputs[0] != null ? Inputs[0].Consume(State, 0) : default(InputFrame);
            var input1 = Inputs[1] != null ? Inputs[1].Consume(State, 1) : default(InputFrame);
            Sim.Step(State, input0, input1);

            foreach (var e in Sim.Events)
            {
                RecentEvents.Add(e);
                if (RecentEvents.Count > RecentEventCount) RecentEvents.RemoveAt(0);
                EventRaised?.Invoke(e);
            }
        }

        /// <summary>Converts a simulation position in millimetres to a world position in metres.</summary>
        public static Vector3 ToWorld(Vec2 p)
        {
            return new Vector3(p.X / 1000f, 0f, p.Z / 1000f);
        }

        public static Vector3 ToWorldDirection(Vec2 unit)
        {
            return new Vector3(unit.X, 0f, unit.Z).normalized;
        }
    }
}
