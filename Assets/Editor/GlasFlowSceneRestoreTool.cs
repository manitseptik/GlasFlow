using System;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace GlasFlow.Editor
{
    public static class GlasFlowSceneRestoreTool
    {
        private const string ScenePath = "Assets/Scenes/GlasFlowScene.unity";
        private const string JarName = "Kitchen Storage";
        private const string BodyName = "Cylinder.003";
        private const string ProbeName = "Studio_ReflectionProbe";
        private const string UndoLabel = "Restore GlasFlow Scene & Visuals";

        [MenuItem("GlasFlow/Restore Scene & Visuals", false, 2)]
        public static void RestoreScene()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Sahneyi geri yüklemek için Play Mode'dan çıkın.");

            string modelPath = FindAssetPath(JarName, JarName + ".fbx");
            GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
            if (model == null || FindBody(model) == null)
                throw new InvalidOperationException("Kitchen Storage FBX modeli veya Cylinder.003 gövdesi bulunamadı.");

            TMP_FontAsset fredoka = LoadFont("Fredoka-Bold SDF");
            const string turkishLetters = "ÇĞİÖŞÜçğıöşü";
            TMP_FontAsset font = fredoka != null && turkishLetters.All(letter => fredoka.HasCharacter(letter))
                ? fredoka
                : LoadFont("GlasFlow_TurkishSDF");
            if (font == null)
                throw new InvalidOperationException("Türkçe destekli GlasFlow yazı tipi bulunamadı.");

            Material glass = AssetDatabase.LoadAssetAtPath<Material>("Assets/CamMateryal.mat");
            Scene scene = SceneManager.GetSceneByPath(ScenePath);
            if (!scene.isLoaded)
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);

            Transform[] objects = SceneComponents<Transform>(scene);
            Transform jarRig = Array.Find(objects, item => item.name == "GlassJar_Root");
            Renderer defaultBody = Array.Find(objects, item => item.name == "Jar_GlassBody")?.GetComponent<Renderer>();
            Renderer podium = Array.Find(objects, item => item.name == "Podium_MarbleTop")?.GetComponent<Renderer>();
            GameObject jar = FindExistingJar(objects, modelPath);

            Undo.IncrementCurrentGroup();
            int undoGroup = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName(UndoLabel);
            try
            {
                if (jar == null)
                {
                    jar = (GameObject)PrefabUtility.InstantiatePrefab(model, scene);
                    Undo.RegisterCreatedObjectUndo(jar, UndoLabel);
                }

                Renderer body = FindBody(jar);
                if (jarRig != null && jar.transform != jarRig && !jarRig.IsChildOf(jar.transform)
                    && jar.transform.parent != jarRig)
                {
                    Undo.SetTransformParent(jar.transform, jarRig, UndoLabel);
                }

                Undo.RecordObject(jar.transform, UndoLabel);
                jar.transform.localPosition = new Vector3(-0.0024f, 0.0015f, -0.0016f);
                jar.transform.localScale = Vector3.one * 0.35f;
                RecordPrefabChange(jar.transform);

                for (Transform part = body.transform; part != null; part = part.parent)
                {
                    Undo.RecordObject(part.gameObject, UndoLabel);
                    part.gameObject.SetActive(true);
                    RecordPrefabChange(part.gameObject);
                    if (part == jar.transform) break;
                }
                foreach (Renderer renderer in jar.GetComponentsInChildren<Renderer>(true))
                {
                    Undo.RecordObject(renderer, UndoLabel);
                    renderer.enabled = renderer == body;
                    RecordPrefabChange(renderer);
                }
                if (glass != null)
                {
                    Material[] materials = body.sharedMaterials;
                    for (int i = 0; i < materials.Length; i++) materials[i] = glass;
                    body.sharedMaterials = materials;
                    body.sortingOrder = 10;
                    RecordPrefabChange(body);
                }
                FitJarBody(jar.transform, body, defaultBody);
                HideDefaultJar(jarRig, jar.transform);

                RestoreReflectionProbe(scene, body, podium);
                TMP_Text[] texts = SceneComponents<TMP_Text>(scene);
                foreach (TMP_Text text in texts)
                {
                    if (text.font == font) continue;
                    Undo.RecordObject(text, UndoLabel);
                    text.font = font;
                    text.fontSharedMaterial = font.material;
                    RecordPrefabChange(text);
                }

                EditorSceneManager.MarkSceneDirty(scene);
                // Başka bir açık sahnede kaydedilmemiş çalışma varsa yalnızca hedefi kaydet.
                bool otherSceneDirty = Enumerable.Range(0, SceneManager.sceneCount)
                    .Select(SceneManager.GetSceneAt).Any(open => open != scene && open.isDirty);
                bool saved = otherSceneDirty
                    ? EditorSceneManager.SaveScene(scene)
                    : EditorSceneManager.SaveOpenScenes();
                if (!saved) throw new IOException("GlasFlowScene kaydedilemedi.");

                Undo.CollapseUndoOperations(undoGroup);
                Debug.Log($"GlasFlowScene geri yüklendi ve kaydedildi. {texts.Length} TMP bileşeni: {font.name}.");
            }
            catch
            {
                Undo.RevertAllDownToGroup(undoGroup);
                throw;
            }
        }

        private static string FindAssetPath(string search, string fileName)
        {
            return AssetDatabase.FindAssets(search, new[] { "Assets" })
                .Select(AssetDatabase.GUIDToAssetPath)
                .FirstOrDefault(path => string.Equals(Path.GetFileName(path), fileName, StringComparison.OrdinalIgnoreCase));
        }

        private static TMP_FontAsset LoadFont(string name) =>
            AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FindAssetPath(name + " t:TMP_FontAsset", name + ".asset"));

        private static Renderer FindBody(GameObject jar) =>
            Array.Find(jar.GetComponentsInChildren<Renderer>(true), renderer => renderer.name == BodyName);

        private static GameObject FindExistingJar(Transform[] objects, string modelPath)
        {
            foreach (Transform item in objects)
            {
                GameObject instance = item.gameObject;
                if (PrefabUtility.IsAnyPrefabInstanceRoot(instance)
                    && PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(instance) == modelPath
                    && FindBody(instance) != null)
                {
                    return instance;
                }
            }

            // Prefab bağlantısı kaldırılmış veya yalnızca gövdesi bırakılmış modeli de bul.
            foreach (Transform item in objects)
            {
                if (item.name != BodyName || item.GetComponent<Renderer>() == null) continue;
                for (Transform parent = item.parent; parent != null; parent = parent.parent)
                {
                    if (parent.name.StartsWith(JarName, StringComparison.OrdinalIgnoreCase))
                        return parent.gameObject;
                }
                MeshFilter mesh = item.GetComponent<MeshFilter>();
                if (mesh != null && AssetDatabase.GetAssetPath(mesh.sharedMesh) == modelPath)
                    return item.gameObject;
            }
            return null;
        }

        private static void FitJarBody(Transform modelRoot, Renderer body, Renderer defaultBody)
        {
            if (body.transform == modelRoot || defaultBody == null) return;

            // FBX içindeki gövde pivotu modelin merkezinden kayık. Eski kavanozun
            // dolum hacmine hizalarken FBX kökünün konumunu ve ölçeğini koru.
            Bounds target = defaultBody.bounds;
            Bounds current = body.bounds;
            if (current.size.x <= 0f || current.size.y <= 0f || current.size.z <= 0f) return;

            Undo.RecordObject(body.transform, UndoLabel);
            float scale = Mathf.Max(target.size.x / current.size.x, target.size.y / current.size.y,
                target.size.z / current.size.z);
            if (Mathf.Abs(scale - 1f) > 0.0001f) body.transform.localScale *= scale;

            current = body.bounds;
            Vector3 offset = target.center - current.center;
            offset.y = target.min.y - current.min.y;
            if (offset.sqrMagnitude > 0.00000001f) body.transform.position += offset;
            RecordPrefabChange(body.transform);
        }

        private static void HideDefaultJar(Transform jarRig, Transform restoredJar)
        {
            if (jarRig == null) return;
            foreach (Renderer renderer in jarRig.GetComponentsInChildren<Renderer>(true))
            {
                if (renderer.transform.IsChildOf(restoredJar)) continue;
                if (renderer.name != "Jar_GlassBody" && renderer.name != "Jar_ThickBase"
                    && renderer.name != "Jar_TopRim" && !renderer.name.StartsWith("Jar_SoftboxGlint_", StringComparison.Ordinal))
                    continue;
                Undo.RecordObject(renderer, UndoLabel);
                renderer.enabled = false;
                RecordPrefabChange(renderer);
            }
        }

        private static void RestoreReflectionProbe(Scene scene, Renderer body, Renderer podium)
        {
            Vector3 center = podium == null ? body.bounds.center : (body.bounds.center + podium.bounds.center) * 0.5f;
            ReflectionProbe[] probes = SceneComponents<ReflectionProbe>(scene);
            ReflectionProbe probe = Array.Find(probes, item => item.name == ProbeName)
                ?? probes.OrderBy(item => (item.transform.position - center).sqrMagnitude).FirstOrDefault();
            if (probe == null)
            {
                var probeObject = new GameObject(ProbeName);
                SceneManager.MoveGameObjectToScene(probeObject, scene);
                Undo.RegisterCreatedObjectUndo(probeObject, UndoLabel);
                probe = Undo.AddComponent<ReflectionProbe>(probeObject);
                probe.size = new Vector3(6f, 5f, 6f);
                probe.resolution = 128;
            }
            if (probe.name == ProbeName)
            {
                Undo.RecordObject(probe.transform, UndoLabel);
                probe.transform.position = center;
                RecordPrefabChange(probe.transform);
            }
            Undo.RecordObject(probe, UndoLabel);
            probe.enabled = true;
            probe.mode = ReflectionProbeMode.Realtime;
            probe.refreshMode = ReflectionProbeRefreshMode.OnAwake;
            RecordPrefabChange(probe);
        }

        private static T[] SceneComponents<T>(Scene scene) where T : Component =>
            scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<T>(true)).ToArray();

        private static void RecordPrefabChange(UnityEngine.Object target)
        {
            if (PrefabUtility.IsPartOfPrefabInstance(target))
                PrefabUtility.RecordPrefabInstancePropertyModifications(target);
        }
    }
}
