using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace BancoAndino.EditorTools
{
    /// <summary>
    /// Construye el juego «Banco Andino · Contrarreloj»: texturas y materiales,
    /// la escena Banco_Exploracion3D (banco recorrible a escala real con
    /// personajes, puntos de navegación e interacciones de los cuatro capítulos),
    /// la escena MainMenu y la lista de escenas de Build Profiles.
    /// Menú: Banco Andino > 2. Construir juego. Batch: BuildJuegoBatch.
    /// </summary>
    public static class BancoExploracionBuilder
    {
        const string Raiz = BancoAndinoBuilder.Raiz;
        const string DirFBX = Raiz + "/Modelos/FBX";
        const string DirTex = Raiz + "/Modelos/Texturas/Generadas";
        const string DirMat = Raiz + "/Materiales/Juego";
        const string DirPersonajes = Raiz + "/Modelos/Personajes";
        public const string EscenaExploracion = Raiz + "/Escenas/Banco_Exploracion3D.unity";
        public const string EscenaMenu = Raiz + "/Escenas/MainMenu.unity";

        const float AltoPared = 3.0f;
        const float GrosorPared = 0.2f;
        const float AltoPuerta = 2.3f;
        const float AnchoPuerta = 1.7f;

        static float S = 2.2f;   // escala de los muebles low-poly a metros reales (se recalcula)
        static readonly Dictionary<string, Material> M = new Dictionary<string, Material>();
        static Transform _mundo;
        static readonly Dictionary<string, HotspotNode> Nodos = new Dictionary<string, HotspotNode>();

        [MenuItem("Banco Andino/2. Construir juego (MainMenu + Exploración 3D)", priority = 2)]
        public static void ConstruirJuego()
        {
            ConfigurarCapas();
            ConfigurarProyecto();
            GenerarTexturas();
            CrearMateriales();
            CalcularEscala();
            ConfigurarPersonajes();
            var esc = AssetDatabase.LoadAssetAtPath<EscenarioData>(BancoAndinoBuilder.RutaEscenario);
            ConstruirExploracion(esc);
            ConstruirMenu(esc);
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(EscenaMenu, true),
                new EditorBuildSettingsScene(EscenaExploracion, true),
                new EditorBuildSettingsScene(BancoAndinoBuilder.EscenaAR, true),
                new EditorBuildSettingsScene(BancoAndinoBuilder.EscenaPreview, false),
            };
            AssetDatabase.SaveAssets();
            Debug.Log("[BancoAndino] JUEGO_CONSTRUIDO escala_muebles=" + S.ToString("0.000"));
        }

        /// <summary>Reconstruye todo: módulos AR (constructor original) y juego.</summary>
        public static void BuildJuegoBatch()
        {
            try
            {
                BancoAndinoBuilder.ConstruirTodo();
                ConstruirJuego();
                EditorSceneManager.OpenScene(EscenaExploracion);
                EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                EditorApplication.Exit(1);
            }
        }

        // ------------------------------------------------------------------
        static void ConfigurarCapas()
        {
            var tm = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var capas = tm.FindProperty("layers");
            void Set(int i, string n) { var p = capas.GetArrayElementAtIndex(i); if (p.stringValue != n) p.stringValue = n; }
            Set(Capas.Navegacion, "Navegacion");
            Set(Capas.Interactivo, "Interactivo");
            Set(Capas.Obstaculo, "Obstaculo");
            Set(Capas.Mueble, "Mueble");
            tm.ApplyModifiedPropertiesWithoutUndo();
        }

        static void ConfigurarProyecto()
        {
            PlayerSettings.productName = "Banco Andino Contrarreloj";
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.minSdkVersion = (AndroidSdkVersions)29;
            PlayerSettings.bundleVersion = "2.2";
            PlayerSettings.Android.bundleVersionCode = 4;
            QualitySettings.shadowDistance = 25f;
            ConfigurarNarracion();
        }

        // ------------------------------------------------------------------
        // Texturas procedurales (guardadas como PNG dentro del proyecto)
        static void GenerarTexturas()
        {
            Directory.CreateDirectory(DirTex);
            var rnd = new System.Random(12);
            float Ruido() => (float)rnd.NextDouble();

            Tex("T_Piso_Baldosa", 256, (x, y) =>
            {
                bool junta = x % 128 < 3 || y % 128 < 3;
                float n = 0.9f + Ruido() * 0.06f;
                var c = new Color(0.84f, 0.85f, 0.86f) * n;
                return junta ? new Color(0.62f, 0.64f, 0.66f) : c;
            });
            Tex("T_Alfombra", 128, (x, y) =>
            {
                float n = 0.85f + Ruido() * 0.2f;
                return new Color(0.16f, 0.27f, 0.32f) * n;
            });
            Tex("T_Pared", 128, (x, y) => new Color(0.9f, 0.9f, 0.88f) * (0.96f + Ruido() * 0.04f));
            Tex("T_Techo", 256, (x, y) =>
            {
                bool marco = x % 128 < 3 || y % 128 < 3;
                return marco ? new Color(0.7f, 0.71f, 0.72f) : new Color(0.93f, 0.93f, 0.92f) * (0.97f + Ruido() * 0.03f);
            });
            Tex("T_Madera", 256, (x, y) =>
            {
                float v = Mathf.Sin((x + Mathf.Sin(y * 0.05f) * 8f) * 0.35f) * 0.5f + 0.5f;
                return Color.Lerp(new Color(0.45f, 0.3f, 0.19f), new Color(0.58f, 0.41f, 0.27f), v * 0.7f + Ruido() * 0.3f);
            });
            Tex("T_Piso_Tecnico", 256, (x, y) =>
            {
                bool junta = x % 64 < 2 || y % 64 < 2;
                bool perfor = (x % 16 == 8) && (y % 16 == 8) && ((x / 64 + y / 64) % 2 == 0);
                var c = new Color(0.52f, 0.55f, 0.58f) * (0.95f + Ruido() * 0.05f);
                return junta ? new Color(0.3f, 0.32f, 0.34f) : perfor ? new Color(0.25f, 0.27f, 0.29f) : c;
            });
            // Frente de rack con servidores 1U/2U, rejillas, bahías de discos, LED y marco (reemplaza la caja lisa).
            var rndRack = new System.Random(5);
            var unidades = new List<int>();
            for (int u = 0; u < 512;) { int h = rndRack.NextDouble() < 0.3 ? 32 : 16; unidades.Add(h); u += h; }
            Tex("T_Rack", 256, (x, y) =>
            {
                if (x < 14 || x > 241) return new Color(0.07f, 0.075f, 0.085f) * ((x % 6 < 2) ? 0.7f : 1f);   // rieles con agujeros
                int acum = 0, idx = 0;
                foreach (var h in unidades) { if (y < acum + h) break; acum += h; idx++; }
                int ly = y - acum, alto = idx < unidades.Count ? unidades[idx] : 16;
                if (ly == 0 || ly == alto - 1) return new Color(0.03f, 0.03f, 0.035f);                       // junta entre equipos
                bool vacio = idx % 7 == 5;
                if (vacio) return new Color(0.05f, 0.05f, 0.055f);                                            // tapa ciega
                var baseC = idx % 3 == 0 ? new Color(0.16f, 0.17f, 0.19f) : new Color(0.12f, 0.125f, 0.14f);
                if (x > 30 && x < 150 && ly > 3 && ly < alto - 3 && (x % 4 < 2)) return baseC * 0.45f;           // rejilla de ventilación
                if (x >= 160 && x < 230 && ly > 2 && ly < alto - 2) return ((x - 160) % 14 < 12) ? new Color(0.2f, 0.21f, 0.23f) : new Color(0.04f, 0.04f, 0.05f);   // bahías de discos
                if (x >= 18 && x < 24 && ly > 4 && ly < 9) return idx % 4 == 1 ? new Color(1f, 0.65f, 0.1f) : new Color(0.2f, 0.95f, 0.45f);   // LED de estado
                return baseC;
            });
            AssetDatabase.Refresh();
            foreach (var n in new[] { "T_Piso_Baldosa", "T_Alfombra", "T_Pared", "T_Techo", "T_Madera", "T_Piso_Tecnico", "T_Rack" })
            {
                if (!(AssetImporter.GetAtPath($"{DirTex}/{n}.png") is TextureImporter ti)) continue;
                ti.wrapMode = TextureWrapMode.Repeat;
                ti.mipmapEnabled = true;
                ti.filterMode = FilterMode.Bilinear;
                ti.textureCompression = TextureImporterCompression.Compressed;
                ti.maxTextureSize = 256;
                ti.SaveAndReimport();
            }
            ConfigurarTexturasPBR();
        }

        const string DirPBR = Raiz + "/Modelos/Texturas/PBR";

        /// <summary>Texturas PBR CC0 de Poly Haven: color (sRGB), normal (OpenGL) y metálico/suavidad (lineal). Máx. 512 px para Android.</summary>
        static void ConfigurarTexturasPBR()
        {
            if (!AssetDatabase.IsValidFolder(DirPBR)) return;
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { DirPBR }))
            {
                var ruta = AssetDatabase.GUIDToAssetPath(guid);
                if (!(AssetImporter.GetAtPath(ruta) is TextureImporter ti)) continue;
                bool normal = ruta.EndsWith("_nor.jpg"), ms = ruta.EndsWith("_ms.png");
                var tipo = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
                bool cambia = ti.textureType != tipo || ti.maxTextureSize != 512 || ti.sRGBTexture == (normal || ms) || ti.wrapMode != TextureWrapMode.Repeat;
                if (!cambia) continue;
                ti.textureType = tipo;
                ti.sRGBTexture = !(normal || ms);
                ti.wrapMode = TextureWrapMode.Repeat;
                ti.mipmapEnabled = true;
                ti.maxTextureSize = 512;
                ti.textureCompression = TextureImporterCompression.Compressed;
                ti.SaveAndReimport();
            }
        }

        /// <summary>Material Standard con mapas PBR (color, normal y suavidad) de una carpeta de DirPBR.</summary>
        static Material MatPBR(string nombre, string tex, Color tinte, Vector2 tiling, float suavidad, float normal = 1f)
        {
            var m = Mat(nombre, tinte, null, tiling, null, suavidad);
            var dif = AssetDatabase.LoadAssetAtPath<Texture2D>($"{DirPBR}/{tex}/{tex}_diff.jpg");
            var nor = AssetDatabase.LoadAssetAtPath<Texture2D>($"{DirPBR}/{tex}/{tex}_nor.jpg");
            var msk = AssetDatabase.LoadAssetAtPath<Texture2D>($"{DirPBR}/{tex}/{tex}_ms.png");
            if (dif == null) { Debug.LogWarning("[BancoAndino] Falta la textura PBR " + tex); return m; }
            m.mainTexture = dif;
            m.mainTextureScale = tiling;
            if (nor != null) { m.SetTexture("_BumpMap", nor); m.SetFloat("_BumpScale", normal); m.EnableKeyword("_NORMALMAP"); }
            if (msk != null)
            {
                m.SetTexture("_MetallicGlossMap", msk);
                m.SetFloat("_GlossMapScale", suavidad);
                m.EnableKeyword("_METALLICGLOSSMAP");
            }
            EditorUtility.SetDirty(m);
            return m;
        }

        static void Tex(string nombre, int tam, Func<int, int, Color> f)
        {
            var t = new Texture2D(tam, tam, TextureFormat.RGB24, false);
            for (int y = 0; y < tam; y++) for (int x = 0; x < tam; x++) t.SetPixel(x, y, f(x, y));
            t.Apply();
            File.WriteAllBytes($"{DirTex}/{nombre}.png", t.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(t);
        }

        // ------------------------------------------------------------------
        static Material Mat(string nombre, Color color, string tex = null, Vector2? tiling = null, Color? emision = null, float brillo = 0.2f, bool fade = false)
        {
            Directory.CreateDirectory(DirMat);
            var ruta = $"{DirMat}/{nombre}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
            bool nuevo = m == null;
            if (nuevo) m = new Material(Shader.Find("Standard"));
            m.color = color;
            m.SetFloat("_Glossiness", brillo);
            m.mainTexture = tex != null ? AssetDatabase.LoadAssetAtPath<Texture2D>($"{DirTex}/{tex}.png") : null;
            m.mainTextureScale = tiling ?? Vector2.one;
            if (emision.HasValue)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", emision.Value);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            }
            else { m.DisableKeyword("_EMISSION"); m.SetColor("_EmissionColor", Color.black); }
            if (fade)
            {
                m.SetFloat("_Mode", 2);
                m.SetOverrideTag("RenderType", "Transparent");
                m.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
                m.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
                m.SetInt("_ZWrite", 0);
                m.DisableKeyword("_ALPHATEST_ON");
                m.EnableKeyword("_ALPHABLEND_ON");
                m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
                m.renderQueue = 3000;
            }
            m.enableInstancing = true;
            if (nuevo) AssetDatabase.CreateAsset(m, ruta); else EditorUtility.SetDirty(m);
            M[nombre] = m;
            return m;
        }

        static void CrearMateriales()
        {
            Mat("J_Piso_Baldosa", Color.white, "T_Piso_Baldosa", new Vector2(1, 1), null, 0.45f);
            Mat("J_Alfombra", Color.white, "T_Alfombra", new Vector2(1, 1), null, 0.05f);
            Mat("J_Piso_Tecnico", Color.white, "T_Piso_Tecnico", new Vector2(1, 1), null, 0.35f);
            Mat("J_Pared", Color.white, "T_Pared", null, null, 0.1f);
            Mat("J_Pared_Petroleo", new Color32(22, 74, 88, 255), "T_Pared", null, null, 0.15f);
            Mat("J_Pared_Gris", new Color32(150, 156, 163, 255), "T_Pared", null, null, 0.12f);
            Mat("J_Techo", Color.white, "T_Techo", new Vector2(1, 1), null, 0.05f);
            Mat("J_Madera", Color.white, "T_Madera", null, null, 0.3f);
            Mat("J_Zocalo", new Color32(48, 56, 64, 255), null, null, null, 0.3f);
            Mat("J_Metal", new Color32(120, 128, 136, 255), null, null, null, 0.55f);
            Mat("J_Metal_Oscuro", new Color32(40, 45, 52, 255), null, null, null, 0.5f);
            // Rack: la textura del frente también es el mapa de emisión (solo brillan los LED y las bahías claras).
            var rack = Mat("J_Rack", Color.white, "T_Rack", Vector2.one, new Color(0.55f, 0.55f, 0.55f), 0.45f);
            rack.SetTexture("_EmissionMap", rack.mainTexture);
            Mat("J_Luz_Calida", new Color(1f, 0.96f, 0.88f), null, null, new Color(1.25f, 1.12f, 0.95f), 0.1f);
            Mat("J_Luz_Fria", new Color(0.85f, 0.94f, 1f), null, null, new Color(0.95f, 1.1f, 1.35f), 0.1f);
            Mat("J_Ventana", new Color(0.62f, 0.8f, 0.92f), null, null, new Color(0.55f, 0.75f, 0.9f), 0.9f);
            Mat("J_Vidrio_Puerta", new Color(0.2f, 0.42f, 0.5f, 0.75f), null, null, null, 0.9f, true);
            Mat("J_Hotspot", new Color(0.22f, 0.84f, 0.9f, 0.85f), null, null, new Color(0.2f, 0.75f, 0.8f), 0.2f, true);
            Mat("J_Marcador", new Color(0.22f, 0.84f, 0.9f), null, null, new Color(0.3f, 1.1f, 1.2f), 0.6f);
            Mat("J_Pantalla_Azul", new Color32(24, 70, 120, 255), null, null, new Color(0.12f, 0.35f, 0.6f), 0.7f);
            Mat("J_Pantalla_Alerta", new Color32(242, 169, 0, 255), null, null, new Color(1f, 0.62f, 0f), 0.7f);
            Mat("J_Pantalla_OK", new Color32(46, 158, 79, 255), null, null, new Color(0.18f, 0.65f, 0.3f), 0.7f);
            Mat("J_Pantalla_Apagada", new Color32(14, 20, 26, 255), null, null, null, 0.8f);
            Mat("J_LED_Apagado", new Color32(59, 66, 75, 255));
            Mat("J_LED_Ambar", new Color32(242, 169, 0, 255), null, null, new Color(1.4f, 0.9f, 0f));
            Mat("J_LED_Verde", new Color32(46, 158, 79, 255), null, null, new Color(0.3f, 1.3f, 0.5f));
            Mat("J_Papel", new Color(0.96f, 0.96f, 0.93f), null, null, null, 0.1f);
            Mat("J_Corcho", new Color32(170, 128, 86, 255), null, null, null, 0.05f);
            Mat("J_Pizarra", new Color(0.95f, 0.96f, 0.97f), null, null, null, 0.6f);
            Mat("J_Exterior", new Color32(38, 44, 52, 255), null, null, null, 0.1f);
            Mat("J_Planta", new Color32(60, 130, 70, 255), null, null, null, 0.2f);

            // Materiales PBR (Poly Haven, CC0): suelos y paredes semirrealistas.
            MatPBR("J_Piso_Marmol", "marble_01", Color.white, Vector2.one, 0.85f, 0.6f);
            MatPBR("J_Piso_Pasillo", "floor_tiles_06", new Color(0.95f, 0.95f, 0.95f), Vector2.one, 0.7f, 0.8f);
            MatPBR("J_Piso_Laminado", "laminate_floor_02", Color.white, Vector2.one, 0.55f, 0.8f);
            MatPBR("J_Piso_Monitoreo", "rubber_tiles", new Color(0.62f, 0.68f, 0.74f), Vector2.one, 0.35f, 0.9f);
            MatPBR("J_Pared", "plastered_wall_04", new Color(0.97f, 0.96f, 0.93f), new Vector2(3, 1), 0.25f, 0.5f);
            MatPBR("J_Pared_Petroleo", "plastered_wall_04", new Color32(32, 92, 108, 255), new Vector2(3, 1), 0.3f, 0.5f);
            MatPBR("J_Pared_Gris", "plastered_wall_04", new Color32(165, 170, 176, 255), new Vector2(2, 1), 0.25f, 0.5f);
            MatPBR("J_Madera", "laminate_floor_02", new Color(0.85f, 0.72f, 0.6f), new Vector2(1, 1), 0.45f, 0.6f);
        }

        // ------------------------------------------------------------------
        static void CalcularEscala()
        {
            var esc = AssetDatabase.LoadAssetAtPath<GameObject>($"{DirFBX}/Escritorio.fbx");
            if (esc == null) return;
            var inst = UnityEngine.Object.Instantiate(esc);
            var b = inst.GetComponentInChildren<Renderer>().bounds;
            UnityEngine.Object.DestroyImmediate(inst);
            if (b.size.y > 0.01f) S = 0.76f / b.size.y;
        }

        static void ConfigurarPersonajes()
        {
            foreach (var guid in AssetDatabase.FindAssets("", new[] { DirPersonajes }))
            {
                var ruta = AssetDatabase.GUIDToAssetPath(guid);
                if (!ruta.EndsWith(".glb")) continue;
                var imp = AssetImporter.GetAtPath(ruta);
                if (imp == null) continue;
                var so = new SerializedObject(imp);
                var p = so.FindProperty("importSettings.animationMethod");
                if (p != null && p.enumValueIndex != 1) { p.enumValueIndex = 1; so.ApplyModifiedPropertiesWithoutUndo(); imp.SaveAndReimport(); }
            }
        }

        // ------------------------------------------------------------------
        // Primitivas de construcción
        static GameObject Caja(string nombre, Transform parent, Vector3 centro, Vector3 tam, string mat, int capa = Capas.Obstaculo, bool collider = true, bool sombra = true)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = nombre;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = centro;
            go.transform.localScale = tam;
            go.layer = capa;
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = M[mat];
            r.shadowCastingMode = sombra ? ShadowCastingMode.On : ShadowCastingMode.Off;
            if (!collider) UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        /// <summary>Plano de suelo o techo con UV en metros (la textura se repite por metro).</summary>
        static GameObject Losa(string nombre, Transform parent, float x0, float z0, float x1, float z1, float y, string mat, bool techo, float metrosPorTile)
        {
            var go = new GameObject(nombre);
            go.transform.SetParent(parent, false);
            go.layer = techo ? 0 : Capas.Obstaculo;
            var mesh = new Mesh { name = nombre };
            var v = new[] { new Vector3(x0, y, z0), new Vector3(x1, y, z0), new Vector3(x1, y, z1), new Vector3(x0, y, z1) };
            mesh.vertices = v;
            mesh.uv = v.Select(p => new Vector2(p.x / metrosPorTile, p.z / metrosPorTile)).ToArray();
            mesh.triangles = techo ? new[] { 0, 1, 2, 0, 2, 3 } : new[] { 0, 2, 1, 0, 3, 2 };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            AssetDatabase.AddObjectToAsset(mesh, AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(RutaMallas()));
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = M[mat];
            r.shadowCastingMode = ShadowCastingMode.Off;
            if (!techo) go.AddComponent<MeshCollider>().sharedMesh = mesh;
            return go;
        }

        static string RutaMallas()
        {
            const string ruta = Raiz + "/Modelos/Mallas_Exploracion.asset";
            if (AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(ruta) == null)
            {
                var contenedor = new Mesh { name = "Contenedor" };
                AssetDatabase.CreateAsset(contenedor, ruta);
            }
            return ruta;
        }

        /// <summary>Pared recta con huecos de puerta. huecos: posición a lo largo de la pared (m desde el inicio) y ancho.</summary>
        static void Pared(string nombre, float x0, float z0, float x1, float z1, string mat, params (float centro, float ancho)[] huecos)
        {
            var p = new GameObject(nombre).transform;
            p.SetParent(_mundo, false);
            var a = new Vector3(x0, 0, z0); var b = new Vector3(x1, 0, z1);
            float largo = Vector3.Distance(a, b);
            var dir = (b - a).normalized;
            bool enX = Mathf.Abs(dir.x) > 0.5f;
            var cortes = new List<(float, float)>();
            float cursor = 0f;
            foreach (var h in huecos.OrderBy(h => h.centro))
            {
                cortes.Add((cursor, h.centro - h.ancho / 2f));
                // dintel sobre la puerta
                var cDintel = a + dir * h.centro + Vector3.up * ((AltoPuerta + AltoPared) / 2f);
                Caja("Dintel", p, cDintel, enX ? new Vector3(h.ancho, AltoPared - AltoPuerta, GrosorPared) : new Vector3(GrosorPared, AltoPared - AltoPuerta, h.ancho), mat, Capas.Obstaculo, true, false);
                // marco de la puerta (sin collider dentro del hueco)
                foreach (float s in new[] { -1f, 1f })
                {
                    var cm = a + dir * (h.centro + s * (h.ancho / 2f + 0.04f)) + Vector3.up * (AltoPuerta / 2f);
                    Caja("Marco", p, cm, enX ? new Vector3(0.08f, AltoPuerta, GrosorPared + 0.06f) : new Vector3(GrosorPared + 0.06f, AltoPuerta, 0.08f), "J_Zocalo", 0, false, false);
                }
                cursor = h.centro + h.ancho / 2f;
            }
            cortes.Add((cursor, largo));
            foreach (var (i0, i1) in cortes)
            {
                if (i1 - i0 < 0.01f) continue;
                var c = a + dir * ((i0 + i1) / 2f) + Vector3.up * (AltoPared / 2f);
                float l = i1 - i0;
                Caja("Tramo", p, c, enX ? new Vector3(l, AltoPared, GrosorPared) : new Vector3(GrosorPared, AltoPared, l), mat, Capas.Obstaculo, true, false);
                var cz = a + dir * ((i0 + i1) / 2f) + Vector3.up * 0.06f;
                Caja("Zocalo", p, cz, enX ? new Vector3(l, 0.12f, GrosorPared + 0.03f) : new Vector3(GrosorPared + 0.03f, 0.12f, l), "J_Zocalo", 0, false, false);
            }
        }

        static GameObject Pieza(string pieza, Transform parent, Vector3 pos, float rotY, float escala = 1f, bool collider = true, string nombre = null)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>($"{DirFBX}/{pieza}.fbx");
            if (model == null) throw new Exception("Falta el modelo " + pieza);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(model);
            go.name = nombre ?? pieza;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(0, rotY, 0) * model.transform.localRotation;
            go.transform.localScale = model.transform.localScale * S * escala;
            foreach (var r in go.GetComponentsInChildren<MeshRenderer>(true))
            {
                r.shadowCastingMode = ShadowCastingMode.On;
                r.receiveShadows = true;
            }
            // Capa Mueble: bloquea el paso, pero el toque alcanza lo que está apoyado encima (CameraController.ResolverRayo).
            if (collider) { Ajustar(go); SetCapa(go, Capas.Mueble); }
            return go;
        }

        /// <summary>
        /// Modelo CC0 de Poly Haven (glTF importado con glTFast), escalado a una altura real
        /// y apoyado en pos.y. collider: caja en la capa Mueble (no tapa toques a lo que hay encima).
        /// </summary>
        static GameObject Decor(string modelo, Transform parent, Vector3 pos, float rotY, float alto, bool collider)
        {
            var ruta = $"{Raiz}/Modelos/PolyHaven/{modelo}/{modelo}.gltf";
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(ruta);
            if (asset == null) { Debug.LogWarning("[BancoAndino] Falta el modelo " + ruta); return null; }
            var go = UnityEngine.Object.Instantiate(asset);
            go.name = modelo;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(0, rotY, 0);
            var rs = go.GetComponentsInChildren<Renderer>(true);
            if (rs.Length == 0) return go;
            Bounds Medir() { var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); return b; }
            var bb = Medir();
            if (bb.size.y > 0.001f) go.transform.localScale *= alto / bb.size.y;
            bb = Medir();
            go.transform.position += Vector3.up * (pos.y - bb.min.y);
            // Solo las piezas de suelo proyectan sombra (rendimiento en Android de gama media).
            foreach (var r in rs) { r.shadowCastingMode = collider ? ShadowCastingMode.On : ShadowCastingMode.Off; r.receiveShadows = true; }
            if (collider) { Ajustar(go); SetCapa(go, Capas.Mueble); }
            else SetCapa(go, 0);
            return go;
        }

        static BoxCollider Ajustar(GameObject go, float margen = 0.01f)
        {
            var rs = go.GetComponentsInChildren<Renderer>(true);
            if (rs.Length == 0) return null;
            var t = go.transform;
            Vector3 min = Vector3.one * float.MaxValue, max = Vector3.one * float.MinValue;
            foreach (var r in rs)
            {
                if (r is SkinnedMeshRenderer) continue;
                var b = r.bounds;
                for (int i = 0; i < 8; i++)
                {
                    var p = new Vector3((i & 1) == 0 ? b.min.x : b.max.x, (i & 2) == 0 ? b.min.y : b.max.y, (i & 4) == 0 ? b.min.z : b.max.z);
                    var lp = t.InverseTransformPoint(p);
                    min = Vector3.Min(min, lp); max = Vector3.Max(max, lp);
                }
            }
            var bc = go.TryGetComponent<BoxCollider>(out var __c) ? __c : go.AddComponent<BoxCollider>();
            var ls = t.lossyScale;
            var m = new Vector3(margen / Mathf.Max(1e-4f, Mathf.Abs(ls.x)), margen / Mathf.Max(1e-4f, Mathf.Abs(ls.y)), margen / Mathf.Max(1e-4f, Mathf.Abs(ls.z)));
            bc.center = (min + max) / 2f;
            bc.size = (max - min) + m * 2f;
            return bc;
        }

        static void SetCapa(GameObject go, int capa)
        {
            foreach (var t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = capa;
        }

        static float RotHacia(Vector3 desde, Vector3 hacia)
        {
            var d = hacia - desde; d.y = 0;
            return d.sqrMagnitude < 1e-4f ? 0f : Quaternion.LookRotation(d).eulerAngles.y;
        }

        /// <summary>Letrero de texto en el mundo. rotY: hacia dónde mira el lector (la cara visible apunta al lado opuesto).</summary>
        static Text Letrero(string nombre, Transform parent, Vector3 pos, float rotY, Vector2 tam, string texto, Color fg, Color? fondo = null, int maxFont = 80)
        {
            var t = UIKit.Etiqueta3D(nombre, parent, Vector3.zero, tam, texto, fg, fondo, maxFont);
            var ct = t.GetComponentInParent<Canvas>(true).transform;
            ct.position = pos;
            ct.rotation = Quaternion.Euler(0, rotY, 0);
            t.supportRichText = true;
            return t;
        }

        // ------------------------------------------------------------------
        static Light Luz(string nombre, Vector3 pos, Color color, float intensidad, float rango)
        {
            var go = new GameObject(nombre);
            go.transform.SetParent(_mundo, false);
            go.transform.localPosition = pos;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = color;
            l.intensity = intensidad;
            l.range = rango;
            l.shadows = LightShadows.None;
            l.renderMode = LightRenderMode.Auto;
            return l;
        }

        static void PanelesTecho(float x0, float z0, float x1, float z1, string mat, float paso = 3f)
        {
            for (float x = x0 + paso / 2f; x < x1; x += paso)
                for (float z = z0 + paso / 2f; z < z1; z += paso)
                    Caja("Panel_Luz", _mundo, new Vector3(x, AltoPared - 0.02f, z), new Vector3(1.2f, 0.03f, 0.6f), mat, 0, false, false);
        }

        // ------------------------------------------------------------------
        static HotspotNode Nodo(string id, string nombre, string zona, Vector3 pos, int capMin, string motivo, float yaw)
        {
            var go = new GameObject("Hotspot_" + id);
            go.transform.SetParent(_mundo, false);
            go.transform.localPosition = new Vector3(pos.x, 0.02f, pos.z);
            go.layer = Capas.Navegacion;
            var n = go.AddComponent<HotspotNode>();
            n.id = id; n.nombre = nombre; n.zona = zona; n.capituloMinimo = capMin; n.motivoBloqueo = motivo; n.yawLlegada = yaw;

            var disco = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            disco.name = "Disco"; UnityEngine.Object.DestroyImmediate(disco.GetComponent<Collider>());
            disco.transform.SetParent(go.transform, false);
            disco.transform.localScale = new Vector3(0.62f, 0.005f, 0.62f);
            disco.layer = Capas.Navegacion;
            var rd = disco.GetComponent<MeshRenderer>(); rd.sharedMaterial = M["J_Hotspot"]; rd.shadowCastingMode = ShadowCastingMode.Off;
            n.disco = rd;

            var anillo = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            anillo.name = "Anillo"; UnityEngine.Object.DestroyImmediate(anillo.GetComponent<Collider>());
            var anilloPadre = new GameObject("AnilloPivote").transform;
            anilloPadre.SetParent(go.transform, false);
            anillo.transform.SetParent(anilloPadre, false);
            anillo.transform.localScale = new Vector3(1.0f, 0.002f, 1.0f);
            anillo.transform.localPosition = new Vector3(0, -0.004f, 0);
            var ra = anillo.GetComponent<MeshRenderer>(); ra.sharedMaterial = M["J_Hotspot"]; ra.shadowCastingMode = ShadowCastingMode.Off;
            n.anillo = ra;

            var flecha = new GameObject("Flecha").transform;
            flecha.SetParent(go.transform, false);
            var f1 = Caja("Chevron_A", flecha, new Vector3(-0.07f, 0, 0), new Vector3(0.05f, 0.05f, 0.22f), "J_Marcador", Capas.Navegacion, false, false);
            f1.transform.localRotation = Quaternion.Euler(0, 0, 45) * Quaternion.Euler(90, 0, 0);
            f1.transform.localRotation = Quaternion.Euler(0, 0, -40);
            f1.transform.localScale = new Vector3(0.05f, 0.2f, 0.05f);
            var f2 = Caja("Chevron_B", flecha, new Vector3(0.07f, 0, 0), new Vector3(0.05f, 0.2f, 0.05f), "J_Marcador", Capas.Navegacion, false, false);
            f2.transform.localRotation = Quaternion.Euler(0, 0, 40);
            n.flecha = flecha;

            n.etiqueta = UIKit.Etiqueta3D("Etiqueta", go.transform, new Vector3(0, 0.75f, 0), new Vector2(1.6f, 0.34f), nombre, Color.white, new Color(0.04f, 0.16f, 0.2f, 0.75f), 70);
            n.etiqueta.supportRichText = true;

            var col = go.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.size = new Vector3(1.3f, 0.5f, 1.3f);
            col.center = new Vector3(0, 0.2f, 0);
            n.zonaToque = col;
            Nodos[id] = n;
            return n;
        }

        static void Unir(string a, string b)
        {
            var na = Nodos[a]; var nb = Nodos[b];
            if (!na.vecinos.Contains(nb)) na.vecinos.Add(nb);
            if (!nb.vecinos.Contains(na)) nb.vecinos.Add(na);
        }

        // ------------------------------------------------------------------
        static InteractableObject Interactivo(GameObject go, string id, string nombre, TipoInteraccion tipo, int capMin, int capMax,
            string evidencia, string objetivo, string descripcion, string contenido = null, int dia = -1, params string[] requisitos)
        {
            SetCapa(go, Capas.Interactivo);
            var col = go.GetComponent<Collider>();
            if (col == null) col = Ajustar(go, 0.04f);
            var io = go.AddComponent<InteractableObject>();
            io.id = id; io.nombre = nombre; io.tipo = tipo; io.capituloMinimo = capMin; io.capituloMaximo = capMax;
            io.evidenciaId = evidencia; io.objetivoId = objetivo; io.descripcion = descripcion; io.contenidoId = contenido; io.dia = dia;
            io.requisitos = requisitos.ToList();
            var b = col.bounds;
            float tam = Mathf.Max(b.size.x, b.size.y, b.size.z);
            io.distanciaInspeccion = Mathf.Clamp(tam * 1.7f + 0.35f, 0.7f, 3.5f);
            io.distanciaMin = io.distanciaInspeccion * 0.5f;
            io.distanciaMax = io.distanciaInspeccion * 1.8f;

            // Marcador: rombo flotante discreto (InteractableObject compensa la escala del padre)
            var mm = new GameObject("MarcadorPivote").transform;
            mm.SetParent(go.transform, false);
            mm.position = new Vector3(b.center.x, b.max.y + 0.28f, b.center.z);
            mm.rotation = Quaternion.identity;
            var ls = go.transform.lossyScale;
            mm.localScale = new Vector3(0.12f / Mathf.Max(1e-4f, Mathf.Abs(ls.x)), 0.12f / Mathf.Max(1e-4f, Mathf.Abs(ls.y)), 0.12f / Mathf.Max(1e-4f, Mathf.Abs(ls.z)));
            var m = GameObject.CreatePrimitive(PrimitiveType.Cube);
            m.name = "Marcador";
            UnityEngine.Object.DestroyImmediate(m.GetComponent<Collider>());
            m.transform.SetParent(mm, false);
            m.transform.localRotation = Quaternion.Euler(45, 0, 45);
            m.layer = 0;
            var mr = m.GetComponent<MeshRenderer>(); mr.sharedMaterial = M["J_Marcador"]; mr.shadowCastingMode = ShadowCastingMode.Off;
            io.marcador = mm;
            io.marcadorRenderer = mr;
            return io;
        }

        static GameObject Personaje(string glb, string nombre, Vector3 pos, Vector3 mirarA, float altura = 1.74f)
        {
            var root = new GameObject("NPC_" + nombre.Split(' ')[0]);
            root.transform.SetParent(_mundo, false);
            root.transform.localPosition = pos;
            root.transform.rotation = Quaternion.Euler(0, RotHacia(pos, mirarA), 0);
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>($"{DirPersonajes}/{glb}.glb");
            GameObject modelo;
            if (asset != null)
            {
                modelo = (GameObject)PrefabUtility.InstantiatePrefab(asset);
                modelo.transform.SetParent(root.transform, false);
                var rs = modelo.GetComponentsInChildren<Renderer>();
                var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
                float k = altura / Mathf.Max(0.1f, b.size.y);
                modelo.transform.localScale = Vector3.one * k;
                rs = modelo.GetComponentsInChildren<Renderer>();
                b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
                modelo.transform.position += Vector3.up * (pos.y - b.min.y);
                foreach (var smr in modelo.GetComponentsInChildren<SkinnedMeshRenderer>())
                {
                    smr.updateWhenOffscreen = false;
                    smr.shadowCastingMode = ShadowCastingMode.On;
                    smr.quality = SkinQuality.Bone2;
                }
                var anim = modelo.GetComponentInChildren<Animation>();
                if (anim != null) { anim.playAutomatically = false; anim.cullingType = AnimationCullingType.BasedOnRenderers; }
            }
            else
            {
                // Respaldo si no se importó el modelo: figura simple.
                modelo = new GameObject("Figura");
                modelo.transform.SetParent(root.transform, false);
                Caja("Cuerpo", modelo.transform, new Vector3(0, 0.9f, 0), new Vector3(0.45f, 1.1f, 0.28f), "J_Pared_Petroleo", 0, false);
                Caja("Cabeza", modelo.transform, new Vector3(0, 1.6f, 0), new Vector3(0.24f, 0.26f, 0.24f), "J_Papel", 0, false);
            }
            var cap = root.AddComponent<CapsuleCollider>();
            cap.center = new Vector3(0, altura / 2f, 0);
            cap.height = altura;
            cap.radius = 0.32f;
            var npc = root.AddComponent<NPCController>();
            npc.nombre = nombre;
            npc.modelo = modelo.transform;
            return root;
        }

        // ------------------------------------------------------------------
        static Text Pantalla(string nombre, Transform parent, Vector3 pos, float rotYLector, Vector2 tam, string mat, string texto, Color colorTexto, out Renderer pantalla)
        {
            var go = new GameObject(nombre);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(0, rotYLector, 0);
            Caja("Marco", go.transform, Vector3.zero, new Vector3(tam.x + 0.05f, tam.y + 0.05f, 0.04f), "J_Metal_Oscuro", Capas.Obstaculo, true);
            var p = Caja("Pantalla", go.transform, new Vector3(0, 0, -0.022f), new Vector3(tam.x, tam.y, 0.004f), mat, 0, false, false);
            pantalla = p.GetComponent<Renderer>();
            var t = UIKit.Etiqueta3D("Texto", go.transform, new Vector3(0, 0, -0.026f), tam * 0.92f, texto, colorTexto, null, 70);
            t.supportRichText = true;
            return t;
        }

        static GameObject Monitor(string nombre, Transform parent, Vector3 posBaseMesa, float rotYLector, string mat, string texto, Color colorTexto, out Renderer pantalla, out Text txt)
        {
            var go = new GameObject(nombre);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = posBaseMesa;
            go.transform.localRotation = Quaternion.Euler(0, rotYLector, 0);
            Caja("Pie", go.transform, new Vector3(0, 0.01f, 0.05f), new Vector3(0.22f, 0.02f, 0.16f), "J_Metal_Oscuro", Capas.Obstaculo);
            Caja("Brazo", go.transform, new Vector3(0, 0.17f, 0.06f), new Vector3(0.05f, 0.32f, 0.03f), "J_Metal_Oscuro", Capas.Obstaculo);
            txt = Pantalla("Pantalla", go.transform, new Vector3(0, 0.42f, 0.03f), 0, new Vector2(0.58f, 0.34f), mat, texto, colorTexto, out pantalla);
            return go;
        }

        // ------------------------------------------------------------------
        static void ConstruirExploracion(EscenarioData esc)
        {
            Nodos.Clear();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            AssetDatabase.DeleteAsset(Raiz + "/Modelos/Mallas_Exploracion.asset");   // evita acumular mallas al reconstruir
            _mundo = new GameObject("Banco_Andino").transform;

            // Cámara
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color32(18, 26, 34, 255);
            cam.fieldOfView = 62f;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 70f;
            camGo.AddComponent<AudioListener>();
            camGo.AddComponent<CameraController>();
            camGo.transform.position = new Vector3(0, 1.6f, -13.6f);

            Iluminacion();
            ConstruirEdificio();
            var nav = ConstruirNodos();
            ConstruirContenido();

            // Sistemas
            var sys = new GameObject("Sistema_Juego");
            var story = sys.AddComponent<StoryManager>();
            story.escenario = esc;
            sys.AddComponent<UIManager>();
            sys.AddComponent<DialogueManager>();
            sys.AddComponent<IncidentTimer>();
            sys.AddComponent<PlanBuilder>();
            var navComp = sys.AddComponent<HotspotNavigation>();
            navComp.nodos = Nodos.Values.ToList();
            navComp.nodoInicial = Nodos["entrada"];
            sys.AddComponent<GuiaNarrada>();       // tutorial y guía narrada de cada objetivo
            sys.AddComponent<CinematicaIntro>();   // cinemática inicial (planos por defecto en el componente)
            var es = new GameObject("EventSystem", typeof(EventSystem));
            es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();

            ValidarRutas();
            var sondas = SondasReflejo();
            EditorSceneManager.SaveScene(scene, EscenaExploracion);
            HornearSondas(sondas);
            EditorSceneManager.SaveScene(scene, EscenaExploracion);
        }

        /// <summary>Sondas de reflejo por zona (mármol, pantallas y metal reflejan la sala). Se hornean: sin coste en el teléfono.</summary>
        static List<ReflectionProbe> SondasReflejo()
        {
            var lista = new List<ReflectionProbe>();
            var raiz = new GameObject("Sondas_Reflejo").transform;
            raiz.SetParent(_mundo, false);
            foreach (var (n, c, t) in new[]
            {
                ("Recepcion", new Vector3(0, 1.5f, -9.5f), new Vector3(14, 3, 11.5f)),
                ("Pasillo", new Vector3(0, 1.5f, 6f), new Vector3(3, 3, 20)),
                ("Operaciones", new Vector3(-6.75f, 1.5f, 1.75f), new Vector3(10.5f, 3, 11.5f)),
                ("Monitoreo", new Vector3(6.75f, 1.5f, 1.75f), new Vector3(10.5f, 3, 11.5f)),
                ("Servidores", new Vector3(-6.75f, 1.5f, 11.75f), new Vector3(10.5f, 3, 8.5f)),
                ("Crisis", new Vector3(6.75f, 1.5f, 11.75f), new Vector3(10.5f, 3, 8.5f)),
            })
            {
                var go = new GameObject("Sonda_" + n);
                go.transform.SetParent(raiz, false);
                go.transform.position = c;
                var p = go.AddComponent<ReflectionProbe>();
                p.mode = ReflectionProbeMode.Baked;
                p.size = t;
                p.boxProjection = true;
                p.resolution = 64;
                p.intensity = 0.8f;
                lista.Add(p);
            }
            return lista;
        }

        static void HornearSondas(List<ReflectionProbe> sondas)
        {
            var dir = Path.GetDirectoryName(EscenaExploracion).Replace('\\', '/') + "/Banco_Exploracion3D";
            Directory.CreateDirectory(dir);
            int ok = 0;
            foreach (var p in sondas)
            {
                try { if (Lightmapping.BakeReflectionProbe(p, $"{dir}/{p.name}.exr")) ok++; }
                catch (Exception e) { Debug.LogWarning("[BancoAndino] No se pudo hornear " + p.name + ": " + e.Message); }
            }
            Debug.Log($"[BancoAndino] Sondas de reflejo horneadas: {ok}/{sondas.Count}");
        }

        /// <summary>Narración: mono, Vorbis comprimida en memoria (los WAV del proyecto no pesan en el APK).</summary>
        static void ConfigurarNarracion()
        {
            const string dir = Raiz + "/Resources/Narracion";
            if (!AssetDatabase.IsValidFolder(dir)) { Debug.LogWarning("[BancoAndino] Falta la carpeta de narración " + dir); return; }
            foreach (var guid in AssetDatabase.FindAssets("t:AudioClip", new[] { dir }))
            {
                var imp = AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(guid)) as AudioImporter;
                if (imp == null) continue;
                var s = imp.defaultSampleSettings;
                if (imp.forceToMono && s.compressionFormat == AudioCompressionFormat.Vorbis && s.loadType == AudioClipLoadType.CompressedInMemory) continue;
                imp.forceToMono = true;
                s.loadType = AudioClipLoadType.CompressedInMemory;
                s.compressionFormat = AudioCompressionFormat.Vorbis;
                s.quality = 0.7f;
                imp.defaultSampleSettings = s;
                imp.SaveAndReimport();
            }
        }

        static void Iluminacion()
        {
            var sol = new GameObject("Luz_Principal").AddComponent<Light>();
            sol.type = LightType.Directional;
            sol.intensity = 0.45f;
            sol.color = new Color(1f, 0.95f, 0.88f);
            sol.shadows = LightShadows.Soft;
            sol.shadowStrength = 0.6f;
            sol.transform.rotation = Quaternion.Euler(62f, -32f, 0f);
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.56f, 0.6f, 0.66f);
            RenderSettings.ambientEquatorColor = new Color(0.42f, 0.44f, 0.47f);
            RenderSettings.ambientGroundColor = new Color(0.22f, 0.23f, 0.25f);
            RenderSettings.skybox = null;
            RenderSettings.fog = false;
        }

        static void ConstruirEdificio()
        {
            var suelos = new GameObject("Suelos").transform; suelos.SetParent(_mundo, false);
            var techos = new GameObject("Techos").transform; techos.SetParent(_mundo, false);

            // Suelos por zona
            // Suelos PBR: mármol en el área pública, baldosa en el pasillo, laminado en oficinas, caucho técnico en monitoreo.
            Losa("Suelo_Vestibulo", suelos, -3, -15.5f, 3, -12, 0, "J_Piso_Marmol", false, 2.5f);
            Losa("Suelo_Recepcion", suelos, -7, -12, 7, -4, 0, "J_Piso_Marmol", false, 2.5f);
            Losa("Suelo_Pasillo", suelos, -1.5f, -4, 1.5f, 16, 0, "J_Piso_Pasillo", false, 2f);
            Losa("Suelo_Operaciones", suelos, -12, -4, -1.5f, 7.5f, 0, "J_Piso_Laminado", false, 2.2f);
            Losa("Suelo_Monitoreo", suelos, 1.5f, -4, 12, 7.5f, 0, "J_Piso_Monitoreo", false, 1.6f);
            Losa("Suelo_Servidores", suelos, -12, 7.5f, -1.5f, 16, 0, "J_Piso_Tecnico", false, 0.6f);
            Losa("Suelo_Crisis", suelos, 1.5f, 7.5f, 12, 16, 0, "J_Piso_Laminado", false, 2.2f);
            Losa("Techo", techos, -12, -15.5f, 12, 16, AltoPared, "J_Techo", true, 1.2f);

            // Paredes exteriores y divisiones (huecos: distancia desde el inicio de cada tramo)
            Pared("Pared_Vestibulo_O", -3, -15.5f, -3, -12, "J_Pared_Gris");
            Pared("Pared_Vestibulo_E", 3, -15.5f, 3, -12, "J_Pared_Gris");
            Pared("Pared_Vestibulo_S", -3, -15.5f, 3, -15.5f, "J_Pared_Petroleo");
            Pared("Fachada_Recepcion", -7, -12, 7, -12, "J_Pared", (7f, 3.0f));
            Pared("Pared_Recepcion_O", -7, -12, -7, -4, "J_Pared");
            Pared("Pared_Recepcion_E", 7, -12, 7, -4, "J_Pared");
            Pared("Pared_Recepcion_N_O", -12, -4, -1.5f, -4, "J_Pared");
            Pared("Pared_Recepcion_N_E", 1.5f, -4, 12, -4, "J_Pared");
            Pared("Pared_Exterior_O", -12, -4, -12, 16, "J_Pared");
            Pared("Pared_Exterior_E", 12, -4, 12, 16, "J_Pared");
            Pared("Pared_Exterior_N", -12, 16, 12, 16, "J_Pared");
            Pared("Pasillo_O", -1.5f, -4, -1.5f, 16, "J_Pared_Petroleo", (5f, AnchoPuerta), (15.5f, AnchoPuerta));
            Pared("Pasillo_E", 1.5f, -4, 1.5f, 16, "J_Pared_Petroleo", (5f, AnchoPuerta), (15.5f, AnchoPuerta));
            Pared("Division_Ops_Servidores", -12, 7.5f, -1.5f, 7.5f, "J_Pared");
            Pared("Division_Mon_Crisis", 1.5f, 7.5f, 12, 7.5f, "J_Pared");

            // Ventanas falsas (luz exterior) para dar profundidad
            foreach (var (pos, rot, ancho) in new[]
            {
                (new Vector3(-11.88f, 1.7f, 4.8f), 90f, 2.4f),
                (new Vector3(-4.5f, 1.8f, -11.88f), 0f, 3.0f), (new Vector3(4.5f, 1.8f, -11.88f), 0f, 3.0f),
                (new Vector3(7.5f, 1.7f, 15.88f), 180f, 3.0f),
            })
            {
                var v = Caja("Ventana", _mundo, pos, new Vector3(ancho, 1.3f, 0.02f), "J_Ventana", 0, false, false);
                v.transform.rotation = Quaternion.Euler(0, rot, 0);
                for (int i = 1; i < 3; i++)
                {
                    var parteluz = Caja("Parteluz", v.transform, new Vector3(-0.5f + i / 3f, 0, -0.6f), new Vector3(0.02f, 1f, 1f), "J_Zocalo", 0, false, false);
                }
            }

            // Luces y paneles de techo
            PanelesTecho(-3, -15.5f, 3, -12, "J_Luz_Calida", 3f);
            PanelesTecho(-7, -12, 7, -4, "J_Luz_Calida", 3.5f);
            PanelesTecho(-1.5f, -4, 1.5f, 16, "J_Luz_Calida", 3f);
            PanelesTecho(-12, -4, -1.5f, 7.5f, "J_Luz_Calida", 3.5f);
            PanelesTecho(1.5f, -4, 12, 7.5f, "J_Luz_Fria", 3.5f);
            PanelesTecho(-12, 7.5f, -1.5f, 16, "J_Luz_Fria", 3f);
            PanelesTecho(1.5f, 7.5f, 12, 16, "J_Luz_Calida", 3.5f);
            Color calida = new Color(1f, 0.87f, 0.72f), neutra = new Color(1f, 0.95f, 0.9f), fria = new Color(0.72f, 0.86f, 1f), azul = new Color(0.55f, 0.75f, 1f);
            Luz("Luz_Vestibulo", new Vector3(0, 2.6f, -13.8f), calida, 0.9f, 7f);
            Luz("Luz_Recepcion_A", new Vector3(-3.5f, 2.6f, -8), calida, 1.1f, 9f);
            Luz("Luz_Recepcion_B", new Vector3(3.5f, 2.6f, -8), calida, 1.1f, 9f);
            Luz("Luz_Pasillo_A", new Vector3(0, 2.6f, 1), neutra, 0.8f, 8f);
            Luz("Luz_Pasillo_B", new Vector3(0, 2.6f, 11), neutra, 0.8f, 8f);
            Luz("Luz_Ops_A", new Vector3(-5, 2.6f, 0), calida, 1.1f, 9f);
            Luz("Luz_Ops_B", new Vector3(-9, 2.6f, 4.5f), calida, 1.0f, 8f);
            Luz("Luz_Mon_A", new Vector3(5, 2.6f, 0), fria, 1.0f, 9f);
            Luz("Luz_Mon_B", new Vector3(9.5f, 2.6f, 3.5f), fria, 1.0f, 8f).gameObject.AddComponent<LuzViva>();
            Luz("Luz_Servidores_A", new Vector3(-4.5f, 2.6f, 11.5f), azul, 1.1f, 8f).gameObject.AddComponent<LuzViva>();
            Luz("Luz_Servidores_B", new Vector3(-9, 2.6f, 11.5f), azul, 1.1f, 8f);
            Luz("Luz_Crisis_A", new Vector3(5, 2.6f, 11.5f), neutra, 1.0f, 9f);
            Luz("Luz_Crisis_B", new Vector3(9, 2.6f, 13.5f), calida, 1.0f, 8f);

            // Fondo exterior visible por la entrada (puerta del vestíbulo)
            Caja("Puerta_Calle", _mundo, new Vector3(0, 1.2f, -15.35f), new Vector3(2.2f, 2.4f, 0.06f), "J_Vidrio_Puerta", Capas.Obstaculo, true, false);
            Letrero("Letrero_Calle", _mundo, new Vector3(0, 2.62f, -15.36f), 180f, new Vector2(2.4f, 0.3f), "SALIDA", UIKit.GrisClaro);
        }

        static HotspotNavigation ConstruirNodos()
        {
            const string bloqueoMon = "La sala de monitoreo se abre en el capítulo 2 (sábado 6).";
            const string bloqueoServ = "La sala de servidores se abre en el capítulo 2 (sábado 6).";
            const string bloqueoCrisis = "La sala de crisis se abre en el capítulo 3 (lunes 8).";
            Nodo("entrada", "Entrada", "recepcion", new Vector3(0, 0, -13.6f), 0, "", 0f);
            Nodo("recepcion", "Recepción", "recepcion", new Vector3(0, 0, -9f), 0, "", 0f);
            Nodo("pasillo_sur", "Pasillo principal", "pasillo", new Vector3(0, 0, 1f), 0, "", 0f);
            Nodo("ops_escritorios", "Operaciones", "operaciones", new Vector3(-5f, 0, 1f), 0, "", -60f);
            Nodo("ops_impresora", "Impresora", "operaciones", new Vector3(-8.8f, 0, 4.2f), 0, "", -50f);
            Nodo("mon_entrada", "Monitoreo de seguridad", "monitoreo", new Vector3(5f, 0, 1f), 2, bloqueoMon, 60f);
            Nodo("mon_terminal", "Estación SWIFT", "monitoreo", new Vector3(8.6f, 0, 3.6f), 2, bloqueoMon, 75f);
            Nodo("pasillo_norte", "Pasillo norte", "pasillo", new Vector3(0, 0, 11.5f), 0, "", 0f);
            Nodo("servidores", "Sala de servidores", "servidores", new Vector3(-6f, 0, 11.5f), 2, bloqueoServ, -90f);
            Nodo("crisis_entrada", "Sala de crisis", "crisis", new Vector3(5f, 0, 11.5f), 3, bloqueoCrisis, 70f);
            Nodo("crisis_mesa", "Mesa de coordinación", "crisis", new Vector3(8.4f, 0, 11.4f), 3, bloqueoCrisis, 30f);
            Unir("entrada", "recepcion");
            Unir("recepcion", "pasillo_sur");
            Unir("pasillo_sur", "ops_escritorios");
            Unir("ops_escritorios", "ops_impresora");
            Unir("pasillo_sur", "mon_entrada");
            Unir("mon_entrada", "mon_terminal");
            Unir("pasillo_sur", "pasillo_norte");
            Unir("pasillo_norte", "servidores");
            Unir("pasillo_norte", "crisis_entrada");
            Unir("crisis_entrada", "crisis_mesa");

            // Puertas que se abren por capítulo (el hueco está en x=±1,5; z=1 y z=11,5)
            Puerta("Puerta_Monitoreo", new Vector3(1.5f, 0, 1f), 2, "MONITOREO DE SEGURIDAD", "Disponible el sábado 6 · Capítulo 2");
            Puerta("Puerta_Servidores", new Vector3(-1.5f, 0, 11.5f), 2, "SALA DE SERVIDORES", "Disponible el sábado 6 · Capítulo 2");
            Puerta("Puerta_Crisis", new Vector3(1.5f, 0, 11.5f), 3, "COMUNICACIONES · SALA DE CRISIS", "Disponible el lunes 8 · Capítulo 3");
            return null;
        }

        static void Puerta(string nombre, Vector3 hueco, int capMin, string sala, string motivo)
        {
            var root = new GameObject(nombre).transform;
            root.SetParent(_mundo, false);
            root.localPosition = hueco;
            var hoja = Caja("Hoja", root, new Vector3(0, AltoPuerta / 2f, 0), new Vector3(0.06f, AltoPuerta - 0.02f, AnchoPuerta - 0.04f), "J_Vidrio_Puerta", Capas.Obstaculo, true, false);
            Caja("Tirador", hoja.transform, new Vector3(-1.2f, 0, 0.35f), new Vector3(1.2f, 0.18f, 0.03f), "J_Metal", 0, false, false);
            var pz = root.gameObject.AddComponent<PuertaZona>();
            pz.capituloMinimo = capMin;
            pz.hoja = hoja.transform;
            pz.desplazamientoAbierta = new Vector3(0, 0, AnchoPuerta - 0.1f);
            pz.bloqueo = hoja.GetComponent<Collider>();
            float lado = hueco.x > 0 ? -1f : 1f;      // el letrero mira hacia el pasillo
            float rot = hueco.x > 0 ? 90f : -90f;
            Letrero("Sala", root, root.position + new Vector3(lado * 0.12f, AltoPuerta + 0.35f, 0), rot, new Vector2(1.9f, 0.3f), sala, Color.white, new Color(0.05f, 0.2f, 0.24f, 0.95f), 60);
            pz.letrero = Letrero("Estado", root, root.position + new Vector3(lado * 0.12f, 1.55f, 0), rot, new Vector2(1.4f, 0.32f), motivo, UIKit.Ambar, new Color(0, 0, 0, 0.6f), 50);
            pz.textoCerrada = "Acceso restringido\n" + motivo;
            pz.textoAbierta = "";
        }

        // ------------------------------------------------------------------
        static void ConstruirContenido()
        {
            Recepcion();
            Operaciones();
            Monitoreo();
            Servidores();
            Crisis();
            Pasillo();
        }

        static void Recepcion()
        {
            var z = new GameObject("Zona_Recepcion").transform; z.SetParent(_mundo, false);
            // Identidad del banco en la pared del fondo (vista al entrar)
            var marca = Caja("Panel_Marca", z, new Vector3(-4.2f, 2.0f, -4.12f), new Vector3(4.2f, 1.2f, 0.06f), "J_Pared_Petroleo", 0, false, false);
            Caja("Franja_Cian", z, new Vector3(-4.2f, 1.45f, -4.16f), new Vector3(4.2f, 0.05f, 0.02f), "J_Marcador", 0, false, false);
            Letrero("Logo", z, new Vector3(-4.2f, 2.12f, -4.18f), 0f, new Vector2(3.8f, 0.55f), "BANCO ANDINO", Color.white, null, 240);
            Letrero("Lema", z, new Vector3(-4.2f, 1.7f, -4.18f), 0f, new Vector2(3.6f, 0.22f), "Confianza que se protege", UIKit.Cian, null, 110);
            Letrero("Letrero_Recepcion", z, new Vector3(4.6f, 2.55f, -4.18f), 0f, new Vector2(2.4f, 0.3f), "RECEPCIÓN · OFICINAS ▲", Color.white, new Color(0.05f, 0.2f, 0.24f, 0.95f));
            Letrero("Letrero_Vestibulo", z, new Vector3(0, 2.62f, -12.13f), 0f, new Vector2(2.6f, 0.32f), "BIENVENIDO · BANCO ANDINO", UIKit.Cian, new Color(0.05f, 0.2f, 0.24f, 0.95f));

            // Mostrador
            Caja("Mostrador", z, new Vector3(4.3f, 0.55f, -6.9f), new Vector3(3.4f, 1.1f, 0.7f), "J_Madera");
            Caja("Mostrador_Cubierta", z, new Vector3(4.3f, 1.12f, -6.9f), new Vector3(3.6f, 0.05f, 0.85f), "J_Pared_Petroleo", Capas.Obstaculo);
            var monRec = Monitor("Monitor_Recepcion", z, new Vector3(5.2f, 1.145f, -6.75f), 0f, "J_Pantalla_Azul", "BANCO ANDINO\nTurnos", Color.white, out _, out _);
            monRec.transform.localScale = Vector3.one * 0.7f;
            Decor("potted_plant_02", z, new Vector3(6.3f, 0, -11.3f), 20f, 1.35f, true);
            Decor("potted_plant_02", z, new Vector3(-6.3f, 0, -11.3f), 140f, 1.35f, true);
            Pieza("Planta", z, new Vector3(-6.4f, 0, -4.6f), 0, 1.2f);
            Decor("potted_plant_04", z, new Vector3(5.85f, 1.145f, -6.75f), 0f, 0.22f, false);
            Decor("hanging_picture_frame_01", z, new Vector3(-6.88f, 1.35f, -7.6f), 90f, 0.8f, false);
            Decor("hanging_picture_frame_02", z, new Vector3(6.88f, 1.35f, -9.6f), -90f, 0.8f, false);
            Decor("korean_fire_extinguisher_01", z, new Vector3(2.8f, 0.0f, -11.75f), 0f, 0.55f, false);

            // Tableta de las tarjetas AR (la realidad aumentada forma parte de la historia)
            var tableta = Caja("Tableta_AR", z, new Vector3(4.35f, 1.16f, -7.0f), new Vector3(0.3f, 0.02f, 0.21f), "J_Metal_Oscuro", Capas.Interactivo, true);
            tableta.transform.localRotation = Quaternion.Euler(0, -12f, 0);
            var pantTab = Caja("Pantalla", tableta.transform, new Vector3(0, 0.55f, 0), new Vector3(0.88f, 0.2f, 0.85f), "J_Pantalla_Azul", 0, false, false);
            var tTab = UIKit.Etiqueta3D("Texto_Tableta_AR", z, new Vector3(4.35f, 1.178f, -7.0f), new Vector2(0.25f, 0.16f), "TARJETAS AR\ndel caso", Color.white, null, 50);
            tTab.canvas.transform.rotation = Quaternion.Euler(90f, -12f, 0f);
            Interactivo(tableta, "tableta_ar", "Tableta · tarjetas AR del caso", TipoInteraccion.AR, 0, 5, null, null,
                "Abre la cámara para ver los cuatro días del caso sobre las tarjetas impresas. Tus evidencias y decisiones se comparten.");
            for (int i = 0; i < 3; i++) Pieza("Silla", z, new Vector3(-6.3f, 0, -9.6f + i * 0.9f), 90f, 1f);
            Pieza("Mesa_Coordinacion", z, new Vector3(-5.3f, 0, -8.7f), 0, 0.55f);

            // Carmen (jefa de Seguridad) y el expediente
            var carmen = Personaje("Quaternius_Woman", Guion.Carmen, new Vector3(-1.9f, 0, -7.6f), new Vector3(0, 0, -10.5f));
            Interactivo(carmen, "npc_carmen", "Carmen · Jefa de Seguridad", TipoInteraccion.Dialogo, 0, 5, null, "hablar_carmen", "", "carmen_intro");
            var exp = Pieza("Carpetas", z, new Vector3(3.3f, 1.15f, -6.95f), 20f, 1.4f, false, "Expediente");
            Interactivo(exp, "expediente", "Expediente del caso", TipoInteraccion.Inspeccionar, 0, 5, "ev_expediente", "revisar_expediente",
                "Carpeta del encargo. Cronología de cuatro días: viernes 5, sábado 6, lunes 8 y martes 9 de febrero de 2016. Objetivo: entender por qué no hubo respuesta a tiempo y proponer el plan correcto.", null, -1, "hablar_carmen");
        }

        static void Operaciones()
        {
            var z = new GameObject("Zona_Operaciones").transform; z.SetParent(_mundo, false);
            Letrero("Letrero_Ops", z, new Vector3(-1.38f, 2.65f, 1f), -90f, new Vector2(1.8f, 0.3f), "OPERACIONES", Color.white, new Color(0.05f, 0.2f, 0.24f, 0.95f));

            // Escritorios del personal (zona sur, fuera de las rutas)
            foreach (var (pos, rot) in new[] { (new Vector3(-7.0f, 0, -2.3f), 0f), (new Vector3(-10.0f, 0, -2.3f), 0f), (new Vector3(-4.0f, 0, -2.3f), 0f) })
            {
                Pieza("Escritorio", z, pos, rot, 1.25f);
                Pieza("Silla", z, pos + new Vector3(0, 0, 0.75f), 180f, 1f);
                Monitor("Monitor", z, pos + new Vector3(0, 0.76f, -0.12f), 180f, "J_Pantalla_Azul", "OPERACIONES\nTransferencias", Color.white, out _, out _).transform.localScale = Vector3.one * 0.75f;
                Pieza("Teclado", z, pos + new Vector3(0, 0.76f, 0.12f), 180f, 1f, false);
            }
            Pieza("Archivador_Alto", z, new Vector3(-11.6f, 0, 1.6f), -90f, 1.1f);
            Pieza("Archivador_Alto", z, new Vector3(-11.6f, 0, -0.4f), -90f, 1.1f);
            Pieza("Planta", z, new Vector3(-2.2f, 0, 6.8f), 0, 1.3f);
            Decor("hanging_picture_frame_01", z, new Vector3(-6.0f, 1.45f, 7.38f), 180f, 0.7f, false);
            Decor("korean_fire_extinguisher_01", z, new Vector3(-11.75f, 0.0f, -3.3f), 90f, 0.55f, false);
            Pieza("Papelera", z, new Vector3(-5.6f, 0, 6.9f), 0, 1.2f);
            Pieza("Caja_Archivo", z, new Vector3(-11.4f, 0, 6.9f), 15f, 1.2f);

            // Puesto de Hugo
            var hugoMesa = new Vector3(-4.3f, 0, 5.2f);
            Pieza("Escritorio", z, hugoMesa, 180f, 1.25f);
            Pieza("Silla", z, hugoMesa + new Vector3(0, 0, 0.75f), 180f, 1f);
            Monitor("Monitor_Hugo", z, hugoMesa + new Vector3(0.25f, 0.76f, 0.15f), 180f, "J_Pantalla_Azul", "Bandeja de mensajes\nSin novedades", Color.white, out _, out _).transform.localScale = Vector3.one * 0.75f;
            Letrero("Placa_Hugo", z, hugoMesa + new Vector3(0, 0.95f, -0.45f), 0f, new Vector2(0.6f, 0.1f), "Hugo Benavides · Operaciones", Color.white, new Color(0.05f, 0.2f, 0.24f, 0.95f), 40);
            var form = Pieza("Documento_Solicitud", z, hugoMesa + new Vector3(-0.35f, 0.77f, -0.1f), 10f, 1.8f, false, "Formulario_Reporte");
            Interactivo(form, "formulario", "Formulario de reporte de incidentes", TipoInteraccion.Decision, 1, 5, null, "decidir_viernes", "", null, 0, "inspeccionar_impresora", "revisar_registro");

            var hugo = Personaje("Quaternius_BusinessMan", Guion.Hugo, new Vector3(-3.3f, 0, 3.7f), new Vector3(-5f, 0, 1f));
            Interactivo(hugo, "npc_hugo", "Hugo Benavides", TipoInteraccion.Dialogo, 1, 5, null, "hablar_hugo", "", "hugo_viernes");
            // Personal trabajando (ambiente, sin interacción)
            Personaje("Quaternius_AnimatedWoman", "Empleada de operaciones", new Vector3(-8.6f, 0, -1.2f), new Vector3(-7f, 0, -2.3f));

            // Impresora sobre su mueble, contra la pared oeste
            var mueble = Pieza("Archivador_Bajo", z, new Vector3(-11.45f, 0, 5.4f), -90f, 1.6f);
            var mb = mueble.GetComponent<Collider>().bounds;
            var imp = Pieza("Impresora", z, new Vector3(-11.45f, mb.max.y, 5.4f), -90f, 1.5f, false);
            var led = Caja("Impresora_LED", imp.transform, Vector3.zero, Vector3.one, "J_LED_Apagado", 0, false, false);
            var ib = imp.GetComponentInChildren<Renderer>().bounds;
            led.transform.position = new Vector3(ib.max.x + 0.005f, ib.min.y + ib.size.y * 0.32f, ib.center.z + ib.extents.z * 0.55f);
            led.transform.rotation = Quaternion.identity;
            SetEscalaMundo(led.transform, new Vector3(0.01f, 0.03f, 0.03f));
            var papel = Caja("Impresora_Papel", z, new Vector3(ib.max.x + 0.1f, mb.max.y + 0.012f, ib.center.z), new Vector3(0.21f, 0.02f, 0.29f), "J_Papel", 0, false);
            Interactivo(imp, "impresora", "Impresora", TipoInteraccion.Inspeccionar, 1, 5, "ev_impresora", "inspeccionar_impresora",
                "Indicador sin luz y sin hojas en la salida. Parece una avería común... pero aquí deberían imprimirse las confirmaciones de los mensajes.", null, -1, "hablar_hugo");
            var estadoImp = Letrero("Estado_Impresora", z, new Vector3(-11.0f, 2.0f, 5.4f), -90f, new Vector2(1.6f, 0.22f), "", UIKit.Ambar, new Color(0.08f, 0.08f, 0.08f, 0.85f), 50);

            var bandeja = Caja("Bandeja_Confirmaciones", z, new Vector3(-11.45f, mb.max.y + 0.03f, 4.55f), new Vector3(0.32f, 0.06f, 0.4f), "J_Metal", 0, true);
            Interactivo(bandeja, "bandeja", "Bandeja de confirmaciones", TipoInteraccion.Inspeccionar, 1, 5, "ev_bandeja", "revisar_bandeja",
                "Simulación: la bandeja de confirmaciones está vacía. Nadie comprobó en el sistema si los mensajes del día habían salido.");

            // Monitor con el registro de eventos (ficticio)
            var mesaReg = new Vector3(-8.6f, 0, 6.85f);
            Pieza("Escritorio", z, mesaReg, 180f, 1.25f);
            var mon = Monitor("Monitor_Registro", z, mesaReg + new Vector3(0, 0.76f, 0.05f), 0f, "J_Pantalla_Azul",
                "REGISTRO DE EVENTOS · SIMULADO\nImpresora: sin conexión\nConfirmaciones: pendientes\nRevisión manual: no realizada", Color.white, out _, out _);
            Interactivo(mon, "registro", "Registro de eventos (ficticio)", TipoInteraccion.Inspeccionar, 1, 5, "ev_registro", "revisar_registro",
                "Pantalla simulada para el juego. Muestra que hay confirmaciones sin imprimir: la impresora apagada no es solo un problema de hardware.", null, -1, "inspeccionar_impresora");

            // Consecuencias visibles del viernes (DayTarget reutilizado)
            var dt = z.gameObject.AddComponent<DayTarget>();
            dt.indiceDia = 0; dt.nombreTarjeta = "Tarjeta_Viernes";
            dt.objetos.Add(new ObjetoEstado { objeto = papel, mostrarCuando = CondicionEstado.Resuelto });
            dt.materiales.Add(new MaterialEstado { renderer = led.GetComponent<Renderer>(), sinResolver = M["J_LED_Apagado"], resuelto = M["J_LED_Verde"] });
            dt.textos.Add(new TextoEstado { texto = estadoImp, sinResolver = "IMPRESORA APAGADA · ¿avería común?", resuelto = "MENSAJES CONCILIADOS · INCIDENTE ESCALADO", colorSinResolver = UIKit.Ambar, colorResuelto = UIKit.Verde });
            var sello = Letrero("Sello_Fondos", z, hugoMesa + new Vector3(0.3f, 0.78f, 0.1f), 0f, new Vector2(0.4f, 0.12f), "FONDOS RETENIDOS", UIKit.Verde, new Color(0.9f, 1f, 0.92f, 0.95f), 50);
            var selloGo = sello.canvas.gameObject;
            selloGo.transform.rotation = Quaternion.Euler(90, 0, 0);
            dt.objetos.Add(new ObjetoEstado { objeto = selloGo, mostrarCuando = CondicionEstado.FondosRetenidos });
        }

        static void SetEscalaMundo(Transform t, Vector3 mundo)
        {
            var p = t.parent != null ? t.parent.lossyScale : Vector3.one;
            t.localScale = new Vector3(mundo.x / p.x, mundo.y / p.y, mundo.z / p.z);
        }

        static void Monitoreo()
        {
            var z = new GameObject("Zona_Monitoreo").transform; z.SetParent(_mundo, false);
            // Muro de video (pared este)
            for (int i = 0; i < 3; i++)
                for (int j = 0; j < 2; j++)
                {
                    string[] textos = { "TRÁFICO DE RED\nnormal", "ACCESOS\nsin novedad", "ESTACIONES\n12 en línea", "RESPALDOS\ncompletos", "CORREO\nfiltrado", "INCIDENTES\nabiertos: —" };
                    Pantalla("Muro_Video_" + i + j, z, new Vector3(11.85f, 1.35f + j * 0.75f, -1.6f + i * 1.15f), 90f, new Vector2(1.05f, 0.66f), "J_Pantalla_Azul", textos[i * 2 + j], Color.white, out _);
                }
            Letrero("Titulo_Mon", z, new Vector3(11.84f, 2.75f, -0.45f), 90f, new Vector2(3.2f, 0.28f), "CENTRO DE MONITOREO DE SEGURIDAD", UIKit.Cian);

            // Estación SWIFT (mesa contra la pared este)
            var mesa = new Vector3(11.1f, 0, 5.0f);
            Pieza("Escritorio", z, mesa, -90f, 1.4f);
            Pieza("Silla", z, mesa + new Vector3(-0.8f, 0, 0), 90f, 1f);
            var term = Monitor("Terminal_SWIFT", z, mesa + new Vector3(0.1f, 0.76f, 0f), 90f, "J_Pantalla_Azul", "", Color.white, out var pantSwift, out var txtSwift);
            var parpadeo = pantSwift.gameObject.AddComponent<ParpadeoEmisivo>();
            parpadeo.objetivo = pantSwift; parpadeo.color = new Color(1f, 0.62f, 0f); parpadeo.velocidad = 0.8f; parpadeo.minimo = 0.5f; parpadeo.maximo = 1.1f;
            Interactivo(term, "terminal_swift", "Terminal de la estación SWIFT", TipoInteraccion.Inspeccionar, 2, 5, "ev_alerta", "inspeccionar_alerta",
                "La estación muestra «A file is missing or changed». No es un aviso cosmético: indica que algo en el sistema fue alterado.");
            var carpeta = Pieza("Carpetas", z, mesa + new Vector3(0.1f, 0.77f, -0.85f), 0f, 1.3f, false, "Carpeta_Evidencias");
            Interactivo(carpeta, "carpeta", "Carpeta de evidencias", TipoInteraccion.Inspeccionar, 2, 5, "ev_bitacora", "revisar_bitacora",
                "Simulación: la plantilla de registro de incidentes del fin de semana está vacía. No hay responsable de turno ni hora de escalamiento.", null, -1, "inspeccionar_alerta");
            var consola = Pieza("Consola_SWIFT", z, mesa + new Vector3(-0.05f, 0.77f, 0.75f), 90f, 1.4f, false, "Consola_Incidentes");
            Interactivo(consola, "consola_incidentes", "Consola de incidentes", TipoInteraccion.Decision, 2, 3, null, "decidir_sabado", "", null, 1, "inspeccionar_alerta", "ordenar_respuesta");

            var raul = Personaje("Quaternius_ManInSuit", Guion.Operador, new Vector3(9.9f, 0, 2.6f), new Vector3(8.6f, 0, 3.6f));
            Interactivo(raul, "npc_raul", "Raúl · Operador de turno", TipoInteraccion.Dialogo, 2, 2, null, "hablar_operador", "", "operador_sabado");
            // Raúl solo aparece el sábado: lo controla un objeto hermano (no puede desactivarse a sí mismo).
            var ctrlRaul = new GameObject("Estado_Raul").AddComponent<EstadoCapitulo>();
            ctrlRaul.transform.SetParent(z, false);
            ctrlRaul.desde = 2; ctrlRaul.hasta = 2; ctrlRaul.objetos.Add(raul);

            // Panel de responsables (minijuego del sábado) en la pared norte
            var panel = new GameObject("Panel_Responsables");
            panel.transform.SetParent(z, false);
            panel.transform.localPosition = new Vector3(4.6f, 1.55f, 7.36f);
            Caja("Tablero", panel.transform, Vector3.zero, new Vector3(2.2f, 1.2f, 0.05f), "J_Corcho", Capas.Interactivo, true);
            string[] cartas = { "DETECTAR", "REGISTRAR", "ESCALAR", "COORDINAR" };
            for (int i = 0; i < 4; i++)
            {
                Caja("Tarjeta_" + i, panel.transform, new Vector3(-0.78f + i * 0.52f, -0.08f, -0.03f), new Vector3(0.44f, 0.6f, 0.01f), "J_Papel", Capas.Interactivo, false, false);
                var t = UIKit.Etiqueta3D("Texto_" + i, panel.transform, new Vector3(-0.78f + i * 0.52f, -0.08f, -0.04f), new Vector2(0.42f, 0.2f), cartas[(i * 3) % 4], new Color32(31, 78, 140, 255), null, 50);
            }
            var tp = UIKit.Etiqueta3D("Titulo", panel.transform, new Vector3(0, 0.45f, -0.04f), new Vector2(2f, 0.18f), "PROTOCOLO DE RESPUESTA · sin ordenar", UIKit.TextoOscuro, null, 50);
            Interactivo(panel, "panel_responsables", "Panel de responsables", TipoInteraccion.Minijuego, 2, 5, null, "ordenar_respuesta", "", "orden_respuesta", 1, "inspeccionar_alerta");

            // Puesto de seguimiento (martes): reloj, orden y monitor de recepción
            var mesa2 = new Vector3(11.1f, 0, 1.9f);
            Pieza("Escritorio", z, mesa2, -90f, 1.4f);
            var monRec = Monitor("Monitor_Recepcion_Ordenes", z, mesa2 + new Vector3(0.1f, 0.76f, 0.2f), 90f, "J_Pantalla_Azul", "", Color.white, out var pantRec, out var txtRec);
            Interactivo(monRec, "monitor_recepcion", "Monitor de recepción de órdenes", TipoInteraccion.Decision, 4, 5, null, "decidir_martes", "", null, 3, "revisar_reloj", "revisar_orden");
            var orden = Pieza("Orden_Congelamiento", z, mesa2 + new Vector3(-0.15f, 0.77f, -0.55f), 70f, 1.6f, false, "Orden_Congelamiento");
            Interactivo(orden, "orden", "Orden de congelamiento", TipoInteraccion.Inspeccionar, 4, 5, "ev_orden", "revisar_orden",
                "La orden existe, pero nadie tenía asignado confirmar su recepción ni un plazo para hacerlo.");
            var reloj = Pantalla("Reloj_Recepcion", z, new Vector3(11.86f, 2.25f, 1.9f), 90f, new Vector2(0.7f, 0.3f), "J_Pantalla_Apagada", "", UIKit.Ambar, out _);
            Interactivo(reloj.canvas.transform.parent.gameObject, "reloj", "Reloj de recepción de órdenes", TipoInteraccion.Inspeccionar, 4, 5, "ev_reloj", "revisar_reloj",
                "Hora del caso: la orden se lee el martes 9 a las 9:11 a. m. Para entonces, el margen para retener los fondos se había perdido.");

            // Muro de cronología (pared sur): plan final, Cronometro_3D y Panel_Plan
            var muro = new GameObject("Muro_Cronologia");
            muro.transform.SetParent(z, false);
            muro.transform.localPosition = new Vector3(6.6f, 1.45f, -3.86f);
            muro.transform.localRotation = Quaternion.Euler(0, 180f, 0);
            Caja("Tablero", muro.transform, Vector3.zero, new Vector3(4.6f, 1.6f, 0.05f), "J_Pizarra", Capas.Interactivo, true);
            var mc = muro.AddComponent<MuroCronologia>();
            for (int i = 0; i < 4; i++)
            {
                var f = UIKit.Panel("Dia_" + i, CanvasLocal(muro.transform, "Lienzo_Dias_" + i, new Vector3(-1.65f + i * 1.1f, 0.05f, -0.03f), new Vector2(1.0f, 0.9f)), Color.gray);
                UIKit.Anclar(f.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                mc.fondos[i] = f;
                var t = UIKit.Label("Texto", f.transform, "", 60, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
                UIKit.Anclar(t.rectTransform, Vector2.zero, Vector2.one, new Vector2(12, 8), new Vector2(-12, -8));
                t.resizeTextForBestFit = true; t.resizeTextMinSize = 10; t.resizeTextMaxSize = 60;
                mc.dias[i] = t;
            }
            var tt = UIKit.Etiqueta3D("Titulo", muro.transform, new Vector3(0, 0.66f, -0.03f), new Vector2(4.2f, 0.2f), "CRONOLOGÍA DEL INCIDENTE · 5 AL 9 DE FEBRERO DE 2016", new Color32(31, 78, 140, 255), null, 60);
            mc.resultado = UIKit.Etiqueta3D("Resultado", muro.transform, new Vector3(0, -0.62f, -0.03f), new Vector2(4.2f, 0.22f), "", UIKit.Ambar, new Color(0.06f, 0.08f, 0.1f, 0.92f), 60);
            Interactivo(muro, "muro_cronologia", "Muro de cronología · plan final", TipoInteraccion.Plan, 4, 5, null, "construir_plan", "", null, -1, "decidir_martes");

            var crono = new GameObject("Cronometro_3D");
            crono.transform.SetParent(z, false);
            crono.transform.localPosition = new Vector3(2.8f, 2.62f, -3.85f);
            crono.transform.localRotation = Quaternion.Euler(0, 180f, 0);
            Caja("Base", crono.transform, new Vector3(0, 0, 0.02f), new Vector3(1.7f, 0.5f, 0.04f), "J_Metal_Oscuro", 0, false, false);
            var cd = crono.AddComponent<CronometroDisplay>();
            cd.titulo = UIKit.Etiqueta3D("Titulo", crono.transform, new Vector3(0, 0.16f, -0.01f), new Vector2(1.8f, 0.1f), "TIEMPO PERDIDO", UIKit.GrisClaro, null, 50);
            cd.valor = UIKit.Etiqueta3D("Valor", crono.transform, new Vector3(0, 0.0f, -0.01f), new Vector2(1.8f, 0.2f), "4 d 00 h 41 min", UIKit.Ambar, null, 70);
            cd.detalle = UIKit.Etiqueta3D("Detalle", crono.transform, new Vector3(0, -0.17f, -0.01f), new Vector2(1.8f, 0.1f), "", UIKit.Ambar, null, 50);
            foreach (var t in new[] { cd.titulo, cd.valor, cd.detalle }) t.canvas.transform.localRotation = Quaternion.identity;

            var panelPlan = new GameObject("Panel_Plan");
            panelPlan.transform.SetParent(z, false);
            panelPlan.transform.localPosition = new Vector3(2.8f, 1.6f, -3.86f);
            panelPlan.transform.localRotation = Quaternion.Euler(0, 180f, 0);
            Caja("Tablero", panelPlan.transform, new Vector3(0, 0, 0.02f), new Vector3(1.5f, 1.3f, 0.04f), "J_Pizarra", 0, false, false);
            var pp = panelPlan.AddComponent<PanelPlanDisplay>();
            pp.titulo = UIKit.Etiqueta3D("Titulo", panelPlan.transform, new Vector3(0, 0.52f, -0.01f), new Vector2(1.4f, 0.14f), "PLAN", new Color32(31, 78, 140, 255), null, 50);
            pp.cuerpo = UIKit.Etiqueta3D("Cuerpo", panelPlan.transform, new Vector3(0, -0.02f, -0.01f), new Vector2(1.4f, 0.85f), "", UIKit.TextoOscuro, null, 40);
            pp.cuerpo.alignment = TextAnchor.UpperLeft;
            pp.pie = UIKit.Etiqueta3D("Pie", panelPlan.transform, new Vector3(0, -0.55f, -0.01f), new Vector2(1.4f, 0.12f), "", UIKit.Verde, null, 50);

            // Consecuencias visibles del sábado (estación) y del martes (seguimiento)
            var dtS = new GameObject("Estado_Sabado").AddComponent<DayTarget>();
            dtS.transform.SetParent(z, false);
            dtS.indiceDia = 1; dtS.nombreTarjeta = "Tarjeta_Sabado";
            dtS.materiales.Add(new MaterialEstado { renderer = pantSwift, sinResolver = M["J_Pantalla_Alerta"], resuelto = M["J_Pantalla_OK"] });
            dtS.textos.Add(new TextoEstado { texto = txtSwift, sinResolver = "ALERTA\nA file is missing\nor changed", resuelto = "ESTACIÓN AISLADA\nCSIRT activo", colorSinResolver = UIKit.TextoOscuro, colorResuelto = Color.white });
            var estAlerta = new GameObject("Estado_Alerta_Capitulo").AddComponent<EstadoCapitulo>();
            estAlerta.transform.SetParent(z, false);
            estAlerta.desde = 2; estAlerta.hasta = 5; estAlerta.objetos.Add(parpadeo.gameObject);

            var dtM = new GameObject("Estado_Martes").AddComponent<DayTarget>();
            dtM.transform.SetParent(z, false);
            dtM.indiceDia = 3; dtM.nombreTarjeta = "Tarjeta_Martes";
            dtM.materiales.Add(new MaterialEstado { renderer = pantRec, sinResolver = M["J_Pantalla_Alerta"], resuelto = M["J_Pantalla_OK"] });
            dtM.textos.Add(new TextoEstado { texto = txtRec, sinResolver = "ORDEN DE CONGELAMIENTO\nLeída: martes 9:11 a. m.\nSin acuse previo", resuelto = "ORDEN CONFIRMADA\nAcuse registrado\nResponsable: Legal + CSIRT", colorSinResolver = UIKit.TextoOscuro, colorResuelto = Color.white });
            dtM.textos.Add(new TextoEstado { texto = reloj, sinResolver = "09:11", resuelto = "CONFIRMADA", colorSinResolver = UIKit.Ambar, colorResuelto = UIKit.Verde });
        }

        static Transform CanvasLocal(Transform parent, string nombre, Vector3 pos, Vector2 tam)
        {
            const float ppu = 500f;
            var go = new GameObject(nombre, typeof(RectTransform));
            var rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.localPosition = pos;
            rt.localRotation = Quaternion.identity;
            rt.sizeDelta = tam * ppu;
            rt.localScale = Vector3.one / ppu;
            var c = go.AddComponent<Canvas>();
            c.renderMode = RenderMode.WorldSpace;
            go.AddComponent<CanvasScaler>().dynamicPixelsPerUnit = 1f;
            return go.transform;
        }

        static void Servidores()
        {
            var z = new GameObject("Zona_Servidores").transform; z.SetParent(_mundo, false);
            GameObject alerta = null;
            for (int fila = 0; fila < 2; fila++)
                for (int i = 0; i < 6; i++)
                {
                    float x = -3.2f - i * 1.3f;
                    float zz = fila == 0 ? 9.1f : 13.9f;
                    var rack = Caja($"Rack_{fila}_{i}", z, new Vector3(x, 1.0f, zz), new Vector3(0.62f, 2.0f, 1.0f), "J_Rack", Capas.Obstaculo);
                    rack.transform.rotation = Quaternion.Euler(0, fila == 0 ? 180f : 0f, 0);
                    if (fila == 1 && i == 3) alerta = rack;
                }
            var ledAlerta = Caja("LED_Integridad", alerta.transform, new Vector3(0, 0.25f, -0.51f), new Vector3(0.6f, 0.04f, 0.01f), "J_LED_Ambar", 0, false, false);
            var pe = ledAlerta.AddComponent<ParpadeoEmisivo>(); pe.objetivo = ledAlerta.GetComponent<Renderer>(); pe.velocidad = 0.7f;
            var etiqueta = Letrero("Etiqueta_Rack", z, alerta.transform.position + new Vector3(0, 1.25f, -0.52f), 0f, new Vector2(0.9f, 0.16f), "ESTACIÓN SWIFT · INTEGRIDAD", UIKit.Ambar, new Color(0, 0, 0, 0.7f), 40);
            Interactivo(alerta, "rack_swift", "Rack de la estación", TipoInteraccion.Inspeccionar, 2, 5, "ev_servidor", "inspeccionar_servidor",
                "Simulación: el indicador de integridad está en ámbar. Aislar el equipo, sin apagarlo ni reinstalar, preserva la evidencia para la investigación.");
            Caja("Climatizador", z, new Vector3(-11.6f, 1.1f, 11.5f), new Vector3(0.6f, 2.2f, 1.6f), "J_Pared_Gris", Capas.Obstaculo);
        }

        static void Crisis()
        {
            var z = new GameObject("Zona_Crisis").transform; z.SetParent(_mundo, false);
            var mesa = new Vector3(8.5f, 0, 14.0f);
            var m = Pieza("Mesa_Coordinacion", z, mesa, 0, 1.6f);
            float alto = m.GetComponent<Collider>().bounds.max.y;
            for (int i = 0; i < 3; i++)
            {
                Pieza("Silla", z, mesa + new Vector3(-1.0f + i * 1.0f, 0, 0.95f), 180f, 1f);
            }
            Pieza("Planta", z, new Vector3(11.4f, 0, 15.4f), 0, 1.3f);
            Decor("hanging_picture_frame_02", z, new Vector3(8.0f, 1.45f, 7.62f), 0f, 0.75f, false);
            Pieza("Archivador_Alto", z, new Vector3(2.0f, 0, 15.5f), 180f, 1.1f);

            var tel = Pieza("Telefono", z, mesa + new Vector3(-1.15f, 0, -0.25f), 160f, 2.2f, false, "Telefono");
            tel.transform.position = new Vector3(tel.transform.position.x, alto, tel.transform.position.z);
            var luzTel = Caja("Telefono_LED", tel.transform, Vector3.zero, Vector3.one, "J_LED_Ambar", 0, false, false);
            var tb = tel.GetComponentInChildren<Renderer>().bounds;
            luzTel.transform.position = new Vector3(tb.center.x, tb.max.y + 0.005f, tb.center.z);
            SetEscalaMundo(luzTel.transform, new Vector3(0.03f, 0.01f, 0.03f));
            Interactivo(tel, "telefono", "Teléfono", TipoInteraccion.Inspeccionar, 3, 5, "ev_telefono", "atender_telefono",
                "Simulación: llamas al contacto habitual del banco receptor y nadie responde. Sin un canal alterno acordado, la solicitud espera.", null, -1, "hablar_gerente");
            var sonido = tel.AddComponent<SonidoPendiente>();
            sonido.sonido = SonidoId.Telefono; sonido.capitulo = 3; sonido.objetivoQueLoDetiene = "atender_telefono"; sonido.vibrar = tel.transform.GetChild(0);

            var sol = Pieza("Documento_Solicitud", z, new Vector3(mesa.x + 0.2f, alto + 0.01f, mesa.z - 0.25f), -8f, 2.0f, false, "Solicitud");
            Interactivo(sol, "solicitud", "Solicitud de congelamiento", TipoInteraccion.Inspeccionar, 3, 5, "ev_solicitud", "revisar_solicitud",
                "El banco solicita congelar los fondos. La solicitud está lista, pero ¿por qué canal y quién confirma que llegó?", null, -1, "hablar_gerente");

            var cal = new GameObject("Calendario");
            cal.transform.SetParent(z, false);
            cal.transform.localPosition = new Vector3(10.6f, 1.75f, 15.86f);
            Caja("Hoja", cal.transform, Vector3.zero, new Vector3(0.8f, 0.9f, 0.03f), "J_Papel", Capas.Interactivo, true);
            var ct = UIKit.Etiqueta3D("Texto", cal.transform, new Vector3(0, 0, -0.02f), new Vector2(0.74f, 0.84f), "FEBRERO 2016\n\n<size=80><b>LUNES 8</b></size>\n\n<color=#C0392B>FERIADO EN\nFILIPINAS</color>", new Color32(31, 50, 70, 255), null, 60);
            ct.supportRichText = true;
            Interactivo(cal, "calendario", "Calendario", TipoInteraccion.Inspeccionar, 3, 5, "ev_feriado", "revisar_calendario",
                "Hecho del caso: el lunes 8 es feriado en Filipinas. Un plan de respuesta debía prever los feriados del país receptor.", null, -1, "hablar_gerente");

            var lap = Monitor("Laptop_Escalamiento", z, new Vector3(mesa.x + 1.1f, alto, mesa.z - 0.15f), 0f, "J_Pantalla_Azul", "", Color.white, out var pantLap, out var txtLap);
            lap.transform.localScale = Vector3.one * 0.6f;
            Interactivo(lap, "laptop_escalamiento", "Canal de escalamiento", TipoInteraccion.Decision, 3, 5, null, "decidir_lunes", "", null, 2, "asignar_responsables");

            var piz = new GameObject("Pizarra_Coordinacion");
            piz.transform.SetParent(z, false);
            piz.transform.localPosition = new Vector3(11.86f, 1.55f, 10.6f);
            piz.transform.localRotation = Quaternion.Euler(0, 90f, 0);
            Caja("Pizarra", piz.transform, Vector3.zero, new Vector3(2.4f, 1.25f, 0.04f), "J_Pizarra", Capas.Interactivo, true);
            var pt = UIKit.Etiqueta3D("Texto", piz.transform, new Vector3(0, 0, -0.03f), new Vector2(2.2f, 1.1f),
                "PANEL DE COORDINACIÓN\n\nTarea → Responsable → Orden\n• Aislar y preservar\n• Comité de crisis\n• Solicitud SWIFT + llamada\n• Feriado y acuse", new Color32(31, 78, 140, 255), null, 50);
            pt.alignment = TextAnchor.UpperLeft;
            Interactivo(piz, "pizarra", "Panel de coordinación", TipoInteraccion.Minijuego, 3, 5, null, "asignar_responsables", "", "asignacion", 2, "revisar_solicitud", "revisar_calendario", "atender_telefono");

            var andres = Personaje("Quaternius_ManInSuit", Guion.Gerente, new Vector3(6.3f, 0, 13.1f), new Vector3(5f, 0, 11.5f));
            Interactivo(andres, "npc_andres", "Andrés · Jefatura de Operaciones", TipoInteraccion.Dialogo, 3, 3, null, "hablar_gerente", "", "gerente_lunes");
            var lucia = Personaje("Quaternius_AnimatedWoman", Guion.Legal, new Vector3(10.9f, 0, 12.4f), new Vector3(8.4f, 0, 11.4f));
            Interactivo(lucia, "npc_lucia", "Lucía · Legal y Cumplimiento", TipoInteraccion.Dialogo, 3, 3, null, "hablar_legal", "", "legal_lunes");
            var est = new GameObject("Estado_Lunes_Personajes").AddComponent<EstadoCapitulo>();
            est.transform.SetParent(z, false);
            est.desde = 3; est.hasta = 3; est.objetos.Add(andres); est.objetos.Add(lucia);

            var dt = new GameObject("Estado_Lunes").AddComponent<DayTarget>();
            dt.transform.SetParent(z, false);
            dt.indiceDia = 2; dt.nombreTarjeta = "Tarjeta_Lunes";
            dt.materiales.Add(new MaterialEstado { renderer = luzTel.GetComponent<Renderer>(), sinResolver = M["J_LED_Ambar"], resuelto = M["J_LED_Verde"] });
            dt.materiales.Add(new MaterialEstado { renderer = pantLap, sinResolver = M["J_Pantalla_Alerta"], resuelto = M["J_Pantalla_OK"] });
            dt.textos.Add(new TextoEstado { texto = txtLap, sinResolver = "Canal habitual\nSin respuesta (feriado)", resuelto = "SWIFT + llamada\nAcuse recibido", colorSinResolver = UIKit.TextoOscuro, colorResuelto = Color.white });
        }

        static void Pasillo()
        {
            var z = new GameObject("Zona_Pasillo").transform; z.SetParent(_mundo, false);
            Letrero("Directorio", z, new Vector3(0, 1.9f, 15.86f), 0f, new Vector2(2.6f, 0.9f),
                "DIRECTORIO\n◄ Operaciones · Servidores\nMonitoreo · Sala de crisis ►", Color.white, new Color(0.05f, 0.2f, 0.24f, 0.95f), 60);
            Pieza("Planta", z, new Vector3(-1.1f, 0, 15.4f), 0, 1.2f);
            Pieza("Planta", z, new Vector3(1.1f, 0, 15.4f), 0, 1.2f);
            Decor("korean_fire_extinguisher_01", z, new Vector3(-1.32f, 0.0f, -2.6f), 90f, 0.55f, false);
            Pieza("Papelera", z, new Vector3(1.15f, 0, -3.5f), 0, 1.1f);
        }

        // ------------------------------------------------------------------
        static void ValidarRutas()
        {
            Physics.SyncTransforms();
            int malas = 0;
            foreach (var n in Nodos.Values)
                foreach (var v in n.vecinos)
                {
                    if (string.CompareOrdinal(n.id, v.id) > 0) continue;
                    // Las puertas cerradas bloquean a propósito: se validan abiertas.
                    var puertas = UnityEngine.Object.FindObjectsByType<PuertaZona>(FindObjectsSortMode.None);
                    foreach (var p in puertas) if (p.bloqueo != null) p.bloqueo.enabled = false;
                    bool libre = HotspotNavigation.RutaLibre(n.transform.position, v.transform.position, out var obs);
                    foreach (var p in puertas) if (p.bloqueo != null) p.bloqueo.enabled = true;
                    if (!libre) { malas++; Debug.LogWarning($"[BancoAndino] Ruta {n.id} → {v.id} cruza «{obs}»"); }
                }
            Debug.Log($"[BancoAndino] Validación de rutas: {malas} con obstáculos");
        }

        // ------------------------------------------------------------------
        static void ConstruirMenu(EscenarioData esc)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color32(12, 32, 40, 255);
            cam.fieldOfView = 38f;
            camGo.AddComponent<AudioListener>();
            camGo.transform.position = new Vector3(-1.6f, 2.5f, -4.6f);
            camGo.transform.LookAt(new Vector3(-0.9f, 0.25f, 0));

            var luz = new GameObject("Luz").AddComponent<Light>();
            luz.type = LightType.Directional;
            luz.intensity = 1.1f;
            luz.shadows = LightShadows.Soft;
            luz.transform.rotation = Quaternion.Euler(50, -30, 0);
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.55f, 0.62f, 0.7f);
            RenderSettings.ambientEquatorColor = new Color(0.35f, 0.4f, 0.45f);
            RenderSettings.ambientGroundColor = new Color(0.15f, 0.17f, 0.2f);

            var pivote = new GameObject("Maqueta_Pivote").transform;
            pivote.position = Vector3.zero;
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Raiz + "/Prefabs/Modulo_Viernes.prefab");
            if (prefab != null)
            {
                var m = (GameObject)PrefabUtility.InstantiatePrefab(prefab, pivote);
                m.transform.localPosition = Vector3.zero;
                foreach (var c in m.GetComponentsInChildren<Collider>()) c.enabled = false;
            }
            var base_ = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            base_.name = "Base";
            UnityEngine.Object.DestroyImmediate(base_.GetComponent<Collider>());
            base_.transform.SetParent(pivote, false);
            base_.transform.localPosition = new Vector3(0, -0.06f, 0);
            base_.transform.localScale = new Vector3(4.4f, 0.05f, 4.4f);
            base_.GetComponent<Renderer>().sharedMaterial = M["J_Pared_Petroleo"];

            var mm = new GameObject("Menu").AddComponent<MainMenuController>();
            mm.escenario = esc;
            mm.pivoteFondo = pivote;
            var es = new GameObject("EventSystem", typeof(EventSystem));
            es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
            EditorSceneManager.SaveScene(scene, EscenaMenu);
        }
    }
}
