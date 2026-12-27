using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>Builds the authored Forest Passage route from the project's original forest tile assets.</summary>
public static class ForestPassageBuilder
{
    private const string SourceScene = "Assets/Scenes/GreyboxScene.unity";
    private const string LevelScene = "Assets/Scenes/ForestPassage.unity";
    private const string Art = "Assets/Assets/Environment/";
    private static readonly int[,] Strata = {
        {-24,-20,3}, {-19,-7,0}, {-6,0,0}, {1,5,1}, {6,10,0},
        {13,20,0}, {21,25,1}, {26,30,2}, {31,34,1}, {35,39,0},
        {42,47,1}, {48,53,1}, {54,60,0}, {61,65,-1}, {66,72,0},
        {76,80,1}, {81,86,2}, {87,94,1}, {95,106,0}, {107,111,3}
    };

    [MenuItem("LumenFalls/Create Forest Passage Level")]
    public static void Build()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(LevelScene) != null)
        {
            EditorSceneManager.OpenScene(LevelScene);
            return; // Never overwrite an authored level.
        }
        if (!AssetDatabase.CopyAsset(SourceScene, LevelScene))
            throw new InvalidOperationException("Could not duplicate GreyboxScene.");
        var scene = EditorSceneManager.OpenScene(LevelScene);
        Tilemap floor = GameObject.Find("Floor").GetComponent<Tilemap>();
        Tilemap grass = GameObject.Find("Grass").GetComponent<Tilemap>();
        var composite = floor.GetComponent<CompositeCollider2D>();
        var tileCollider = floor.GetComponent<TilemapCollider2D>();
        var tiles = new TileBase[5, 9];
        for (int r = 1; r <= 4; r++)
        for (int c = 1; c <= 8; c++)
            tiles[r, c] = AssetDatabase.LoadAssetAtPath<TileBase>($"{Art}ForestTiles/Forest_{r}_{c}.asset");

        var heights = new Dictionary<int, int>();
        for (int i = 0; i < Strata.GetLength(0); i++)
        for (int x = Strata[i, 0]; x <= Strata[i, 1]; x++)
            heights.Add(x, -5 + Strata[i, 2]);

        floor.ClearAllTiles();
        grass.ClearAllTiles();
        foreach (var column in heights)
        {
            int x = column.Key, top = column.Value;
            for (int y = -14; y <= top; y++)
            {
                bool openLeft = !heights.TryGetValue(x - 1, out int left) || left < y;
                bool openRight = !heights.TryGetValue(x + 1, out int right) || right < y;
                int row = y == top ? 1 : y == -14 ? 3 : 2;
                int col = openLeft ? 1 : openRight ? 5 : 2 + Mod(x * 13 + y * 7, 3);
                floor.SetTile(new Vector3Int(x, y, 0), tiles[row, col]);
            }
            int grassVariant = 1 + Mod(x * 19 + top * 3, 6);
            grass.SetTile(new Vector3Int(x, top + 1, 0), tiles[4, grassVariant]);
        }

        // A few very high, non-colliding canopy silhouettes enrich the open stretches.
        foreach (int x in new[] {-11, 17, 33, 54, 68, 91, 101})
        {
            int y = heights[x] + 8;
            grass.SetTile(new Vector3Int(x - 1, y, 0), tiles[1, 6]);
            grass.SetTile(new Vector3Int(x, y, 0), tiles[1, 7]);
            grass.SetTile(new Vector3Int(x + 1, y, 0), tiles[1, 8]);
        }
        floor.CompressBounds();
        grass.CompressBounds();
        floor.RefreshAllTiles();
        grass.RefreshAllTiles();
        tileCollider.ProcessTilemapChanges();
        composite.GenerateGeometry();

        Vector3 Surface(int x) => new Vector3(floor.GetCellCenterWorld(new Vector3Int(x, heights[x], 0)).x,
            floor.CellToWorld(new Vector3Int(x, heights[x] + 1, 0)).y + 0.08f, 0);

        var player = GameObject.Find("Player").GetComponent<PlayerHealth>();
        var revive = GameObject.Find("RevivePoint").transform;
        var mainCamera = GameObject.Find("Main Camera").transform;
        var spawn = Surface(-16);
        player.transform.position = spawn;
        revive.position = spawn;
        mainCamera.position = new Vector3(spawn.x, spawn.y + 2f, mainCamera.position.z);
        var parallax = GameObject.Find("Parallax Background").transform;
        parallax.position = new Vector3(spawn.x, parallax.position.y, parallax.position.z);

        var enemies = new GameObject("Slime encounters").transform;
        var sourceSlime = GameObject.Find("Slime");
        int[] encounters = {-2, 17, 29, 49, 62, 79, 94};
        for (int i = 0; i < encounters.Length; i++)
        {
            GameObject slime = i == 0 ? sourceSlime : UnityEngine.Object.Instantiate(sourceSlime);
            slime.name = $"Slime {i + 1:00}";
            slime.transform.SetParent(enemies, true);
            slime.transform.position = Surface(encounters[i]) + Vector3.down * 0.55f;
            var movement = new SerializedObject(slime.GetComponent<EnemyMovement>());
            movement.FindProperty("player").objectReferenceValue = player.transform;
            movement.FindProperty("hopFloor").objectReferenceValue = composite;
            movement.ApplyModifiedPropertiesWithoutUndo();
        }

        var trees = new GameObject("Forest silhouettes").transform;
        var sourceTree = GameObject.Find("Tree_4");
        var sourceRenderer = sourceTree.GetComponentInChildren<SpriteRenderer>();
        int[] treeCells = {-18,-12,-6,3,9,14,20,24,32,37,43,47,55,59,64,69,76,83,89,96,103,106};
        for (int i = 0; i < treeCells.Length; i++)
        {
            int cell = treeCells[i];
            int variant = 1 + Mod(i * 5 + 2, 6);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{Art}Tree_{variant}.aseprite");
            GameObject tree = i == 0 ? sourceTree : prefab != null
                ? (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene) : UnityEngine.Object.Instantiate(sourceTree);
            tree.name = $"Tree {variant} – {cell}";
            tree.transform.SetParent(trees, true);
            tree.transform.position = Surface(cell);
            float scale = 0.84f + Mod(i * 3, 5) * 0.07f;
            tree.transform.localScale = new Vector3(i % 3 == 0 ? -scale : scale, scale, 1);
            foreach (var col in tree.GetComponentsInChildren<Collider2D>()) col.enabled = false;
            var rend = tree.GetComponentInChildren<SpriteRenderer>();
            if (rend != null)
            {
                rend.sortingLayerID = sourceRenderer.sortingLayerID;
                rend.sortingOrder = -3;
                // Place each actual sprite root at the turf rather than assuming equal pivots.
                tree.transform.position += Vector3.up * (Surface(cell).y - 0.2f - rend.bounds.min.y);
            }
        }

        var progress = new GameObject("Forest Passage progress").AddComponent<ForestLevelProgress>();
        var markers = new GameObject("Trail waypoints").transform;
        var checkpointCells = new[] {22, 57, 86};
        Transform[] checkpoints = checkpointCells.Select((x, i) =>
            Marker(markers, Surface(x), $"Rest point {i + 1}", "REST POINT")).ToArray();
        var exit = Marker(markers, Surface(102), "Far clearing", "FAR CLEARING");
        var settings = new SerializedObject(progress);
        settings.FindProperty("player").objectReferenceValue = player;
        settings.FindProperty("revivePoint").objectReferenceValue = revive;
        settings.FindProperty("exit").objectReferenceValue = exit;
        var array = settings.FindProperty("checkpoints");
        array.arraySize = checkpoints.Length;
        for (int i = 0; i < checkpoints.Length; i++) array.GetArrayElementAtIndex(i).objectReferenceValue = checkpoints[i];
        settings.ApplyModifiedPropertiesWithoutUndo();

        // Keep valid existing build entries; replace the stale SampleScene entry with the new level.
        var scenes = EditorBuildSettings.scenes.Where(s => AssetDatabase.LoadAssetAtPath<SceneAsset>(s.path) != null).ToList();
        if (!scenes.Any(s => s.path == LevelScene)) scenes.Add(new EditorBuildSettingsScene(LevelScene, true));
        EditorBuildSettings.scenes = scenes.ToArray();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Selection.activeGameObject = player.gameObject;
        SceneView.lastActiveSceneView?.FrameSelected();
        Debug.Log($"Forest Passage created: {heights.Count} terrain columns, {encounters.Length} slime encounters, {checkpoints.Length} checkpoints.");
    }

    private static int Mod(int x, int n) => ((x % n) + n) % n;

    private static Transform Marker(Transform parent, Vector3 position, string name, string label)
    {
        var marker = new GameObject(name).transform;
        marker.SetParent(parent, false);
        marker.position = position;
        var textObject = new GameObject("Trail sign");
        textObject.transform.SetParent(marker, false);
        textObject.transform.localPosition = Vector3.up * 2.45f;
        var text = textObject.AddComponent<TextMesh>();
        text.text = label;
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = 48;
        text.characterSize = 0.055f;
        text.anchor = TextAnchor.MiddleCenter;
        text.alignment = TextAlignment.Center;
        text.color = new Color(1f, 0.86f, 0.6f);
        var renderer = textObject.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = text.font.material;
        renderer.sortingLayerName = "Default";
        renderer.sortingOrder = 50;
        return marker;
    }
}
