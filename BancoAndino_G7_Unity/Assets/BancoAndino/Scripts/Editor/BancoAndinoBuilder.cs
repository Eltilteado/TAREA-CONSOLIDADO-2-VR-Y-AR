using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace BancoAndino.EditorTools
{
    /// <summary>
    /// Construye los materiales compartidos, los cuatro prefabs de módulo,
    /// las escenas Mapa_BancoAndino_Preview y Respuesta_AR, y ajusta los
    /// importadores y la configuración del reproductor.
    /// Menú: Banco Andino > 1. Construir todo.
    /// Modo batch: -executeMethod BancoAndino.EditorTools.BancoAndinoBuilder.BuildAllBatch
    /// </summary>
    public static class BancoAndinoBuilder
    {
        public const string Raiz = "Assets/BancoAndino";
        const string DirFBX = Raiz + "/Modelos/FBX";
        const string DirMat = Raiz + "/Materiales";
        const string DirPrefabs = Raiz + "/Prefabs";
        const string DirEscenas = Raiz + "/Escenas";
        const string DirMarcadores = Raiz + "/Marcadores";
        const string RutaPaleta = Raiz + "/Modelos/Texturas/Paleta_BancoAndino.png";
        const string RutaLayout = Raiz + "/Layout/layout_maqueta.json";
        public const string RutaEscenario = Raiz + "/Datos/Escenario6_RespuestaIncidentes.asset";
        public const string EscenaPreview = DirEscenas + "/Mapa_BancoAndino_Preview.unity";
        public const string EscenaAR = DirEscenas + "/Respuesta_AR.unity";

        public static readonly string[] Dias = { "Viernes", "Sabado", "Lunes", "Martes" };
        public const float AnchoTarjeta = 0.15f;   // metros
        public const float AltoTarjeta = 0.10f;    // metros (proporción 3:2)
        public const float AnchoMaqueta = 3.4f;    // base 3,2 + margen
        public static float EscalaAR => AnchoTarjeta / AnchoMaqueta;

        // ------------------------------------------------------------------
        [Serializable] class Elem { public string nombre; public string pieza; public float[] pos; public float rotY; public float escala = 1f; public string grupo; public string dia; public string texto; }
        [Serializable] class Modulo { public string nombre; public string fecha; public string foco; public float[] anillo; public float anillo_escala = 1f; }
        [Serializable] class Anclajes { public float[] Cronometro_3D; public float[] Panel_Plan; }
        [Serializable] class Layout { public Anclajes anclajes; public Modulo[] modulos; public Elem[] elementos; }

        static Vector3 V(float[] a) => new Vector3(a[0], a[1], a[2]);

        static readonly Dictionary<string, Material> Mats = new Dictionary<string, Material>();

        [MenuItem("Banco Andino/1. Construir todo (materiales, prefabs y escenas)", priority = 1)]
        public static void ConstruirTodo()
        {
            AsegurarCarpetas();
            ConfigurarProyecto();
            ConfigurarTexturas();
            CrearMateriales();
            ConfigurarModelos();
            var esc = AsegurarEscenario();
            var layout = JsonUtility.FromJson<Layout>(File.ReadAllText(RutaLayout));
            var prefabs = new List<GameObject>();
            for (int i = 0; i < layout.modulos.Length; i++) prefabs.Add(ConstruirModulo(layout, i));
            ConstruirEscenaPreview(prefabs, esc);
            ConstruirEscenaAR(prefabs, esc);
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(EscenaPreview, true),
                new EditorBuildSettingsScene(EscenaAR, true),
            };
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Informe(prefabs);
            EditorSceneManager.OpenScene(EscenaPreview);
            Debug.Log("[BancoAndino] CONSTRUCCION_OK");
        }

        public static void BuildAllBatch()
        {
            try
            {
                ConstruirTodo();
                EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                EditorApplication.Exit(1);
            }
        }

        static void AsegurarCarpetas()
        {
            foreach (var d in new[] { DirMat, DirPrefabs, DirEscenas, Raiz + "/Datos" })
            {
                if (AssetDatabase.IsValidFolder(d)) continue;
                var parent = Path.GetDirectoryName(d).Replace('\\', '/');
                AssetDatabase.CreateFolder(parent, Path.GetFileName(d));
            }
        }

        // ------------------------------------------------------------------
        static void ConfigurarProyecto()
        {
            PlayerSettings.companyName = "Grupo 7 NRC 30188";
            PlayerSettings.productName = "Banco Andino AR";
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.grupo7.bancoandino");
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = (AndroidSdkVersions)29;   // Vuforia 11.4: Android 10+
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Standalone, "com.grupo7.bancoandino");
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth = 1600;
            PlayerSettings.defaultScreenHeight = 900;
            QualitySettings.shadowDistance = 20f;
        }

        static void ConfigurarTexturas()
        {
            if (AssetImporter.GetAtPath(RutaPaleta) is TextureImporter tp)
            {
                tp.textureType = TextureImporterType.Default;
                tp.filterMode = FilterMode.Point;
                tp.mipmapEnabled = false;
                tp.wrapMode = TextureWrapMode.Clamp;
                tp.textureCompression = TextureImporterCompression.Uncompressed;
                tp.maxTextureSize = 64;
                tp.SaveAndReimport();
            }
            foreach (var dia in Dias)
            {
                var ruta = $"{DirMarcadores}/Marcador_{dia}.png";
                if (!(AssetImporter.GetAtPath(ruta) is TextureImporter ti)) { Debug.LogWarning("Falta el marcador " + ruta); continue; }
                ti.textureType = TextureImporterType.Default;
                ti.isReadable = true;                 // Vuforia necesita leer los píxeles
                ti.mipmapEnabled = false;
                ti.npotScale = TextureImporterNPOTScale.None;
                ti.alphaSource = TextureImporterAlphaSource.None;
                ti.textureCompression = TextureImporterCompression.Uncompressed;
                ti.maxTextureSize = 2048;
                foreach (var plat in new[] { "Standalone", "Android" })
                {
                    var ps = ti.GetPlatformTextureSettings(plat);
                    ps.overridden = true;
                    ps.format = TextureImporterFormat.RGB24;
                    ps.maxTextureSize = 2048;
                    ti.SetPlatformTextureSettings(ps);
                }
                ti.SaveAndReimport();
            }
        }

        // ------------------------------------------------------------------
        static Material Mat(string nombre, Color color, Color? emision = null, Texture tex = null, string shader = "Standard", float brillo = 0.15f)
        {
            var ruta = $"{DirMat}/{nombre}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
            bool nuevo = m == null;
            var sh = Shader.Find(shader);
            if (nuevo) m = new Material(sh);
            else m.shader = sh;
            m.name = nombre;
            if (m.HasProperty("_Color")) m.color = color;
            if (tex != null) m.mainTexture = tex;
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", brillo);
            if (emision.HasValue && m.HasProperty("_EmissionColor"))
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", emision.Value);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            }
            else if (m.HasProperty("_EmissionColor"))
            {
                m.DisableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", Color.black);
            }
            m.enableInstancing = true;
            if (nuevo) AssetDatabase.CreateAsset(m, ruta);
            else EditorUtility.SetDirty(m);
            Mats[nombre] = m;
            return m;
        }

        static void CrearMateriales()
        {
            var paleta = AssetDatabase.LoadAssetAtPath<Texture2D>(RutaPaleta);
            Color ambar = new Color32(242, 169, 0, 255), verde = new Color32(46, 158, 79, 255), azul = new Color32(44, 111, 183, 255);
            Mat("M_Paleta", Color.white, null, paleta, "Standard", 0.12f);
            Mat("M_Pantalla_Apagada", new Color32(13, 27, 42, 255), null, null, "Standard", 0.6f);
            Mat("M_Pantalla_Azul", azul, azul * 0.55f, null, "Standard", 0.6f);
            Mat("M_Pantalla_Alerta", ambar, ambar * 0.6f, null, "Standard", 0.6f);
            Mat("M_Pantalla_OK", verde, verde * 0.6f, null, "Standard", 0.6f);
            Mat("M_LED_Apagado", new Color32(59, 66, 75, 255));
            Mat("M_LED_Ambar", ambar, ambar * 1.4f);
            Mat("M_LED_Verde", verde, verde * 1.4f);
            Mat("M_Sello_Ambar", ambar, ambar * 0.25f);
            Mat("M_Sello_Verde", verde, verde * 0.25f);
            Mat("M_Foco", ambar, ambar * 1.2f);
            Mat("M_Mesa", new Color32(36, 42, 52, 255), null, null, "Standard", 0.2f);
            foreach (var dia in Dias)
            {
                var tex = AssetDatabase.LoadAssetAtPath<Texture2D>($"{DirMarcadores}/Marcador_{dia}.png");
                Mat("M_Tarjeta_" + dia, Color.white, null, tex, "Unlit/Texture");
            }
        }

        static void ConfigurarModelos()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { DirFBX }))
            {
                var ruta = AssetDatabase.GUIDToAssetPath(guid);
                if (!(AssetImporter.GetAtPath(ruta) is ModelImporter mi)) continue;
                mi.globalScale = 1f;
                mi.useFileScale = true;
                mi.importAnimation = false;
                mi.animationType = ModelImporterAnimationType.None;
                mi.importCameras = false;
                mi.importLights = false;
                mi.importBlendShapes = false;
                mi.isReadable = false;
                mi.meshCompression = ModelImporterMeshCompression.Off;
                mi.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
                mi.SearchAndRemapMaterials(ModelImporterMaterialName.BasedOnMaterialName, ModelImporterMaterialSearch.Everywhere);
                mi.SaveAndReimport();
            }
        }

        static EscenarioData AsegurarEscenario()
        {
            var esc = AssetDatabase.LoadAssetAtPath<EscenarioData>(RutaEscenario);
            if (esc != null) return esc;
            esc = EscenarioData.CrearPorDefecto();
            AssetDatabase.CreateAsset(esc, RutaEscenario);
            return esc;
        }

        // ------------------------------------------------------------------
        static GameObject Pieza(string pieza, string nombre, Transform parent, Vector3 pos, float rotY, float escala)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>($"{DirFBX}/{pieza}.fbx");
            if (model == null) throw new Exception("No se encontró el modelo " + pieza + ".fbx");
            var go = (GameObject)PrefabUtility.InstantiatePrefab(model);
            go.name = nombre;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(0, rotY, 0) * model.transform.localRotation;
            go.transform.localScale = model.transform.localScale * escala;
            foreach (var r in go.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (r.sharedMaterial == null || r.sharedMaterial.name != "M_Paleta") r.sharedMaterial = Mats["M_Paleta"];
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                r.receiveShadows = true;
            }
            return go;
        }

        static void SetMat(GameObject go, string mat)
        {
            foreach (var r in go.GetComponentsInChildren<MeshRenderer>(true)) r.sharedMaterial = Mats[mat];
        }

        static Renderer Rend(GameObject go) => go.GetComponentInChildren<MeshRenderer>(true);

        static void ColliderAjustado(GameObject go, float margen = 0.03f)
        {
            var rs = go.GetComponentsInChildren<Renderer>(true);
            if (rs.Length == 0) return;
            var t = go.transform;
            Vector3 min = Vector3.one * float.MaxValue, max = Vector3.one * float.MinValue;
            foreach (var r in rs)
            {
                var b = r.bounds;
                for (int i = 0; i < 8; i++)
                {
                    var p = new Vector3((i & 1) == 0 ? b.min.x : b.max.x, (i & 2) == 0 ? b.min.y : b.max.y, (i & 4) == 0 ? b.min.z : b.max.z);
                    var lp = t.InverseTransformPoint(p);
                    min = Vector3.Min(min, lp); max = Vector3.Max(max, lp);
                }
            }
            var bc = go.AddComponent<BoxCollider>();
            var lossy = t.lossyScale;
            var m = new Vector3(margen / Mathf.Max(1e-4f, Mathf.Abs(lossy.x)), margen / Mathf.Max(1e-4f, Mathf.Abs(lossy.y)), margen / Mathf.Max(1e-4f, Mathf.Abs(lossy.z)));
            bc.center = (min + max) / 2f;
            bc.size = (max - min) + m * 2f;
        }

        static Text Etiqueta(Transform parent, string nombre, Vector3 pos, Vector2 tam, string texto, Color fg, Color? bg = null, Vector3? rot = null, int maxFont = 60)
        {
            // pos: desplazamiento respecto a la posición del padre, en ejes del módulo
            // (la raíz del módulo está en el origen mientras se construye).
            var t = UIKit.Etiqueta3D(nombre, parent, Vector3.zero, tam, texto, fg, bg, maxFont);
            var ct = t.GetComponentInParent<Canvas>(true).transform;
            ct.position = parent.position + pos;
            ct.rotation = Quaternion.Euler(rot ?? Vector3.zero);
            return t;
        }

        static GameObject ConstruirModulo(Layout L, int indice)
        {
            var mod = L.modulos[indice];
            string dia = mod.nombre;
            var root = new GameObject("Modulo_" + dia);
            var dt = root.AddComponent<DayTarget>();
            dt.indiceDia = indice;
            dt.nombreTarjeta = "Tarjeta_" + dia;

            var gMob = new GameObject("Mobiliario").transform; gMob.SetParent(root.transform, false);
            var gInt = new GameObject("Interactivos").transform; gInt.SetParent(root.transform, false);
            var gEst = new GameObject("Estados").transform; gEst.SetParent(root.transform, false);
            var gAnc = new GameObject("Anclajes").transform; gAnc.SetParent(root.transform, false);
            var gTxt = new GameObject("Letreros").transform; gTxt.SetParent(root.transform, false);

            var objs = new Dictionary<string, GameObject>();
            foreach (var e in L.elementos)
            {
                Transform parent = e.grupo switch
                {
                    "Interactivos" => gInt,
                    "Estados" => gEst,
                    "Anclajes" => gAnc,
                    _ => gMob,
                };
                var go = Pieza(e.pieza, e.nombre, parent, V(e.pos), e.rotY, e.escala);
                objs[e.nombre] = go;

                if (!string.IsNullOrEmpty(e.texto))
                {
                    var giro = Quaternion.Euler(0, e.rotY, 0);
                    Etiqueta(gTxt, "Texto_" + e.nombre, V(e.pos) + giro * new Vector3(0, 0.07f * e.escala, -0.0115f), new Vector2(0.58f, 0.12f) * e.escala,
                        e.texto, Color.white, null, new Vector3(0, e.rotY, 0));
                }

                if (e.grupo == "Interactivos" && e.dia == dia)
                {
                    ColliderAjustado(go);
                    go.AddComponent<InteractableEvidence>().indiceDia = indice;
                }
            }

            // --- Estados neutros (objetos de otros días) ---------------------------
            void Neutro(string n, bool activo, string mat = null)
            {
                if (!objs.TryGetValue(n, out var go)) return;
                go.SetActive(activo);
                if (mat != null) SetMat(go, mat);
            }
            Neutro("Impresora_Papel", false);
            Neutro("Reportes_Impresos", false);
            Neutro("Impresora_Indicador", true, "M_LED_Apagado");
            Neutro("Sello_Marca", false);
            Neutro("Sello_Goma", false);
            Neutro("Icono_Alerta_SWIFT", false);
            Neutro("Icono_OK_SWIFT", false);
            Neutro("Monitor_SWIFT_Pantalla", true, "M_Pantalla_Azul");
            Neutro("Consola_LED", true, "M_Pantalla_Azul");
            Neutro("Telefono_Luz", true, "M_LED_Apagado");
            Neutro("Monitor_Recepcion_Pantalla", true, "M_Pantalla_Azul");
            Neutro("Reloj_Pantalla", true, "M_Pantalla_Apagada");
            Neutro("Orden_Sello", false);
            Neutro("Calendario_Hoja", true);

            Color ambar = UIKit.Ambar, verde = UIKit.Verde;
            void Obj(string n, CondicionEstado c) { if (objs.TryGetValue(n, out var go)) dt.objetos.Add(new ObjetoEstado { objeto = go, mostrarCuando = c }); }
            void MatE(string n, string a, string b)
            {
                if (!objs.TryGetValue(n, out var go)) return;
                SetMat(go, a);
                dt.materiales.Add(new MaterialEstado { renderer = Rend(go), sinResolver = Mats[a], resuelto = Mats[b] });
            }
            void Txt(Text t, string a, string b, Color? ca = null, Color? cb = null)
            {
                t.text = a;
                t.color = ca ?? ambar;
                dt.textos.Add(new TextoEstado { texto = t, sinResolver = a, resuelto = b, colorSinResolver = ca ?? ambar, colorResuelto = cb ?? verde });
            }
            Vector3 P(string n) => objs[n].transform.localPosition;

            // Etiqueta flotante sobre el objeto foco
            var foco = objs[mod.foco];
            var bFoco = new Bounds(foco.transform.position, Vector3.zero);
            foreach (var r in foco.GetComponentsInChildren<Renderer>()) bFoco.Encapsulate(r.bounds);
            var etiquetaFoco = Etiqueta(gTxt, "Etiqueta_Estado", new Vector3(bFoco.center.x, bFoco.max.y + (dia == "Sabado" ? 0.32f : 0.11f), bFoco.center.z), new Vector2(0.7f, 0.11f), "", ambar, new Color32(26, 28, 31, 220));

            switch (dia)
            {
                case "Viernes":
                    Obj("Impresora_Papel", CondicionEstado.Resuelto);
                    Obj("Reportes_Impresos", CondicionEstado.Resuelto);
                    Obj("Sello_Marca", CondicionEstado.FondosRetenidos);
                    Obj("Sello_Goma", CondicionEstado.FondosRetenidos);
                    MatE("Impresora_Indicador", "M_LED_Apagado", "M_LED_Verde");
                    Txt(etiquetaFoco, "IMPRESORA APAGADA · ¿avería común?", "MENSAJES SWIFT CONCILIADOS");
                    Etiqueta(objs["Sello_Marca"].transform, "Texto_Sello", new Vector3(0, 0.0045f, 0), new Vector2(0.30f, 0.085f), "FONDOS RETENIDOS", verde, null, new Vector3(90, 0, 0));
                    Etiqueta(objs["Sello_Marca"].transform, "Texto_Sello_Fecha", new Vector3(0, 0.0045f, -0.055f), new Vector2(0.30f, 0.025f), "Viernes 5 de febrero", verde, null, new Vector3(90, 0, 0));
                    break;
                case "Sabado":
                    Obj("Icono_Alerta_SWIFT", CondicionEstado.SinResolver);
                    Obj("Icono_OK_SWIFT", CondicionEstado.Resuelto);
                    MatE("Monitor_SWIFT_Pantalla", "M_Pantalla_Alerta", "M_Pantalla_OK");
                    MatE("Consola_LED", "M_LED_Ambar", "M_LED_Verde");
                    var pant = Etiqueta(gEst, "Texto_Pantalla_SWIFT", P("Monitor_SWIFT_Pantalla") + new Vector3(0, 0.09f, -0.003f), new Vector2(0.27f, 0.16f), "", UIKit.TextoOscuro);
                    Txt(pant, "A file is missing\nor changed", "Estación aislada\nCSIRT activo", UIKit.TextoOscuro, Color.white);
                    Txt(etiquetaFoco, "ALERTA EN LA ESTACIÓN SWIFT", "ESTACIÓN AISLADA · EVIDENCIA PRESERVADA");
                    break;
                case "Lunes":
                    MatE("Telefono_Luz", "M_LED_Ambar", "M_LED_Verde");
                    var cal = Etiqueta(objs["Calendario_Hoja"].transform, "Texto_Calendario", new Vector3(0, 0.038f, -0.004f), new Vector2(0.095f, 0.06f), "8 FEB\nFERIADO\nFILIPINAS", new Color32(192, 57, 43, 255), null, new Vector3(24, 0, 0));
                    var doc = Etiqueta(objs["Documento_Solicitud"].transform, "Texto_Documento", new Vector3(0, 0.0055f, -0.03f), new Vector2(0.09f, 0.05f), "", UIKit.TextoOscuro, null, new Vector3(90, 0, 0));
                    Txt(doc, "Solicitud de\ncongelamiento\nlunes 8", "Enviada el\nviernes 5\ncon acuse", new Color32(31, 78, 140, 255), verde);
                    Txt(etiquetaFoco, "SOLICITUD DE CONGELAMIENTO · FERIADO EN FILIPINAS", "SOLICITUD ENVIADA Y CONFIRMADA EL VIERNES");
                    break;
                case "Martes":
                    MatE("Monitor_Recepcion_Pantalla", "M_Pantalla_Alerta", "M_Pantalla_OK");
                    MatE("Orden_Sello", "M_Sello_Ambar", "M_Sello_Verde");
                    MatE("Reloj_Pantalla", "M_Pantalla_Apagada", "M_Pantalla_Apagada");
                    Obj("Orden_Sello", CondicionEstado.Siempre);
                    objs["Orden_Sello"].SetActive(true);
                    var rel = Etiqueta(gEst, "Texto_Reloj", P("Reloj_Pantalla") + new Vector3(0, 0.0325f, -0.002f), new Vector2(0.18f, 0.06f), "", ambar);
                    Txt(rel, "09:11", "CONFIRMADA");
                    var mon = Etiqueta(gEst, "Texto_Recepcion", P("Monitor_Recepcion_Pantalla") + new Vector3(0, 0.09f, -0.003f), new Vector2(0.27f, 0.16f), "", UIKit.TextoOscuro);
                    Txt(mon, "Orden leída\n9:11 a. m.", "Recepción\nconfirmada", UIKit.TextoOscuro, Color.white);
                    var ord = Etiqueta(objs["Orden_Sello"].transform, "Texto_Orden", new Vector3(0, 0.001f, 0), new Vector2(0.058f, 0.033f), "", UIKit.TextoOscuro, null, new Vector3(90, 0, 0));
                    Txt(ord, "LEÍDA 9:11", "CONFIRMADA", UIKit.TextoOscuro, Color.white);
                    Txt(etiquetaFoco, "ORDEN LEÍDA A LAS 9:11 A. M. · CONGELAMIENTO TARDÍO", "RECEPCIÓN CONFIRMADA · FONDOS YA RETENIDOS");
                    break;
            }

            // Fecha del módulo sobre el piso, en el borde frontal
            var modDatos = EscenarioData.CrearPorDefecto().dias[indice];
            Etiqueta(gTxt, "Texto_Fecha", new Vector3(0, 0.0615f, -0.98f), new Vector2(2.6f, 0.15f),
                $"{modDatos.fecha.ToUpperInvariant()} · {modDatos.modulo}", new Color32(31, 78, 140, 255), null, new Vector3(90, 0, 0));

            // Anillo de foco
            var anillo = Pieza("Anillo_Foco", "Anillo_Foco", gEst, V(mod.anillo), 0, mod.anillo_escala);
            SetMat(anillo, "M_Foco");
            foreach (var r in anillo.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            anillo.AddComponent<FocoPulso>();
            dt.foco = anillo.transform;

            // Anclaje Cronometro_3D
            var crono = new GameObject("Cronometro_3D").transform;
            crono.SetParent(gAnc, false);
            crono.localPosition = V(L.anclajes.Cronometro_3D);
            var cd = crono.gameObject.AddComponent<CronometroDisplay>();
            cd.titulo = Etiqueta(crono, "Titulo", new Vector3(0, 0.052f, 0), new Vector2(0.39f, 0.035f), "TIEMPO PERDIDO", UIKit.GrisClaro);
            cd.valor = Etiqueta(crono, "Valor", new Vector3(0, 0.002f, 0), new Vector2(0.39f, 0.065f), "4 d 00 h 41 min", ambar);
            cd.detalle = Etiqueta(crono, "Detalle", new Vector3(0, -0.052f, 0), new Vector2(0.39f, 0.035f), "Congelamiento tardío", ambar);

            // Anclaje Panel_Plan
            var panel = new GameObject("Panel_Plan").transform;
            panel.SetParent(gAnc, false);
            panel.localPosition = V(L.anclajes.Panel_Plan);
            var pp = panel.gameObject.AddComponent<PanelPlanDisplay>();
            Color azulOsc = new Color32(31, 78, 140, 255);
            pp.titulo = Etiqueta(panel, "Titulo", new Vector3(0, 0.15f, 0), new Vector2(0.58f, 0.045f), "SECUENCIA DEL CASO", azulOsc);
            pp.cuerpo = Etiqueta(panel, "Cuerpo", new Vector3(0, -0.005f, 0), new Vector2(0.58f, 0.25f), "", UIKit.TextoOscuro, null, null, 26);
            pp.cuerpo.alignment = TextAnchor.UpperLeft;
            pp.pie = Etiqueta(panel, "Pie", new Vector3(0, -0.155f, 0), new Vector2(0.58f, 0.04f), "", verde);

            var ruta = $"{DirPrefabs}/Modulo_{dia}.prefab";
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, ruta);
            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }

        // ------------------------------------------------------------------
        static Camera CrearCamara(Vector3 pos, Vector3 mirar, float near, float far)
        {
            var go = new GameObject("Main Camera");
            go.tag = "MainCamera";
            var cam = go.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color32(27, 34, 48, 255);
            cam.fieldOfView = 40f;
            cam.nearClipPlane = near;
            cam.farClipPlane = far;
            go.AddComponent<AudioListener>();
            go.AddComponent<PhysicsRaycaster>();
            go.transform.position = pos;
            go.transform.LookAt(mirar);
            return cam;
        }

        static void Iluminacion()
        {
            var luz = new GameObject("Luz_Direccional").AddComponent<Light>();
            luz.type = LightType.Directional;
            luz.intensity = 1.05f;
            luz.color = new Color(1f, 0.97f, 0.92f);
            luz.shadows = LightShadows.Soft;
            luz.shadowStrength = 0.55f;
            luz.transform.rotation = Quaternion.Euler(52f, -28f, 0f);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.62f, 0.66f, 0.72f);
            RenderSettings.ambientEquatorColor = new Color(0.45f, 0.48f, 0.53f);
            RenderSettings.ambientGroundColor = new Color(0.25f, 0.27f, 0.3f);
            RenderSettings.skybox = null;
        }

        static GameObject Sistema(EscenarioData esc, string ayuda)
        {
            var sys = new GameObject("Sistema_Incidente");
            var dir = sys.AddComponent<IncidentDirector>();
            dir.escenario = esc;
            dir.ayuda = ayuda;
            sys.AddComponent<ActionPicker>();
            sys.AddComponent<IncidentTimer>();
            sys.AddComponent<PlanBuilder>();
            var es = new GameObject("EventSystem", typeof(EventSystem));
            es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
            return sys;
        }

        static GameObject Tarjeta(string nombre, Transform parent, string dia, float ancho, float alto)
        {
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            q.name = nombre;
            UnityEngine.Object.DestroyImmediate(q.GetComponent<Collider>());
            q.transform.SetParent(parent, false);
            q.transform.localPosition = new Vector3(0, -0.0005f * ancho, 0);
            q.transform.localRotation = Quaternion.Euler(90, 0, 0);
            q.transform.localScale = new Vector3(ancho, alto, 1);
            var r = q.GetComponent<MeshRenderer>();
            r.sharedMaterial = Mats["M_Tarjeta_" + dia];
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return q;
        }

        static void ConstruirEscenaPreview(List<GameObject> prefabs, EscenarioData esc)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var cam = CrearCamara(new Vector3(-6.3f, 2.7f, -3.3f), new Vector3(-6.3f, 0.35f, 0), 0.05f, 200f);
            Iluminacion();
            Sistema(esc, "Elige un día abajo y toca el objeto marcado con el anillo ámbar.");

            var mesa = GameObject.CreatePrimitive(PrimitiveType.Cube);
            mesa.name = "Mesa";
            UnityEngine.Object.DestroyImmediate(mesa.GetComponent<Collider>());
            mesa.transform.position = new Vector3(0, -0.11f, 0);
            mesa.transform.localScale = new Vector3(18f, 0.2f, 4.2f);
            mesa.GetComponent<MeshRenderer>().sharedMaterial = Mats["M_Mesa"];

            var pc = new GameObject("Vista_Previa").AddComponent<PreviewController>();
            pc.camara = cam;
            for (int i = 0; i < prefabs.Count; i++)
            {
                var t = new GameObject("Tarjeta_Preview_" + Dias[i]).transform;
                t.position = new Vector3((i - 1.5f) * 4.2f, 0, 0);
                Tarjeta("Tarjeta_Imagen", t, Dias[i], 3.75f, 2.5f);
                var m = (GameObject)PrefabUtility.InstantiatePrefab(prefabs[i], t);
                m.transform.localPosition = Vector3.zero;
                pc.modulos.Add(m.GetComponent<DayTarget>());
            }
            EditorSceneManager.SaveScene(scene, EscenaPreview);
        }

        static void ConstruirEscenaAR(List<GameObject> prefabs, EscenarioData esc)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var cam = CrearCamara(new Vector3(-0.3f, 0.12f, -0.15f), new Vector3(-0.3f, 0.015f, 0), 0.01f, 20f);
            Iluminacion();
            var sys = Sistema(esc, "Enfoca una tarjeta con la cámara y toca el objeto marcado.");
            var ar = sys.AddComponent<ARSceneController>();
            ar.camaraSimulada = cam;

            var mesa = GameObject.CreatePrimitive(PrimitiveType.Cube);
            mesa.name = "Mesa_Simulada";
            UnityEngine.Object.DestroyImmediate(mesa.GetComponent<Collider>());
            mesa.transform.position = new Vector3(0, -0.006f, 0);
            mesa.transform.localScale = new Vector3(0.95f, 0.01f, 0.3f);
            mesa.GetComponent<MeshRenderer>().sharedMaterial = Mats["M_Mesa"];
            mesa.AddComponent<SoloModoSimulado>();

            for (int i = 0; i < prefabs.Count; i++)
            {
                var go = new GameObject("Tarjeta_" + Dias[i]);
                go.transform.position = new Vector3((i - 1.5f) * 0.2f, 0, 0);
                var img = Tarjeta("Tarjeta_Imagen", go.transform, Dias[i], AnchoTarjeta, AltoTarjeta);
                var m = (GameObject)PrefabUtility.InstantiatePrefab(prefabs[i], go.transform);
                m.transform.localPosition = Vector3.zero;          // pivote al centro de la base, altura 0 en la tarjeta
                m.transform.localScale = Vector3.one * EscalaAR;
                var b = go.AddComponent<ARTargetBinder>();
                b.nombreTarget = "Tarjeta_" + Dias[i];
                b.marcador = AssetDatabase.LoadAssetAtPath<Texture2D>($"{DirMarcadores}/Marcador_{Dias[i]}.png");
                b.anchoImpresoMetros = AnchoTarjeta;
                b.dayTarget = m.GetComponent<DayTarget>();
                b.tarjetaSimulada = img;
            }
            EditorSceneManager.SaveScene(scene, EscenaAR);
        }

        // ------------------------------------------------------------------
        static void Informe(List<GameObject> prefabs)
        {
            foreach (var p in prefabs)
            {
                var dt = p.GetComponent<DayTarget>();
                int tris = 0;
                foreach (var mf in p.GetComponentsInChildren<MeshFilter>(true))
                    if (mf.sharedMesh != null) tris += mf.sharedMesh.triangles.Length / 3;
                var cols = p.GetComponentsInChildren<Collider>(true).Select(c => c.gameObject.name);
                var mats = p.GetComponentsInChildren<Renderer>(true).SelectMany(r => r.sharedMaterials).Where(m => m != null).Select(m => m.name).Distinct();
                Debug.Log($"[BancoAndino] {p.name}: triangulos={tris} colliders=[{string.Join(", ", cols)}] estados={dt.objetos.Count}/{dt.materiales.Count}/{dt.textos.Count} materiales=[{string.Join(", ", mats)}]");
            }
            // Comprobación de orientación/escala de una pieza asimétrica
            var arch = AssetDatabase.LoadAssetAtPath<GameObject>($"{DirFBX}/Archivador_Alto.fbx");
            var inst = UnityEngine.Object.Instantiate(arch);
            var b = inst.GetComponentInChildren<Renderer>().bounds;
            Debug.Log($"[BancoAndino] Archivador_Alto bounds size={b.size} (esperado ~0.40 x 0.85 x 0.25), rot={arch.transform.localRotation.eulerAngles}");
            UnityEngine.Object.DestroyImmediate(inst);
        }
    }
}
