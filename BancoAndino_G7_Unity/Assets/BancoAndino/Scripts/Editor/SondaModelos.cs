using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace BancoAndino.EditorTools
{
    /// <summary>Diagnóstico: informa cómo se importaron los personajes .glb (componentes, clips, tamaño).</summary>
    public static class SondaModelos
    {
        public const string DirPersonajes = "Assets/BancoAndino/Modelos/Personajes";

        [MenuItem("Banco Andino/Diagnóstico/Informar personajes importados")]
        public static void Informar()
        {
            foreach (var guid in AssetDatabase.FindAssets("", new[] { DirPersonajes }))
            {
                var ruta = AssetDatabase.GUIDToAssetPath(guid);
                if (!ruta.EndsWith(".glb")) continue;
                var imp = AssetImporter.GetAtPath(ruta);
                Debug.Log($"[Sonda] {ruta} importer={imp?.GetType().FullName}");
                if (imp != null)
                {
                    var so = new SerializedObject(imp);
                    var it = so.GetIterator();
                    while (it.NextVisible(true))
                        if (it.propertyPath.ToLowerInvariant().Contains("anim") || it.propertyPath.ToLowerInvariant().Contains("scale"))
                            Debug.Log($"[Sonda]   prop {it.propertyPath} = {(it.propertyType == SerializedPropertyType.Enum ? it.enumValueIndex.ToString() : it.propertyType == SerializedPropertyType.Float ? it.floatValue.ToString() : it.propertyType == SerializedPropertyType.Boolean ? it.boolValue.ToString() : it.propertyType.ToString())}");
                }
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(ruta);
                if (go == null) { Debug.Log("[Sonda]   sin GameObject principal"); continue; }
                var comps = go.GetComponentsInChildren<Component>(true).Select(c => c.GetType().Name).Distinct();
                Debug.Log($"[Sonda]   componentes: {string.Join(",", comps)}");
                var clips = AssetDatabase.LoadAllAssetsAtPath(ruta).OfType<AnimationClip>().Select(c => c.name + (c.legacy ? "(L)" : "(M)"));
                Debug.Log($"[Sonda]   clips: {string.Join(",", clips)}");
                var inst = (GameObject)UnityEngine.Object.Instantiate(go);
                var rs = inst.GetComponentsInChildren<Renderer>();
                var b = rs.Length > 0 ? rs[0].bounds : new Bounds();
                foreach (var r in rs) b.Encapsulate(r.bounds);
                Debug.Log($"[Sonda]   bounds size={b.size} center={b.center} rot={go.transform.rotation.eulerAngles} scale={go.transform.localScale}");
                UnityEngine.Object.DestroyImmediate(inst);
            }
            var esc = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/BancoAndino/Modelos/FBX/Escritorio.fbx");
            if (esc != null)
            {
                var i2 = (GameObject)UnityEngine.Object.Instantiate(esc);
                var b2 = i2.GetComponentInChildren<Renderer>().bounds;
                Debug.Log($"[Sonda] Escritorio bounds={b2.size}");
                UnityEngine.Object.DestroyImmediate(i2);
            }
        }

        [MenuItem("Banco Andino/Diagnóstico/Buscar scripts faltantes")]
        public static void ScriptsFaltantes()
        {
            foreach (var ruta in new[] { BancoExploracionBuilder.EscenaExploracion, BancoExploracionBuilder.EscenaMenu, BancoAndinoBuilder.EscenaAR })
            {
                var sc = UnityEditor.SceneManagement.EditorSceneManager.OpenScene(ruta);
                int total = 0;
                foreach (var raiz in sc.GetRootGameObjects())
                    foreach (var t in raiz.GetComponentsInChildren<Transform>(true))
                    {
                        int n = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject);
                        if (n > 0) { total += n; Debug.Log($"[Sonda] Script faltante en {ruta}: {Ruta(t)} ({n})"); }
                    }
                Debug.Log($"[Sonda] {ruta}: {total} scripts faltantes");
            }
            foreach (var guid in AssetDatabase.FindAssets("t:GameObject", new[] { DirPersonajes, "Assets/BancoAndino/Modelos/FBX" }))
            {
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
                if (go == null) continue;
                foreach (var t in go.GetComponentsInChildren<Transform>(true))
                {
                    int n = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject);
                    if (n > 0) Debug.Log($"[Sonda] Script faltante en asset {AssetDatabase.GUIDToAssetPath(guid)}: {t.name} ({n})");
                }
            }
        }

        static string Ruta(Transform t) => t.parent == null ? t.name : Ruta(t.parent) + "/" + t.name;

        public static void ScriptsFaltantesBatch()
        {
            try { ScriptsFaltantes(); EditorApplication.Exit(0); }
            catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
        }

        public static void InformarBatch()
        {
            try { AssetDatabase.Refresh(); Informar(); EditorApplication.Exit(0); }
            catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
        }
    }
}
