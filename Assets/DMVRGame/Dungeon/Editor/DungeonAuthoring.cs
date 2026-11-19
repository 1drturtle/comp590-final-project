using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class DungeonAuthoring
{
    private static readonly string[] Titles =
    {
        "Scrying Keep",
        "Fallen Armory",
        "Crystal Gallery",
        "Overgrown Crypt",
        "Flooded Cistern",
        "Runic Library",
        "Forge Hall",
        "Alchemist's Vault",
        "Beholder Observatory",
        "Crown Sanctum",
    };
    private static Material _stone,
        _floor,
        _iron;

    public static void Build()
    {
        if (GameObject.Find("Dungeon Campaign") != null)
            throw new System.InvalidOperationException(
                "Dungeon Campaign already exists; do not duplicate it."
            );
        _stone = AssetDatabase.LoadAssetAtPath<Material>(
            "Assets/DMVRGame/Map/Materials/Keep Stone.mat"
        );
        _floor = AssetDatabase.LoadAssetAtPath<Material>(
            "Assets/DMVRGame/Map/Materials/Textured Flagstone.mat"
        );
        _iron = AssetDatabase.LoadAssetAtPath<Material>(
            "Assets/DMVRGame/Map/Materials/Keep Iron.mat"
        );
        var root = new GameObject("Dungeon Campaign");
        Undo.RegisterCreatedObjectUndo(root, "Build dungeon");
        var first = GameObject.Find("Dungeon Room");
        Undo.SetTransformParent(first.transform, root.transform, "Group dungeon");
        // Keep existing wall object and its references, resizing it into the left jamb.
        var wall = first.transform.Find("North wall");
        Undo.RecordObject(wall, "Open doorway");
        wall.position = new Vector3(-7, 3, 11.2f);
        wall.localScale = new Vector3(10, 6, 0.4f);
        Box(
            first.transform,
            "North wall right",
            new Vector3(7, 3, 11.2f),
            new Vector3(10, 6, 0.4f),
            _stone
        );
        Box(
            first.transform,
            "North lintel",
            new Vector3(0, 5, 11.2f),
            new Vector3(4, 2, 0.4f),
            _stone
        );
        // Visible masonry at the opening is decorative; move only blocks overlapping the doorway aside.
        var masonry = first.transform.Find("Masonry");
        if (masonry != null)
            foreach (var r in masonry.GetComponentsInChildren<Renderer>())
                if (
                    r.bounds.max.z > 10.8f
                    && r.bounds.min.z < 11.5f
                    && Mathf.Abs(r.bounds.center.x) < 2.1f
                    && r.bounds.min.y < 4
                )
                {
                    Undo.RecordObject(r.gameObject, "Open masonry");
                    r.gameObject.SetActive(false);
                }
        var rooms = new List<DungeonRoom>();
        var gates = new List<GameObject>();
        for (int i = 0; i < 10; i++)
        {
            float z = i == 0 ? 2 : 24 + (i - 1) * 22;
            var room = i == 0 ? first : new GameObject("Room " + (i + 1) + " - " + Titles[i]);
            if (i > 0)
            {
                room.transform.SetParent(root.transform);
                room.transform.position = new Vector3(0, 0, z);
            }
            float width = i == 0 ? 24 : 18;
            if (i > 0)
            {
                Box(
                    room.transform,
                    "Flagstone floor",
                    new Vector3(0, -0.15f, z),
                    new Vector3(18, 0.3f, 18),
                    _floor
                );
                Box(
                    room.transform,
                    "West wall",
                    new Vector3(-9.2f, 3, z),
                    new Vector3(0.4f, 6, 18.8f),
                    _stone
                );
                Box(
                    room.transform,
                    "East wall",
                    new Vector3(9.2f, 3, z),
                    new Vector3(0.4f, 6, 18.8f),
                    _stone
                );
                foreach (float end in new[] { z - 9.2f, z + 9.2f })
                {
                    Box(
                        room.transform,
                        "Door jamb west",
                        new Vector3(-5.5f, 3, end),
                        new Vector3(7, 6, 0.4f),
                        _stone
                    );
                    Box(
                        room.transform,
                        "Door jamb east",
                        new Vector3(5.5f, 3, end),
                        new Vector3(7, 6, 0.4f),
                        _stone
                    );
                    Box(
                        room.transform,
                        "Door lintel",
                        new Vector3(0, 5, end),
                        new Vector3(4, 2, 0.4f),
                        _stone
                    );
                }
                var ceiling = Box(
                    room.transform,
                    "VR Ceiling",
                    new Vector3(0, 6.2f, z),
                    new Vector3(18, 0.4f, 18),
                    _stone
                );
                ceiling.layer = 9;
                for (int side = -1; side <= 1; side += 2)
                for (int k = -1; k <= 1; k += 2)
                {
                    var pillar = (GameObject)
                        PrefabUtility.InstantiatePrefab(
                            AssetDatabase.LoadAssetAtPath<GameObject>(
                                "Assets/DMVRGame/Map/Prefabs/Stone Pillar.prefab"
                            )
                        );
                    pillar.transform.SetParent(room.transform);
                    pillar.transform.position = new Vector3(side * 8.2f, 0, z + k * 6.5f);
                }
                var lamp = new GameObject("Room ambient lantern");
                lamp.transform.SetParent(room.transform);
                lamp.transform.position = new Vector3(0, 4.5f, z);
                var light = lamp.AddComponent<Light>();
                light.type = LightType.Point;
                light.range = 17;
                light.intensity = 2.5f;
                light.shadows = LightShadows.None;
                light.color = Color.Lerp(Color.white, Color.HSVToRGB(i / 10f, 0.45f, 1), 0.3f);
                Theme(room.transform, i, z);
            }
            float north = z + 9.2f;
            var gate = Box(
                room.transform,
                "Locked exit",
                new Vector3(0, 2, north),
                new Vector3(3.9f, 4, 0.45f),
                _iron
            );
            var obstacle = gate.AddComponent<UnityEngine.AI.NavMeshObstacle>();
            obstacle.shape = UnityEngine.AI.NavMeshObstacleShape.Box;
            obstacle.size = Vector3.one;
            obstacle.carving = true;
            gates.Add(gate);
            Bounds corridor = new Bounds(new Vector3(0, 2, north + 2.0f), new Vector3(4, 4, 4.6f));
            if (i < 9)
            {
                float nextSouth = i == 0 ? 15 : z + 13;
                float length = nextSouth - (north - 0.2f);
                float cz = (nextSouth + north - 0.2f) * 0.5f;
                Box(
                    room.transform,
                    "Connecting passage floor",
                    new Vector3(0, -0.15f, cz),
                    new Vector3(4, 0.3f, length),
                    _floor
                );
                for (int side = -1; side <= 1; side += 2)
                    Box(
                        room.transform,
                        "Passage wall",
                        new Vector3(side * 2.2f, 2, cz),
                        new Vector3(0.4f, 4, length),
                        _stone
                    );
                corridor = new Bounds(new Vector3(0, 2, cz), new Vector3(4, 4, length + 0.4f));
            }
            else
            {
                Box(
                    room.transform,
                    "Goal alcove floor",
                    new Vector3(0, -0.15f, north + 3),
                    new Vector3(4, 0.3f, 6),
                    _floor
                );
                Box(
                    room.transform,
                    "Goal back wall",
                    new Vector3(0, 2, north + 6),
                    new Vector3(4.4f, 4, 0.4f),
                    _stone
                );
                for (int side = -1; side <= 1; side += 2)
                    Box(
                        room.transform,
                        "Goal alcove wall",
                        new Vector3(side * 2.2f, 2, north + 3),
                        new Vector3(0.4f, 4, 6),
                        _stone
                    );
                corridor = new Bounds(new Vector3(0, 2, north + 3), new Vector3(4, 4, 6));
                var goal = Box(
                    room.transform,
                    "Final Goal - Crown Pedestal",
                    new Vector3(0, 0.65f, north + 4),
                    new Vector3(1.2f, 1.3f, 1.2f),
                    ColorMaterial("Sanctum Gold", new Color(1, 0.72f, 0.1f))
                );
                goal.tag = "Untagged";
            }
            var spawns = new Transform[6];
            for (int k = 0; k < 6; k++)
                spawns[k] = Marker(
                    room.transform,
                    "Enemy socket " + k,
                    new Vector3(k % 2 == 0 ? -3.5f : 3.5f, 0, z + 1 + (k / 2) * 2)
                );
            float pickupX = i == 4 ? 4.7f : 5.1f;
            var pickups = new Transform[3];
            for (int k = 0; k < 3; k++)
                pickups[k] = Marker(
                    room.transform,
                    "Pickup socket " + k,
                    new Vector3(k == 1 ? pickupX : -pickupX, 0.7f, z - 4 + k * 3)
                );
            Transform[] views;
            if (i == 0)
                views = GameObject
                    .Find("Scrying Controls")
                    .GetComponent<ScryingCameraController>()
                    .rooms[0]
                    .viewpoints;
            else
            {
                views = new Transform[3];
                for (int k = 0; k < 3; k++)
                {
                    views[k] = Marker(
                        room.transform,
                        new[] { "West Watch", "East Watch", "Gate Watch" }[k],
                        new Vector3(
                            k == 0 ? -7
                                : k == 1 ? 7
                                : 0,
                            5.2f,
                            z + (k == 2 ? 7 : -7)
                        )
                    );
                    views[k].rotation = Quaternion.LookRotation(
                        new Vector3(0, 1, z) - views[k].position
                    );
                }
            }
            var metadata = room.AddComponent<DungeonRoom>();
            metadata.Configure(
                Titles[i],
                new Bounds(new Vector3(0, 2, z), new Vector3(width, 4, 18)),
                corridor,
                gate,
                spawns,
                pickups,
                views
            );
            rooms.Add(metadata);
        }
        var scry = GameObject.Find("Scrying Controls").GetComponent<ScryingCameraController>();
        Undo.RecordObject(scry, "Add scrying rooms");
        scry.rooms = new ScryingCameraController.Room[10];
        for (int i = 0; i < 10; i++)
            scry.rooms[i] = new ScryingCameraController.Room
            {
                roomName = (i + 1) + " / 10  " + rooms[i].Title,
                viewpoints = rooms[i].Views,
            };
        var surface = root.AddComponent<Unity.AI.Navigation.NavMeshSurface>();
        surface.collectObjects = Unity.AI.Navigation.CollectObjects.Children;
        surface.useGeometry = UnityEngine.AI.NavMeshCollectGeometry.PhysicsColliders;
        surface.layerMask = 1;
        surface.overrideVoxelSize = true;
        surface.voxelSize = 0.1f;
        foreach (var g in gates)
            g.SetActive(false);
        Physics.SyncTransforms();
        surface.BuildNavMesh();
        System.IO.Directory.CreateDirectory("Assets/DMVRGame/Dungeon/Navigation");
        AssetDatabase.CreateAsset(
            surface.navMeshData,
            "Assets/DMVRGame/Dungeon/Navigation/TenRoomDungeon.asset"
        );
        foreach (var g in gates)
            g.SetActive(true);
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
    }

    private static Transform Marker(Transform parent, string name, Vector3 p)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent);
        go.transform.position = p;
        return go.transform;
    }

    private static GameObject Box(
        Transform parent,
        string name,
        Vector3 p,
        Vector3 scale,
        Material mat
    )
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent);
        go.transform.position = p;
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        return go;
    }

    private static Material ColorMaterial(string name, Color color)
    {
        string path = "Assets/DMVRGame/Dungeon/Materials/" + name + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat != null)
            return mat;
        System.IO.Directory.CreateDirectory("Assets/DMVRGame/Dungeon/Materials");
        mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        mat.color = color;
        AssetDatabase.CreateAsset(mat, path);
        return mat;
    }

    private static void Theme(Transform p, int theme, float z)
    {
        var accent = ColorMaterial(
            Titles[theme] + " Accent",
            Color.HSVToRGB(theme / 10f, 0.6f, 0.85f)
        );
        for (int side = -1; side <= 1; side += 2)
        {
            float x = side * 6.5f;
            if (theme == 1)
            {
                for (int k = 0; k < 3; k++)
                {
                    Box(
                        p,
                        "Armory rack",
                        new Vector3(x, 1, z + k * 2 - 2),
                        new Vector3(0.4f, 2, 1.4f),
                        _iron
                    );
                    var item = (GameObject)
                        PrefabUtility.InstantiatePrefab(
                            AssetDatabase.LoadAssetAtPath<GameObject>(
                                "Assets/Waycore Studio/Low Poly Fantasy Weapons/Swords/Prefabs/one_handed_sword_1.prefab"
                            )
                        );
                    item.name = "Display Sword";
                    item.transform.SetParent(p);
                    item.transform.position = new Vector3(x - side * 0.3f, 1.1f, z + k * 2 - 2);
                }
            }
            if (theme == 2)
            {
                for (int k = 0; k < 4; k++)
                {
                    var crystal = Box(
                        p,
                        "Prismatic crystal",
                        new Vector3(x, 1, z + k * 1.4f - 2),
                        new Vector3(0.6f, 2 + k * 0.2f, 0.6f),
                        accent
                    );
                    crystal.transform.rotation = Quaternion.Euler(0, k * 35, side * 20);
                }
            }
            if (theme == 3)
            {
                for (int k = 0; k < 3; k++)
                {
                    Box(
                        p,
                        "Crypt sarcophagus",
                        new Vector3(x, 0.45f, z + k * 3 - 3),
                        new Vector3(1.7f, 0.9f, 2.2f),
                        _stone
                    );
                    Box(
                        p,
                        "Moss vine",
                        new Vector3(x + side * 0.8f, 1.7f, z + k * 3 - 3),
                        new Vector3(0.15f, 2.5f, 0.15f),
                        accent
                    );
                }
            }
            if (theme == 4)
            {
                Box(
                    p,
                    "Cistern water basin",
                    new Vector3(x, 0.05f, z),
                    new Vector3(2.5f, 0.1f, 11),
                    ColorMaterial("Water blue", new Color(0.05f, 0.35f, 0.65f))
                );
                for (int k = 0; k < 4; k++)
                    Box(
                        p,
                        "Basin rim",
                        new Vector3(x - side * 1.3f, 0.3f, z + k * 3 - 4.5f),
                        new Vector3(0.3f, 0.6f, 2.8f),
                        _stone
                    );
            }
            if (theme == 5)
            {
                for (int k = 0; k < 3; k++)
                {
                    Box(
                        p,
                        "Library shelf",
                        new Vector3(x, 1.3f, z + k * 3 - 3),
                        new Vector3(1, 2.6f, 2),
                        _iron
                    );
                    for (int b = 0; b < 5; b++)
                        Box(
                            p,
                            "Runic volume",
                            new Vector3(x - side * 0.6f, 1.3f, z + k * 3 - 3 + b * 0.3f - 0.6f),
                            new Vector3(0.35f, 0.65f, 0.17f),
                            accent
                        );
                }
            }
            if (theme == 6)
            {
                Box(p, "Forge furnace", new Vector3(x, 1.5f, z + 2), new Vector3(2, 3, 2), _iron);
                Box(
                    p,
                    "Ember aperture",
                    new Vector3(x - side * 1.01f, 1.5f, z + 2),
                    new Vector3(0.05f, 1.5f, 1.4f),
                    ColorMaterial("Forge ember", new Color(1, 0.25f, 0.03f))
                );
                Box(
                    p,
                    "Anvil top",
                    new Vector3(x, 1, z - 3),
                    new Vector3(2.3f, 0.35f, 0.8f),
                    _iron
                );
                Box(
                    p,
                    "Anvil foot",
                    new Vector3(x, 0.45f, z - 3),
                    new Vector3(0.8f, 0.9f, 0.8f),
                    _iron
                );
            }
            if (theme == 7)
            {
                Box(p, "Alchemy table", new Vector3(x, 0.7f, z), new Vector3(2, 1.4f, 6), _iron);
                for (int k = 0; k < 5; k++)
                {
                    Box(
                        p,
                        "Reagent bottle",
                        new Vector3(x, 1.65f, z + k - 2),
                        new Vector3(0.4f, 0.5f, 0.4f),
                        accent
                    );
                    Box(
                        p,
                        "Bottle neck",
                        new Vector3(x, 2, z + k - 2),
                        new Vector3(0.15f, 0.3f, 0.15f),
                        _iron
                    );
                }
            }
            if (theme == 8)
            {
                for (int k = 0; k < 3; k++)
                {
                    var eye = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    eye.name = "Observatory Eye";
                    eye.transform.SetParent(p);
                    eye.transform.position = new Vector3(x, 2, z + k * 3 - 3);
                    eye.transform.localScale = Vector3.one * 1.4f;
                    eye.GetComponent<Renderer>().sharedMaterial = accent;
                    Box(
                        p,
                        "Eye pupil",
                        eye.transform.position + new Vector3(-side * 0.7f, 0, 0),
                        new Vector3(0.15f, 0.6f, 0.6f),
                        _iron
                    );
                }
            }
            if (theme == 9)
            {
                for (int k = 0; k < 4; k++)
                {
                    Box(
                        p,
                        "Golden sanctum plinth",
                        new Vector3(x, 0.7f, z + k * 3 - 4),
                        new Vector3(1.6f, 1.4f, 1.6f),
                        accent
                    );
                    Box(
                        p,
                        "Crown spike",
                        new Vector3(x, 2, z + k * 3 - 4),
                        new Vector3(0.3f, 1.2f, 0.3f),
                        accent
                    );
                }
            }
        }
    }
}
