using UnityEngine;

namespace PipiLostGarden
{
    public sealed class Level1GardenDecor : MonoBehaviour
    {
        public const float ArchScale = 3f;
        public const float GateScale = 2.2f;
        private void Awake() => Populate();

        public void Populate()
        {
            EnsureWalk();
            EnsureWayside();
            EnsureLandmarks();
            if (transform.Find("GardenMeadows") != null) return;
            var previous = transform.Find("GardenGroves");

            foreach (Transform item in transform)
            {
                string n = item.name;
                if (n.StartsWith("GardenTree") || n == "MagicTree")
                    item.localScale *= previous == null ? 3.5f : 3.5f / 1.8f;
                else if (n.StartsWith("FlowerBorder_") || n.StartsWith("GardenPlanting_") ||
                         n.StartsWith("FlowerClump_") || n.StartsWith("PinkShrub") ||
                         n.StartsWith("Mushroom") || n.StartsWith("RockCluster") ||
                         n.StartsWith("GrassTuft_") || n.StartsWith("Lamp") ||
                         n.StartsWith("FenceNorth") || n == "GardenSignpost" ||
                         n == "FlowerBedFountain")
                    item.localScale *= previous == null ? 2.45f : 2.45f / 1.55f;
#if UNITY_EDITOR
                if (!Application.isPlaying && UnityEditor.PrefabUtility.IsPartOfPrefabInstance(item))
                    UnityEditor.PrefabUtility.RecordPrefabInstancePropertyModifications(item);
#endif
            }

            var groves = new GameObject("GardenMeadows").transform;
            groves.SetParent(transform, false);
            var blossom = Resources.Load<GameObject>("Level2Models/BlossomRoundTree");
            var pine = Resources.Load<GameObject>("Level2Models/TallPineTree");
            var orchard = Resources.Load<GameObject>("Level2Models/TinyOrchardTree");
            var flowers = Resources.Load<GameObject>("Level2Models/MixedFlowerCluster");
            var daisies = Resources.Load<GameObject>("Level2Models/WhiteDaisyCluster");
            var mushrooms = Resources.Load<GameObject>("Level2Models/PastelMushroomPatch");
            var lantern = Resources.Load<GameObject>("Level2Models/GardenLantern");
            var birdhouse = Resources.Load<GameObject>("Level2Models/GardenBirdhouse");
            var meadow = Resources.Load<GameObject>("Level2Models/FlowerGrassPatch");
            var pink = Resources.Load<GameObject>("Level2Models/PinkFlowerCluster");
            var shrub = Resources.Load<GameObject>("Level2Models/FloweringShrub");

            void Place(GameObject prefab, float x, float z, float scale, float yaw) =>
                PlaceProp(groves, prefab, x, z, scale, yaw);

            if (previous != null)
            {
                foreach (Transform plant in previous)
                    plant.localScale *= plant.name.Contains("Tree") ? 1.85f : 1.45f;
            }

            // Frame the perimeter and leave the bridge, entrance and crystal approaches open.
            var centers = new (float x, float z)[]
            {
                (-32, -39), (-22, -39), (-11, -40), (12, -40), (22, -39), (32, -39),
                (-33, -26), (-33, -13), (-33, 8), (-33, 22), (-33, 33),
                (-26, 40), (-16, 40), (-5, 39), (6, 40), (16, 39), (32, 39),
                (33, -30), (33, -20), (33, -6), (33, 13), (33, 21),
                (-15, -31), (-11, -21), (-24, -17), (-18, -7), (-26, 8),
                (-17, 11), (-7, 27), (3, 16), (11, 23), (16, 13), (20, -18),
                (-29, -32), (-19, -23), (-27, -6), (-20, 2), (-31, 16),
                (-28, 36), (-12, 34), (2, 33), (21, 36), (32, 4),
                (-8, -34), (11, -34), (14, -27), (-5, 8), (10, 9),
                (19, 21), (31, -13), (-31, -19), (-14, -14), (21, -9)
            };
            for (int i = previous == null ? 0 : 33; i < centers.Length; i++)
            {
                var (x, z) = centers[i];
                float inward = x < 0 ? 1f : -1f;
                float yaw = i * 137f;
                var tree = i >= 22 ? orchard : (i % 3 == 0 ? pine : blossom);
                Place(tree, x, z, 3.2f + (i % 4) * 0.24f, yaw);
                Place(i % 2 == 0 ? daisies : flowers, x + inward * 2.2f, z - 0.7f, 3.2f, yaw);
                Place(mushrooms, x - inward * 1.2f, z + 1.7f, 2.4f, yaw + 60f);
                if (i % 4 == 0) Place(birdhouse, x + inward * 2.7f, z + 1.3f, 1.9f, 160f);
            }

            // Low, staggered planting along the paths and across the open lawns.
            var beds = new (float x, float z)[]
            {
                (-26,-26), (-21,-30), (-12,-26), (-7,-16), (-18,-12), (-24,-11),
                (-28,-2), (-16,0), (-20,7), (-25,14), (-16,15), (-13,24),
                (-5,20), (2,25), (7,20), (9,35), (20,27), (21,16), (21,7),
                (-4,3), (5,4), (12,3), (4,-6), (-2,-6), (15,-14),
                (12,-21), (20,-32), (30,-25), (31,-16), (30,18), (30,33),
                (-5,-29), (14,-31), (-10,-38), (6,-39), (-2,36)
            };
            for (int i = 0; i < beds.Length; i++)
            {
                var (x, z) = beds[i];
                float yaw = i * 73f;
                Place(meadow, x, z, 2.8f, yaw);
                Place(i % 2 == 0 ? pink : daisies, x - 1.4f, z - 0.8f, 3.1f, yaw);
                Place(i % 3 == 0 ? shrub : flowers, x + 1.5f, z + 0.8f, 2.6f, yaw + 90f);
            }

            if (previous != null) return;
            foreach (int side in new[] { -1, 1 })
            {
                for (int i = 0; i < 6; i++)
                {
                    float x = 1.55f + side * (4.8f + i % 2);
                    // Leave the barrel, log and spikes visible along the entrance trail.
                    if (i == 2 && side > 0) x = 10.5f;
                    if (i == 4) x = side > 0 ? 4.5f : -6.5f;
                    float z = -35f + i * 4f;
                    Place(i % 2 == 0 ? flowers : daisies, x, z, 3.5f, i * 52f);
                    if (i % 2 == 0) Place(lantern, x, z + 1.4f, 1.9f, 0f);
                }
            }
        }

        private static void PlaceProp(Transform parent, GameObject prefab, float x, float z, float scale, float yaw)
        {
            if (prefab == null) return;
            Transform item;
#if UNITY_EDITOR
            if (!Application.isPlaying)
                item = ((GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(prefab, parent)).transform;
            else
#endif
                item = Instantiate(prefab, parent).transform;
            item.localPosition = new Vector3(x, 0f, z);
            item.localRotation = Quaternion.Euler(0f, yaw, 0f);
            item.localScale = Vector3.one * scale;
#if UNITY_EDITOR
            if (!Application.isPlaying)
                UnityEditor.PrefabUtility.RecordPrefabInstancePropertyModifications(item);
#endif
        }

        private void EnsureLandmarks()
        {
            if (transform.Find("GardenLandmarks") != null) return;
            var mill = Resources.Load<GameObject>("RoseWindmill");
            var cart = Resources.Load<GameObject>("PetalCart");
            var picnic = Resources.Load<GameObject>("BerryPicnic");
            if (mill == null || cart == null || picnic == null)
            {
                Debug.LogWarning("Level 1 garden landmark models have not finished importing.", this);
                return;
            }

            var landmarks = new GameObject("GardenLandmarks").transform;
            landmarks.SetParent(transform, false);
            PlaceProp(landmarks, mill, -21f, -3f, 1.55f, -32f);
            PlaceProp(landmarks, cart, -6f, -24f, 1.28f, -55f);
            PlaceProp(landmarks, cart, 6f, -9f, 1.2f, 12f);
            PlaceProp(landmarks, picnic, -2f, 13f, 1.25f, 20f);
            PlaceProp(landmarks, picnic, 14f, 17f, 1.18f, -25f);
        }

        private void EnsureWayside()
        {
            if (transform.Find("Wayside") != null) return;
            // The flat grass surface ends inside the nominal four-unit tile.
            const float span = 7f * 3.88666f;
            foreach (Transform tile in transform)
            {
                if (!tile.name.StartsWith("Grass_")) continue;
                tile.localScale = new Vector3(Level1PipiSpawn.GardenWidth / span, 1f,
                    Level1PipiSpawn.GardenDepth / span);
#if UNITY_EDITOR
                if (!Application.isPlaying && UnityEditor.PrefabUtility.IsPartOfPrefabInstance(tile))
                    UnityEditor.PrefabUtility.RecordPrefabInstancePropertyModifications(tile);
#endif
            }

            var border = new GameObject("Wayside").transform;
            border.SetParent(transform, false);
            var fence = Resources.Load<GameObject>("Level2Models/PastelFenceSegment");
            var light = Resources.Load<GameObject>("Level2Models/FairyGardenLamp");
            var sign = Resources.Load<GameObject>("Level2Models/GardenSignpost");
            var bench = Resources.Load<GameObject>("Level2Models/GardenBench");
            var rocks = Resources.Load<GameObject>("Level2Models/RockCluster");
            var daisies = Resources.Load<GameObject>("Level2Models/WhiteDaisyCluster");
            PlaceProp(border, sign, -1.6f, -15.1f, 1.65f, 155f);
            PlaceProp(border, sign, 20.6f, 2.3f, 1.5f, 225f);
            PlaceProp(border, bench, -14f, 5f, 1.6f, 90f);
            PlaceProp(border, bench, 32.3f, 10f, 1.5f, -90f);
            foreach (int side in new[] { -1, 1 })
            {
                PlaceProp(border, fence, Level1GardenWalk.EntryX + side * 3.5f, -31f, 1.5f, 90f);
                PlaceProp(border, fence, Level1GardenWalk.EntryX + side * 3.5f, -28f, 1.5f, 90f);
                PlaceProp(border, light, Level1GardenWalk.EntryX + side * 3.5f, -32.8f, 1.6f, 0f);
                PlaceProp(border, light, 23f, side * 1.85f, 1.45f, 0f);
                PlaceProp(border, rocks, 27.8f, side * 1.9f, 1.25f, side * 30f);
                PlaceProp(border, daisies, 22f, side * 1.8f, 1.8f, 40f);
            }
            for (int i = 0; i < 7; i++)
            {
                float z = -1f + i * 2.7f;
                float x = i % 2 == 0 ? -12.65f : -7.95f;
                PlaceProp(border, rocks, x, z, 1.15f, i * 67f);
                PlaceProp(border, daisies, x, z + 0.85f, 1.7f, i * 50f);
            }
        }

        private void EnsureWalk()
        {
            if (transform.Find("GardenWalk") != null) return;
            foreach (Transform item in transform)
            {
                if (item.name.StartsWith("GardenPath_")) item.gameObject.SetActive(false);
                else if (item.name == "StartingArch" || item.name == "GardenGate")
                {
                    bool entrance = item.name == "StartingArch";
                    item.localPosition = entrance ? new Vector3(Level1GardenWalk.EntryX, 0f, Level1GardenWalk.EntryZ)
                        : new Vector3(-21f, 0f, 21f);
                    item.localRotation = Quaternion.Euler(-90f, 0f, 0f);
                    item.localScale = Vector3.one * (entrance ? ArchScale : GateScale);
                }
                else continue;
#if UNITY_EDITOR
                if (!Application.isPlaying && UnityEditor.PrefabUtility.IsPartOfPrefabInstance(item))
                {
                    UnityEditor.PrefabUtility.RecordPrefabInstancePropertyModifications(item);
                    UnityEditor.PrefabUtility.RecordPrefabInstancePropertyModifications(item.gameObject);
                }
#endif
            }
            var walk = new GameObject("GardenWalk");
            walk.transform.SetParent(transform, false);
            walk.AddComponent<Level1GardenWalk>();
        }
    }
}
