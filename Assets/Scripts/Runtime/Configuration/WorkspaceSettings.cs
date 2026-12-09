using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;
using MotionCommotion.Core;

namespace MotionCommotion
{
    [System.Serializable]
    public sealed class SimulationBudgetSettings
    {
        [Min(.001f)]
        [SerializeField, FormerlySerializedAs("BaseSeconds")]
        [Tooltip(
            "Observation allowance in seconds before adding the per-block allowance and Wait durations.")]
        private float baseSeconds = 5;
        public float BaseSeconds => baseSeconds;
        [Min(0)]
        [SerializeField, FormerlySerializedAs("SecondsPerBlock")]
        [Tooltip("Additional observation seconds per executable block.")]
        private float secondsPerBlock = 1;
        public float SecondsPerBlock => secondsPerBlock;
        [Min(.001f)]
        [SerializeField, FormerlySerializedAs("MaximumObservationSeconds")]
        [Tooltip("Cap for base plus per-block observation time. Wait durations are added afterward.")]
        private float maximumObservationSeconds = 60;
        public float MaximumObservationSeconds => maximumObservationSeconds;
        public SimulationBudgetSettings(float baseSeconds = 5, float secondsPerBlock = 1,
                                        float maximumObservationSeconds = 60)
        {
            this.baseSeconds = baseSeconds;
            this.secondsPerBlock = secondsPerBlock;
            this.maximumObservationSeconds = maximumObservationSeconds;
        }
    }
    [CreateAssetMenu(menuName = "Motion Commotion/Workspace settings")]
    public sealed class WorkspaceSettings : ScriptableObject
    {
        [Min(.001f)]
        [SerializeField, FormerlySerializedAs("SimulationStep")]
        [Tooltip("Physics step in seconds. Supported range: 0.001 to 1.")]
        private float simulationStep = .02f;
        public float SimulationStep => simulationStep;
        [Range(1, 100)]
        [SerializeField, FormerlySerializedAs("MaximumSpeed")]
        [Tooltip("Ball speed limit in meters per second. Large valid equation inputs remain unchanged.")]
        private float maximumSpeed = 100;
        public float MaximumSpeed => maximumSpeed;
        [Min(.001f)]
        [SerializeField, FormerlySerializedAs("StartingMass")]
        [Tooltip("Initial shared ball mass in kilograms.")]
        private float startingMass = 1;
        public float StartingMass => startingMass;
        [Min(0)]
        [SerializeField, FormerlySerializedAs("StartingGravity")]
        [Tooltip("Initial downward gravitational acceleration in meters per second squared.")]
        private float startingGravity = 9.81f;
        public float StartingGravity => startingGravity;
        [SerializeField, FormerlySerializedAs("StartingVelocity")]
        [Tooltip("Initial horizontal and vertical velocity in meters per second.")]
        private Vector2 startingVelocity;
        public Vector2 StartingVelocity => startingVelocity;
        [SerializeField, FormerlySerializedAs("SimulationBudget")]
        private SimulationBudgetSettings simulationBudget = new SimulationBudgetSettings();
        public SimulationBudgetSettings SimulationBudget => simulationBudget;
        [SerializeField, FormerlySerializedAs("Palette")]
        private PaletteDefinition[] palette;
        public IReadOnlyList<PaletteDefinition> Palette => palette;
        [SerializeField, FormerlySerializedAs("FormulaColor")]
        private Color formulaColor = new Color(.91f, .93f, .94f);
        public Color FormulaColor => formulaColor;
        [SerializeField, FormerlySerializedAs("Font")]
        [Tooltip("Font for dynamic equation text. Fixed menus use their authored Text fonts.")]
        private Font font;
        public Font Font => font;
    }
}
