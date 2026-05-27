using System.Collections.Generic;
using UnityEngine;

namespace AIGame.Tetris
{
    public enum RuntimeMapElementType
    {
        Pillar,
        SpikePillar,
        Vortex,
        SpeedZone,
        BounceWall,
        BlackHole,
        SlowZone,
        IceZone,
        BreakableWall
    }

    public sealed class RuntimeMapElementDefinition
    {
        public RuntimeMapElementDefinition(string id, RuntimeMapElementType type, Vector2 position, Vector2 size, float rotationDegrees = 0f, float strength = 1f, bool clockwise = true)
        {
            Id = id;
            Type = type;
            Position = position;
            Size = size;
            RotationDegrees = rotationDegrees;
            Strength = strength;
            Clockwise = clockwise;
        }

        public string Id { get; }

        public RuntimeMapElementType Type { get; }

        public Vector2 Position { get; }

        public Vector2 Size { get; }

        public float RotationDegrees { get; }

        public float Strength { get; }

        public bool Clockwise { get; }
    }

    public sealed class PrototypeMapDefinition
    {
        public PrototypeMapDefinition(string id, string displayName, string summary, Color backgroundColor, Color wallColor, Color lineColor, IReadOnlyList<float> spawnYPositions, IReadOnlyList<RuntimeMapElementDefinition> elements)
        {
            Id = id;
            DisplayName = displayName;
            Summary = summary;
            BackgroundColor = backgroundColor;
            WallColor = wallColor;
            LineColor = lineColor;
            SpawnYPositions = spawnYPositions;
            PlayerSpawnPositions = null;
            AiSpawnPositions = null;
            Elements = elements;
        }

        public PrototypeMapDefinition(string id, string displayName, string summary, Color backgroundColor, Color wallColor, Color lineColor, IReadOnlyList<float> spawnYPositions, IReadOnlyList<Vector2> playerSpawnPositions, IReadOnlyList<Vector2> aiSpawnPositions, IReadOnlyList<RuntimeMapElementDefinition> elements)
        {
            Id = id;
            DisplayName = displayName;
            Summary = summary;
            BackgroundColor = backgroundColor;
            WallColor = wallColor;
            LineColor = lineColor;
            SpawnYPositions = spawnYPositions;
            PlayerSpawnPositions = playerSpawnPositions;
            AiSpawnPositions = aiSpawnPositions;
            Elements = elements;
        }

        public string Id { get; }

        public string DisplayName { get; }

        public string Summary { get; }

        public Color BackgroundColor { get; }

        public Color WallColor { get; }

        public Color LineColor { get; }

        public IReadOnlyList<float> SpawnYPositions { get; }

        public IReadOnlyList<Vector2> PlayerSpawnPositions { get; }

        public IReadOnlyList<Vector2> AiSpawnPositions { get; }

        public IReadOnlyList<RuntimeMapElementDefinition> Elements { get; }

        public Vector2 GetSpawnPosition(int teamIndex, int slotIndex)
        {
            var explicitPositions = teamIndex == 0 ? PlayerSpawnPositions : AiSpawnPositions;
            if (explicitPositions != null && explicitPositions.Count > slotIndex)
            {
                return explicitPositions[slotIndex];
            }

            var x = teamIndex == 0
                ? ArenaBuilder.ArenaRect.xMin + (slotIndex == 1 ? 2f : 1.45f)
                : ArenaBuilder.ArenaRect.xMax - (slotIndex == 1 ? 2f : 1.45f);
            return new Vector2(x, SpawnYPositions[slotIndex]);
        }
    }
}
