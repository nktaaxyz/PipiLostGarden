using System.Collections.Generic;
using UnityEngine;

namespace PipiLostGarden
{
    [ExecuteAlways, RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class Level1GardenWalk : MonoBehaviour
    {
        public const float EntryX = 1.542857f;
        public const float EntryZ = -34.1f;
        private Mesh _mesh;

        private void OnEnable()
        {
            var vertices = new List<Vector3>();
            var paving = new List<int>();
            var trim = new List<int>();
            var main = new List<Vector2>
            {
                new(EntryX, EntryZ), new(EntryX, -28), new(2.7f, -22),
                new(EntryX, -17), new(EntryX, -12.3f)
            };
            var fork = new List<Vector2>
            {
                new(-21, 21), new(-21, 18), new(-10.3f, 18), new(-10.3f, -5),
                new(-5, -5), new(-5, -12.3f), new(8, -12.3f),
                new(10, -6), new(15, -6), new(15, 0), new(23.8f, 0)
            };

            var eastBank = new List<Vector2>
            {
                new(27.65f, 0), new(29.3f, 0), new(29.3f, 5), new(28.6f, 10),
                new(29.3f, 16), new(28.8f, 22), new(31.6f, 27)
            };
            Strip(main, 0.005f, false);
            Strip(fork, 0.009f, true);
            Strip(eastBank, 0.009f, true);
            _mesh = new Mesh { name = "Garden paving", hideFlags = HideFlags.DontSave };
            _mesh.SetVertices(vertices);
            _mesh.subMeshCount = 2;
            _mesh.SetTriangles(paving, 0);
            _mesh.SetTriangles(trim, 1);
            _mesh.RecalculateNormals();
            GetComponent<MeshFilter>().sharedMesh = _mesh;

            var tile = Resources.Load<GameObject>("Level2Models/PathStraight");
            Material sand = null, edge = null;
            foreach (var renderer in tile.GetComponentsInChildren<Renderer>(true))
            foreach (var material in renderer.sharedMaterials)
            {
                if (material == null) continue;
                if (material.name == "path" || renderer.name == "Paved_Path") sand = material;
                if (material.name == "path2" || renderer.name == "Stone_Joint_3") edge = material;
            }
            sand ??= tile.GetComponentInChildren<Renderer>(true).sharedMaterial;
            GetComponent<MeshRenderer>().sharedMaterials = new[] { sand, edge ?? sand };

            void Strip(List<Vector2> points, float y, bool branch)
            {
                // Round corners while preserving the gate and bridge endpoints.
                for (int pass = 0; pass < 3; pass++)
                {
                    var smooth = new List<Vector2> { points[0] };
                    for (int i = 1; i < points.Count; i++)
                    {
                        smooth.Add(Vector2.Lerp(points[i - 1], points[i], 0.25f));
                        smooth.Add(Vector2.Lerp(points[i - 1], points[i], 0.75f));
                    }
                    smooth.Add(points[points.Count - 1]);
                    points = smooth;
                }
                for (int i = 0; i < points.Count; i++)
                {
                    Vector2 p = points[i];
                    var tangent = (points[Mathf.Min(i + 1, points.Count - 1)] - points[Mathf.Max(0, i - 1)]).normalized;
                    var right = new Vector3(tangent.y, 0, -tangent.x);
                    float half = branch ? Mathf.Lerp(1.7f, 1f, Mathf.InverseLerp(18, 23.7f, p.x)) : 1.95f;
                    // Match the deck at each end, then ease back down to the grass.
                    float deckDistance = Mathf.Abs(p.x - 25.714286f) - 2f;
                    float height = branch && Mathf.Abs(p.y) < 1f
                        ? Mathf.Lerp(0.074f, y, Mathf.SmoothStep(0f, 1f, deckDistance / 1.35f))
                        : y;
                    if ((i == 0 && p.x < 20f) || p.y > 26f)
                        height = -0.002f;
                    var center = new Vector3(p.x, height, p.y);
                    var shoulder = new Vector3(p.x, -0.012f, p.y);
                    int row = vertices.Count;
                    vertices.Add(shoulder - right * (half + 0.22f));
                    vertices.Add(center - right * (half - 0.12f));
                    vertices.Add(center + right * (half - 0.12f));
                    vertices.Add(shoulder + right * (half + 0.22f));
                    if (i == 0) continue;
                    for (int j = 0; j < 3; j++)
                    {
                        int k = row + j;
                        var triangles = j == 1 ? paving : trim;
                        triangles.AddRange(new[] { k - 4, k, k + 1, k - 4, k + 1, k - 3 });
                    }
                }
            }
        }

        private void OnDisable()
        {
            if (_mesh == null) return;
            if (Application.isPlaying) Destroy(_mesh);
            else DestroyImmediate(_mesh);
        }
    }
}
