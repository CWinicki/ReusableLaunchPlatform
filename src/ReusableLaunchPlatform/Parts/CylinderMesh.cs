using System;
using System.Collections.Generic;
using UnityEngine;

namespace ReusableLaunchPlatform
{
    /// <summary>
    /// A cylinder, optionally ending in a fairing-like nose, skinned with repeats of one panel from
    /// a stock fairing texture. Submesh 0 is the side and submesh 1 the two ends.
    /// </summary>
    internal static class CylinderMesh
    {
        private const int Sides = 24;

        // The outer skin occupies the left half of the stock fairing textures.
        private const float PanelLeft = 0.005f, PanelRight = 0.49f, PanelBottom = 0.01f, PanelTop = 0.99f;

        // Panels are about this tall (metres) and this wide relative to their height.
        private const float PanelHeight = 2f, PanelAspect = 0.6f;

        // The nose curves in like a fairing and stops at a small flat tip. More than a few rings
        // would exceed the face limit of a convex collider.
        private const int NoseRings = 5;
        private const float TipRadius = 0.08f, NoseCurve = 1.6f;

        // Numbers of panels around that divide the sides evenly.
        private static readonly int[] Columns = { 2, 3, 4, 6, 8, 12 };

        /// <summary>A circle around the axis, and how fast the radius there changes with height.</summary>
        private struct Ring
        {
            public float Y, Radius, Slope, V;
        }

        /// <param name="noseLength">How much of the height, from the top, is nose.</param>
        public static Mesh Build(float radius, float height, float noseLength)
        {
            noseLength = Mathf.Clamp(noseLength, 0f, height);
            float body = height - noseLength, bottom = -height / 2f;

            // Pairs of rings, each pair being one band of the side.
            var bands = new List<(Ring lower, Ring upper)>();
            if (body > 0.001f)
            {
                int rows = Mathf.Max(1, Mathf.RoundToInt(body / PanelHeight));
                for (int row = 0; row < rows; row++)
                    bands.Add((
                        new Ring { Y = bottom + body * row / rows, Radius = radius, V = PanelBottom },
                        new Ring { Y = bottom + body * (row + 1) / rows, Radius = radius, V = PanelTop }));
            }
            if (noseLength > 0.001f)
                for (int i = 0; i < NoseRings; i++)
                    bands.Add((Nose(i), Nose(i + 1)));

            Ring Nose(int index)
            {
                float t = index / (float)NoseRings;
                return new Ring
                {
                    Y = bottom + body + noseLength * t,
                    Radius = radius * (1f - (1f - TipRadius) * Mathf.Pow(t, NoseCurve)),
                    Slope = -radius * (1f - TipRadius) * NoseCurve * Mathf.Pow(t, NoseCurve - 1f) / noseLength,
                    V = Mathf.Lerp(PanelBottom, PanelTop, t),
                };
            }

            float panel = body > 0.001f ? body / Mathf.Max(1, Mathf.RoundToInt(body / PanelHeight)) : noseLength;
            float wanted = 2f * Mathf.PI * radius / (panel * PanelAspect);
            int columns = Columns[0];
            foreach (int option in Columns)
                if (Mathf.Abs(option - wanted) < Mathf.Abs(columns - wanted)) columns = option;
            int sidesPerPanel = Sides / columns;

            int sideVertices = bands.Count * Sides * 4;
            var vertices = new Vector3[sideVertices + 2 * (Sides + 1)];
            var normals = new Vector3[vertices.Length];
            var uv = new Vector2[vertices.Length];
            var side = new int[bands.Count * Sides * 6];
            var ends = new int[2 * Sides * 3];

            var around = new Vector3[Sides];
            for (int i = 0; i < Sides; i++)
            {
                float angle = i * 2f * Mathf.PI / Sides;
                around[i] = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
            }

            // Every face has its own four vertices, so panels can restart without smearing.
            for (int band = 0; band < bands.Count; band++)
                for (int i = 0; i < Sides; i++)
                {
                    int face = band * Sides + i, v = face * 4, next = (i + 1) % Sides;
                    float left = Mathf.Lerp(PanelLeft, PanelRight, (i % sidesPerPanel) / (float)sidesPerPanel);
                    float right = Mathf.Lerp(PanelLeft, PanelRight, (i % sidesPerPanel + 1) / (float)sidesPerPanel);
                    Ring lower = bands[band].lower, upper = bands[band].upper;

                    Put(v, upper, around[i], left);
                    Put(v + 1, upper, around[next], right);
                    Put(v + 2, lower, around[i], left);
                    Put(v + 3, lower, around[next], right);

                    Array.Copy(new[] { v, v + 1, v + 2, v + 1, v + 3, v + 2 }, 0, side, face * 6, 6);
                }

            for (int end = 0; end < 2; end++)
            {
                Vector3 up = end == 0 ? Vector3.up : Vector3.down;
                Vector3 centre = up * (height / 2f);
                float endRadius = end == 0 && noseLength > 0.001f ? radius * TipRadius : radius;
                int first = sideVertices + end * (Sides + 1), middle = first + Sides;
                Set(middle, centre, up, 0.5f, 0.5f);
                for (int i = 0; i < Sides; i++)
                {
                    // The cap texture is inset to keep its scratched border out of sight.
                    Set(first + i, centre + around[i] * endRadius, up, 0.5f + around[i].x * 0.4f, 0.5f + around[i].z * 0.4f);
                    int next = first + (i + 1) % Sides;
                    int[] face = end == 0
                        ? new[] { middle, next, first + i }
                        : new[] { middle, first + i, next };
                    Array.Copy(face, 0, ends, (end * Sides + i) * 3, 3);
                }
            }

            var mesh = new Mesh { vertices = vertices, normals = normals, uv = uv, subMeshCount = 2 };
            mesh.SetTriangles(side, 0);
            mesh.SetTriangles(ends, 1);
            mesh.RecalculateBounds();
            return mesh;

            void Put(int index, Ring ring, Vector3 direction, float u) =>
                Set(index, direction * ring.Radius + Vector3.up * ring.Y,
                    new Vector3(direction.x, -ring.Slope, direction.z).normalized, u, ring.V);

            void Set(int index, Vector3 position, Vector3 normal, float u, float v)
            {
                vertices[index] = position;
                normals[index] = normal;
                uv[index] = new Vector2(u, v);
            }
        }
    }
}
