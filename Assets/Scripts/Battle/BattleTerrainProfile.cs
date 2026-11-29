using System;
using UnityEngine;

namespace BurstDuel.Battle
{
    public sealed class BattleTerrainProfile
    {
        private readonly float[] sampleHeights;
        private readonly float surfaceOffset;
        private readonly float bottomY;

        private BattleTerrainProfile(
            int seed,
            float startX,
            float endX,
            float surfaceOffset,
            float bottomY,
            float[] heights)
        {
            Seed = seed;
            StartX = startX;
            EndX = endX;
            this.surfaceOffset = surfaceOffset;
            this.bottomY = bottomY;
            sampleHeights = heights;
        }

        public int Seed { get; }
        public float StartX { get; }
        public float EndX { get; }
        public int SampleCount => sampleHeights.Length;
        public float BottomY => bottomY;

        public static BattleTerrainProfile CreateRandom(BattleTerrainProfileConfig config, int seed)
        {
            BattleTerrainProfileConfig safeConfig = config ?? new BattleTerrainProfileConfig();
            float startX = Mathf.Min(safeConfig.startX, safeConfig.endX);
            float endX = Mathf.Max(safeConfig.startX, safeConfig.endX);
            if (Mathf.Abs(endX - startX) < 0.01f)
            {
                endX = startX + 1f;
            }

            float minY = Mathf.Min(safeConfig.minCharacterY, safeConfig.maxCharacterY);
            float maxY = Mathf.Max(safeConfig.minCharacterY, safeConfig.maxCharacterY);
            float baseY = Mathf.Clamp(safeConfig.baseCharacterY, minY, maxY);
            int sampleCount = Mathf.Clamp(safeConfig.sampleCount, 17, 97);
            float range = Mathf.Max(0.1f, maxY - minY);
            System.Random random = new System.Random(seed);
            float[] heights = new float[sampleCount];
            // Irregular, continuous high/low terrain across the ENTIRE field (no
            // envelope). Multi-octave value noise produces dense, closely-packed
            // random mounds and dips. Each octave samples its own lattice so the
            // high-frequency detail doesn't collapse at the field edges — the
            // terrain stays bumpy right up to both spawn sides.
            int octaves = 4;
            // Base frequency measured in full "bumps" across the field. Higher =
            // denser ridges/gullies. ~9..13 keeps the whole map (including the
            // edges) rolling without leaving flat shoulders.
            float baseFrequency = Mathf.Lerp(9f, 13f, (float)random.NextDouble());
            float persistence = 0.55f;

            // First pass: raw noise, track min/max for normalisation.
            float[] raw = new float[sampleCount];
            float rawMin = float.MaxValue;
            float rawMax = float.MinValue;
            for (int i = 0; i < sampleCount; i++)
            {
                float normalized = sampleCount <= 1 ? 0f : (float)i / (sampleCount - 1);
                float amplitude = 1f;
                float frequency = baseFrequency;
                float value = 0f;
                for (int octave = 0; octave < octaves; octave++)
                {
                    float scaled = normalized * frequency;
                    int left = Mathf.FloorToInt(scaled);
                    int right = left + 1;
                    float blend = scaled - left;
                    float smooth = blend * blend * (3f - 2f * blend); // smoothstep

                    float a = Hash01(seed, octave, left);
                    float b = Hash01(seed, octave, right);
                    value += (a + (b - a) * smooth) * amplitude;
                    amplitude *= persistence;
                    frequency *= 2f;
                }

                raw[i] = value;
                rawMin = Mathf.Min(rawMin, raw[i]);
                rawMax = Mathf.Max(rawMax, raw[i]);
            }

            // Second pass: normalise so the noise spans the full requested range
            // (peaks reach maxY, troughs reach minY) with no envelope taper.
            float rawSpan = Mathf.Max(0.001f, rawMax - rawMin);
            for (int i = 0; i < sampleCount; i++)
            {
                float t = (raw[i] - rawMin) / rawSpan;  // 0..1
                float signed = t * 2f - 1f;             // -1..1
                float candidate = baseY + signed * (range * 0.5f);

                heights[i] = Mathf.Clamp(candidate, minY, maxY);
            }

            return new BattleTerrainProfile(
                seed,
                startX,
                endX,
                safeConfig.surfaceOffset,
                safeConfig.bottomY,
                heights);
        }

        /// <summary>
        /// Deterministic pseudo-random value in [-1, 1] for a given (seed, octave,
        /// lattice index). Using a hash instead of a shared System.Random lets each
        /// octave sample an effectively infinite lattice, so high frequencies don't
        /// clamp to a single edge value (which flattened the field edges before).
        /// </summary>
        private static float Hash01(int seed, int octave, int index)
        {
            unchecked
            {
                int h = seed;
                h = h * 374761393 + octave * 668265263;
                h = (h ^ (h >> 13)) * 1274126177;
                h = (int)(h * 374761393 + (long)index * 2246822519L);
                h = (h ^ (h >> 13)) * 1274126177;
                h = h ^ (h >> 16);
                return (float)(h & 0x7FFFFFFF) / (float)0x7FFFFFFF * 2f - 1f;
            }
        }

        public float GetSampleCharacterY(int index)
        {
            int safeIndex = Mathf.Clamp(index, 0, sampleHeights.Length - 1);
            return sampleHeights[safeIndex];
        }

        public float GetSampleSurfaceY(int index)
        {
            return GetSampleCharacterY(index) + surfaceOffset;
        }

        public float SampleCharacterY(float x)
        {
            if (sampleHeights.Length == 0) return 0f;
            if (x <= StartX) return sampleHeights[0];
            if (x >= EndX) return sampleHeights[sampleHeights.Length - 1];

            float normalized = Mathf.InverseLerp(StartX, EndX, x);
            float scaledIndex = normalized * (sampleHeights.Length - 1);
            int lowerIndex = Mathf.FloorToInt(scaledIndex);
            int upperIndex = Mathf.Min(lowerIndex + 1, sampleHeights.Length - 1);
            float blend = scaledIndex - lowerIndex;
            return Mathf.Lerp(
                sampleHeights[lowerIndex],
                sampleHeights[upperIndex],
                blend);
        }

        public float SampleSurfaceY(float x)
        {
            return SampleCharacterY(x) + surfaceOffset;
        }

        public Vector2 SampleSurfaceNormal(float x)
        {
            const float sampleDistance = 0.05f;
            float leftY = SampleSurfaceY(x - sampleDistance);
            float rightY = SampleSurfaceY(x + sampleDistance);
            float slope = (rightY - leftY) / (sampleDistance * 2f);
            return new Vector2(-slope, 1f).normalized;
        }

        public Vector2 GetSamplePoint(int index)
        {
            int safeIndex = Mathf.Clamp(index, 0, sampleHeights.Length - 1);
            float normalized = sampleHeights.Length <= 1
                ? 0f
                : (float)safeIndex / (sampleHeights.Length - 1);
            float x = Mathf.Lerp(StartX, EndX, normalized);
            return new Vector2(x, GetSampleSurfaceY(safeIndex));
        }
    }
}
