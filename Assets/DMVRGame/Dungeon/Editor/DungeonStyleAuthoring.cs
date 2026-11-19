using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class DungeonStyleAuthoring
{
    public static void Apply()
    {
        var run = Object.FindAnyObjectByType<DungeonRunController>();
        var first = run.Rooms[0];
        // Snapshot the complete source before moving its leaf visuals to the functional gate.
        var template = Object.Instantiate(first.transform.Find("Gate").gameObject);
        template.name = "Temporary gate style source";
        foreach (Transform leaf in first.transform.Find("Locked exit"))
            if (leaf.name.Contains("bar") || leaf.name.Contains("shadow"))
            {
                var copy = Object.Instantiate(leaf.gameObject, template.transform);
                copy.name = leaf.name;
                copy.transform.SetPositionAndRotation(leaf.position, leaf.rotation);
                copy.transform.localScale = leaf.lossyScale;
            }
        var brick = AssetDatabase.LoadAssetAtPath<GameObject>(
            "Assets/DMVRGame/Map/Prefabs/Wall Block.prefab"
        );
        var pillar = AssetDatabase.LoadAssetAtPath<GameObject>(
            "Assets/DMVRGame/Map/Prefabs/Stone Pillar.prefab"
        );
        var torch = AssetDatabase.LoadAssetAtPath<GameObject>(
            "Assets/DMVRGame/Map/Prefabs/Wall Torch.prefab"
        );
        var trim = AssetDatabase.LoadAssetAtPath<Material>(
            "Assets/DMVRGame/Map/Materials/Keep Stone.mat"
        );
        for (int i = 1; i < run.Rooms.Length; i++)
        {
            var room = run.Rooms[i];
            if (room.transform.Find("Keep Wall Details") != null)
                continue;
            var details = new GameObject("Keep Wall Details");
            Undo.RegisterCreatedObjectUndo(details, "Decorate keep");
            details.transform.SetParent(room.transform, false);
            float z = room.RoomBounds.center.z;
            // Staggered brick faces are visual-only; structural colliders and routes remain unchanged.
            for (int row = 0; row < 5; row++)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    for (int k = 0; k < 6; k++)
                    {
                        float along = -7.5f + k * 3 + (row % 2) * 0.35f;
                        var west = Clone(
                            brick,
                            details.transform,
                            "Brick course",
                            new Vector3(side * 8.88f, 0.7f + row * 1.02f, z + along),
                            new Vector3(2.85f, 0.9f, 0.15f),
                            Quaternion.Euler(0, 90, 0)
                        );
                        // End walls retain the four-metre opening, including approach margins.
                        if (Mathf.Abs(along) > 3)
                            Clone(
                                brick,
                                details.transform,
                                "Portal brick course",
                                new Vector3(along, 0.7f + row * 1.02f, z + side * 8.88f),
                                new Vector3(2.55f, 0.9f, 0.15f),
                                Quaternion.identity
                            );
                    }
                    if (row == 4)
                        Clone(
                            brick,
                            details.transform,
                            "Door crown brick",
                            new Vector3(0, 5.1f, z + side * 8.88f),
                            new Vector3(4, 0.9f, 0.15f),
                            Quaternion.identity
                        );
                }
            }
            for (int side = -1; side <= 1; side += 2)
            {
                foreach (float y in new[] { 0.35f, 5.7f })
                {
                    Trim(
                        details.transform,
                        "Side wall trim",
                        new Vector3(side * 8.91f, y, z),
                        new Vector3(0.16f, y < 1 ? 0.7f : 0.55f, 18),
                        trim
                    );
                    foreach (int half in new[] { -1, 1 })
                        Trim(
                            details.transform,
                            "Portal wall trim",
                            new Vector3(half * 5.65f, y, z + side * 8.91f),
                            new Vector3(6.5f, y < 1 ? 0.7f : 0.55f, 0.16f),
                            trim
                        );
                }
                foreach (float along in new[] { -3.25f, 0, 3.25f })
                {
                    var p = (GameObject)PrefabUtility.InstantiatePrefab(pillar);
                    p.name = "Keep wall pillar";
                    p.transform.SetParent(details.transform);
                    p.transform.position = new Vector3(side * 8.45f, 0, z + along);
                }
                foreach (float along in new[] { -5.7f, 0, 5.7f })
                {
                    var t = (GameObject)PrefabUtility.InstantiatePrefab(torch);
                    t.name = "Keep wall torch";
                    t.transform.SetParent(details.transform);
                    t.transform.SetPositionAndRotation(
                        new Vector3(side * 8.75f, 3.15f, z + along),
                        Quaternion.Euler(0, side < 0 ? 90 : 270, 0)
                    );
                }
                var l = new GameObject("Keep torch light");
                l.transform.SetParent(details.transform);
                l.transform.position = new Vector3(side * 8.25f, 3.4f, z + side * 4);
                var light = l.AddComponent<Light>();
                light.type = LightType.Point;
                light.range = 6;
                light.intensity = 5;
                light.color = new Color(1, 0.65f, 0.28f);
                light.shadows = LightShadows.None;
            }
            var gate = Object.Instantiate(template, details.transform);
            gate.name = "Keep gate frame";
            gate.transform.position = new Vector3(0, 0, z + 9.2f - 10.73f);
            LinkLeaf(room, gate.transform);
        }
        LinkLeaf(first, first.transform.Find("Gate"));
        Object.DestroyImmediate(template);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
    }

    private static void LinkLeaf(DungeonRoom room, Transform frame)
    {
        var exit = room.transform.Find("Locked exit");
        Undo.RecordObject(exit.GetComponent<Renderer>(), "Style functional gate");
        exit.GetComponent<Renderer>().enabled = false;
        foreach (var t in frame.Cast<Transform>().ToArray())
            if (t.name.Contains("bar") || t.name.Contains("shadow"))
                Undo.SetTransformParent(t, exit, "Link gate leaf to clear state");
    }

    private static GameObject Clone(
        GameObject source,
        Transform parent,
        string name,
        Vector3 position,
        Vector3 size,
        Quaternion rotation
    )
    {
        var reference = source.GetComponentInChildren<Renderer>().bounds;
        var go = (GameObject)PrefabUtility.InstantiatePrefab(source);
        go.name = name;
        go.transform.SetParent(parent);
        var scale = new Vector3(
            size.x / reference.size.x,
            size.y / reference.size.y,
            size.z / reference.size.z
        );
        go.transform.localScale = scale;
        go.transform.rotation = rotation;
        go.transform.position =
            position
            - rotation * Vector3.Scale(reference.center - source.transform.position, scale);
        return go;
    }

    private static void Trim(
        Transform parent,
        string name,
        Vector3 position,
        Vector3 scale,
        Material material
    )
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent);
        go.transform.position = position;
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = material;
        Object.DestroyImmediate(go.GetComponent<Collider>());
    }
}
