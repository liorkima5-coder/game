using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using SquadRush.Core;
using SquadRush.Dev;
using SquadRush.Player;
using SquadRush.Pooling;

namespace SquadRush.EditorTools
{
    /// <summary>
    /// One-click Phase 1 setup: Tools → Squad Rush → Build Test Scene.
    /// Creates layers, materials, greybox prefabs and a ready-to-play scene.
    /// Safe to run again (rebuilds everything it owns).
    /// </summary>
    public static class SquadRushSetup
    {
        private const string Root = "Assets/_Project";
        private const string MatDir = Root + "/Materials";
        private const string PrefabDir = Root + "/Prefabs";
        private const string SceneDir = Root + "/Scenes";
        private const string ScenePath = SceneDir + "/Game.unity";

        private const int PlayerLayer = 6;
        private const int EnemyLayer = 7;
        private const int GateLayer = 8;
        private const int BarrelLayer = 9;

        private const float TrackHalfWidth = 4f;
        private const float TrackLength = 300f;
        private const float FinishZ = 250f;

        [MenuItem("Tools/Squad Rush/Build Test Scene", priority = 0)]
        public static void BuildTestScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            if (File.Exists(ScenePath) &&
                !EditorUtility.DisplayDialog("Squad Rush",
                    "Game.unity already exists.\nRebuild the scene, prefabs and materials?", "Rebuild", "Cancel"))
                return;

            EnsureFolders();
            SetupLayers();
            SetupProjectSettings();

            // New empty scene first, so temporary prefab-building objects never touch the user's scene.
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            Material mSoldier = CreateMaterial("M_Soldier", new Color(0.20f, 0.50f, 1.00f), false);
            Material mGun = CreateMaterial("M_Gun", new Color(0.12f, 0.12f, 0.14f), false);
            Material mBullet = CreateMaterial("M_Bullet", new Color(1.00f, 0.85f, 0.15f), true);
            Material mTrack = CreateMaterial("M_Track", new Color(0.28f, 0.30f, 0.34f), false);
            Material mEdge = CreateMaterial("M_TrackEdge", new Color(0.92f, 0.92f, 0.92f), false);
            Material mTarget = CreateMaterial("M_Target", new Color(0.90f, 0.22f, 0.22f), false);
            Material mFinish = CreateMaterial("M_Finish", new Color(0.20f, 0.85f, 0.35f), true);

            SoldierUnit soldierPrefab = CreateSoldierPrefab(mSoldier, mGun);
            Bullet bulletPrefab = CreateBulletPrefab(mBullet);
            TargetDummy dummyPrefab = CreateTargetDummyPrefab(mTarget);

            BuildScene(soldierPrefab, bulletPrefab, dummyPrefab, mTrack, mEdge, mFinish);

            EditorSceneManager.SaveScene(scene, ScenePath);
            AddSceneToBuildSettings(ScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("[Squad Rush] Test scene built: " + ScenePath);
            EditorUtility.DisplayDialog("Squad Rush",
                "Done!\n\n1. In the Game tab, pick a portrait resolution (1080x1920).\n2. Press Play.\n3. Click inside the Game view to start, then drag left/right.",
                "OK");
        }

        // ───────────────────────── Project ─────────────────────────

        private static void EnsureFolders()
        {
            Directory.CreateDirectory(MatDir);
            Directory.CreateDirectory(PrefabDir);
            Directory.CreateDirectory(SceneDir);
            AssetDatabase.Refresh();
        }

        private static void SetupLayers()
        {
            Object[] assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
            if (assets == null || assets.Length == 0) return;

            var tagManager = new SerializedObject(assets[0]);
            SerializedProperty layers = tagManager.FindProperty("layers");

            SetLayerName(layers, PlayerLayer, "Player");
            SetLayerName(layers, EnemyLayer, "Enemy");
            SetLayerName(layers, GateLayer, "Gate");
            SetLayerName(layers, BarrelLayer, "Barrel");

            tagManager.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetLayerName(SerializedProperty layers, int index, string name)
        {
            SerializedProperty el = layers.GetArrayElementAtIndex(index);
            if (string.IsNullOrEmpty(el.stringValue)) el.stringValue = name;
            else if (el.stringValue != name)
                Debug.LogWarning($"[Squad Rush] Layer {index} is already named '{el.stringValue}'. Expected '{name}'.");
        }

        private static void SetupProjectSettings()
        {
            Physics.IgnoreLayerCollision(PlayerLayer, PlayerLayer, true);
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
        }

        private static void AddSceneToBuildSettings(string path)
        {
            var scenes = EditorBuildSettings.scenes;
            foreach (EditorBuildSettingsScene s in scenes)
                if (s.path == path) return;

            var list = new System.Collections.Generic.List<EditorBuildSettingsScene>(scenes.Length + 1)
            {
                new EditorBuildSettingsScene(path, true)
            };
            list.AddRange(scenes);
            EditorBuildSettings.scenes = list.ToArray();
        }

        // ───────────────────────── Materials ─────────────────────────

        private static Material CreateMaterial(string name, Color color, bool unlit)
        {
            string path = $"{MatDir}/{name}.mat";
            Shader shader = FindShader(unlit);

            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else
            {
                mat.shader = shader;
            }

            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Shader FindShader(bool unlit)
        {
            string[] candidates = unlit
                ? new[] { "Universal Render Pipeline/Unlit", "Unlit/Color" }
                : new[] { "Universal Render Pipeline/Lit", "Standard" };

            foreach (string c in candidates)
            {
                Shader s = Shader.Find(c);
                if (s != null) return s;
            }
            return Shader.Find("Standard");
        }

        // ───────────────────────── Prefabs ─────────────────────────

        private static SoldierUnit CreateSoldierPrefab(Material body, Material gun)
        {
            var root = new GameObject("P_Soldier");

            var col = root.AddComponent<CapsuleCollider>();
            col.isTrigger = true;
            col.center = new Vector3(0f, 0.4f, 0f);
            col.radius = 0.2f;
            col.height = 0.8f;

            GameObject capsule = Primitive(PrimitiveType.Capsule, "Body", root.transform,
                new Vector3(0f, 0.4f, 0f), Vector3.one * 0.4f, body);
            capsule.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.On;

            Primitive(PrimitiveType.Cube, "Gun", root.transform,
                new Vector3(0.13f, 0.45f, 0.18f), new Vector3(0.07f, 0.07f, 0.35f), gun);

            var muzzle = new GameObject("Muzzle").transform;
            muzzle.SetParent(root.transform, false);
            muzzle.localPosition = new Vector3(0.13f, 0.45f, 0.38f);

            SoldierUnit unit = root.AddComponent<SoldierUnit>();
            SetRef(unit, "muzzle", muzzle);

            SetLayerRecursive(root, PlayerLayer);
            return SavePrefab(root, $"{PrefabDir}/P_Soldier.prefab").GetComponent<SoldierUnit>();
        }

        private static Bullet CreateBulletPrefab(Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "P_Bullet";
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.localScale = Vector3.one * 0.18f;

            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;

            go.AddComponent<Bullet>();
            return SavePrefab(go, $"{PrefabDir}/P_Bullet.prefab").GetComponent<Bullet>();
        }

        private static TargetDummy CreateTargetDummyPrefab(Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "P_TargetDummy";
            go.transform.localScale = Vector3.one * 1.5f;
            var renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = mat;

            // HP label (legacy TextMesh: no TextMeshPro import needed)
            var labelGo = new GameObject("HP");
            labelGo.transform.SetParent(go.transform, false);
            labelGo.transform.localPosition = new Vector3(0f, 0.8f, 0f);
            labelGo.transform.localRotation = Quaternion.Euler(52f, 0f, 0f);

            var text = labelGo.AddComponent<TextMesh>();
            text.text = "30";
            text.anchor = TextAnchor.MiddleCenter;
            text.alignment = TextAlignment.Center;
            text.fontSize = 64;
            text.characterSize = 0.06f;
            text.color = Color.white;

            Font font = LoadBuiltinFont();
            if (font != null)
            {
                text.font = font;
                labelGo.GetComponent<MeshRenderer>().sharedMaterial = font.material;
            }

            TargetDummy dummy = go.AddComponent<TargetDummy>();
            SetRef(dummy, "healthLabel", text);
            SetRef(dummy, "bodyRenderer", renderer);

            SetLayerRecursive(go, EnemyLayer);
            return SavePrefab(go, $"{PrefabDir}/P_TargetDummy.prefab").GetComponent<TargetDummy>();
        }

        private static Font LoadBuiltinFont()
        {
            try { return Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); }
            catch { /* older Unity */ }
            try { return Resources.GetBuiltinResource<Font>("Arial.ttf"); }
            catch { return null; }
        }

        // ───────────────────────── Scene ─────────────────────────

        private static void BuildScene(SoldierUnit soldier, Bullet bullet, TargetDummy dummy,
            Material track, Material edge, Material finish)
        {
            // Track
            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Track";
            ground.transform.position = new Vector3(0f, 0f, TrackLength * 0.5f - 5f);
            ground.transform.localScale = new Vector3(TrackHalfWidth * 2f / 10f, 1f, TrackLength / 10f);
            ground.GetComponent<Renderer>().sharedMaterial = track;

            for (int side = -1; side <= 1; side += 2)
            {
                GameObject e = Primitive(PrimitiveType.Cube, side < 0 ? "Edge_L" : "Edge_R", null,
                    new Vector3(side * (TrackHalfWidth + 0.1f), 0.1f, TrackLength * 0.5f - 5f),
                    new Vector3(0.2f, 0.2f, TrackLength), edge);
                e.isStatic = true;
            }

            Primitive(PrimitiveType.Cube, "FinishLine", null,
                new Vector3(0f, 0.02f, FinishZ), new Vector3(TrackHalfWidth * 2f, 0.04f, 1f), finish);

            // Managers
            var managers = new GameObject("_Managers");
            managers.AddComponent<GameManager>();
            ObjectPooler pooler = managers.AddComponent<ObjectPooler>();
            var poolSo = new SerializedObject(pooler);
            SerializedProperty pools = poolSo.FindProperty("pools");
            pools.arraySize = 2;
            SetPool(pools.GetArrayElementAtIndex(0), soldier.gameObject, 60);
            SetPool(pools.GetArrayElementAtIndex(1), bullet.gameObject, 300);
            poolSo.ApplyModifiedPropertiesWithoutUndo();

            // Squad
            var squad = new GameObject("Squad") { layer = PlayerLayer };
            var rb = squad.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;

            var formation = new GameObject("Formation") { layer = PlayerLayer };
            formation.transform.SetParent(squad.transform, false);

            SquadController controller = squad.AddComponent<SquadController>();
            var sqSo = new SerializedObject(controller);
            sqSo.FindProperty("soldierPrefab").objectReferenceValue = soldier;
            sqSo.FindProperty("bulletPrefab").objectReferenceValue = bullet;
            sqSo.FindProperty("formationRoot").objectReferenceValue = formation.transform;
            sqSo.FindProperty("trackHalfWidth").floatValue = TrackHalfWidth;
            sqSo.FindProperty("debugFinishZ").floatValue = FinishZ;
            sqSo.FindProperty("hitMask").intValue = (1 << EnemyLayer) | (1 << GateLayer) | (1 << BarrelLayer);
            sqSo.ApplyModifiedPropertiesWithoutUndo();

            // Camera & light (created by NewSceneSetup.DefaultGameObjects)
            foreach (GameObject go in SceneManager.GetActiveScene().GetRootGameObjects())
            {
                if (go.TryGetComponent(out Camera cam))
                {
                    cam.fieldOfView = 55f;
                    cam.farClipPlane = 200f;
                    cam.transform.SetPositionAndRotation(new Vector3(0f, 13f, -9f), Quaternion.Euler(52f, 0f, 0f));
                    CameraFollow follow = go.AddComponent<CameraFollow>();
                    SetRef(follow, "target", squad.transform);
                }
                else if (go.TryGetComponent(out Light light) && light.type == LightType.Directional)
                {
                    go.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
                }
            }

            // Test targets
            Vector3[] spots =
            {
                new Vector3(-2.5f, 0.75f, 25f), new Vector3(2.5f, 0.75f, 45f), new Vector3(0f, 0.75f, 65f),
                new Vector3(-3f, 0.75f, 90f), new Vector3(3f, 0.75f, 110f), new Vector3(0f, 0.75f, 140f),
                new Vector3(-2f, 0.75f, 170f), new Vector3(2f, 0.75f, 200f)
            };
            var targetsRoot = new GameObject("Targets").transform;
            foreach (Vector3 p in spots)
            {
                var t = (TargetDummy)PrefabUtility.InstantiatePrefab(dummy, targetsRoot);
                t.transform.position = p;
            }
        }

        private static void SetPool(SerializedProperty element, GameObject prefab, int count)
        {
            element.FindPropertyRelative("prefab").objectReferenceValue = prefab;
            element.FindPropertyRelative("prewarmCount").intValue = count;
        }

        // ───────────────────────── Helpers ─────────────────────────

        private static GameObject Primitive(PrimitiveType type, string name, Transform parent,
            Vector3 localPos, Vector3 localScale, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }

        private static void SetRef(Object target, string property, Object value)
        {
            var so = new SerializedObject(target);
            SerializedProperty p = so.FindProperty(property);
            if (p == null)
            {
                Debug.LogError($"[Squad Rush] Property '{property}' not found on {target.GetType().Name}.");
                return;
            }
            p.objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetLayerRecursive(GameObject go, int layer)
        {
            go.layer = layer;
            foreach (Transform child in go.transform) SetLayerRecursive(child.gameObject, layer);
        }

        private static GameObject SavePrefab(GameObject instance, string path)
        {
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(instance, path);
            Object.DestroyImmediate(instance);
            return prefab;
        }
    }
}
