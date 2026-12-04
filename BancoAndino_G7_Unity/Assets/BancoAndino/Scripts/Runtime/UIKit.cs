using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace BancoAndino
{
    /// <summary>Paleta y utilidades para construir la interfaz por código (uGUI, fuente integrada).</summary>
    public static class UIKit
    {
        public static readonly Color Gris = new Color32(43, 51, 64, 235);
        public static readonly Color GrisClaro = new Color32(201, 206, 214, 255);
        public static readonly Color Azul = new Color32(31, 78, 140, 255);
        public static readonly Color AzulClaro = new Color32(91, 141, 214, 255);
        public static readonly Color Ambar = new Color32(242, 169, 0, 255);
        public static readonly Color Verde = new Color32(46, 158, 79, 255);
        public static readonly Color Texto = new Color32(245, 247, 250, 255);
        public static readonly Color TextoOscuro = new Color32(26, 28, 31, 255);
        public static readonly Color GrisBoton = new Color32(64, 74, 88, 255);
        public static readonly Color GrisInactivo = new Color32(90, 98, 110, 255);
        // Paleta «Contrarreloj»: azul petróleo, gris, blanco y cian; ámbar = advertencia, rojo = crítico.
        public static readonly Color Petroleo = new Color32(14, 52, 64, 240);
        public static readonly Color PetroleoOscuro = new Color32(9, 30, 38, 245);
        public static readonly Color PetroleoClaro = new Color32(28, 86, 102, 255);
        public static readonly Color Cian = new Color32(56, 214, 230, 255);
        public static readonly Color Rojo = new Color32(214, 64, 52, 255);
        public static readonly Color Blanco = new Color32(244, 247, 249, 255);

        static Font _font;
        public static Font Fuente
        {
            get
            {
                if (_font == null) _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                return _font;
            }
        }

        public static RectTransform Rect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = 5;
            var rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            return rt;
        }

        public static void Anclar(RectTransform rt, Vector2 min, Vector2 max, Vector2 offMin, Vector2 offMax)
        {
            rt.anchorMin = min; rt.anchorMax = max; rt.offsetMin = offMin; rt.offsetMax = offMax;
        }

        public static Image Panel(string name, Transform parent, Color color)
        {
            var rt = Rect(name, parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            return img;
        }

        public static Text Label(string name, Transform parent, string text, int size, Color color, TextAnchor align = TextAnchor.MiddleLeft, FontStyle style = FontStyle.Normal)
        {
            var rt = Rect(name, parent);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = Fuente;
            t.text = text;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.fontStyle = style;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;
        }

        public static Button Boton(string name, Transform parent, string text, Color bg, int size = 30, Color? fg = null)
        {
            var img = Panel(name, parent, bg);
            var b = img.gameObject.AddComponent<Button>();
            var colors = b.colors;
            colors.highlightedColor = new Color(1f, 1f, 1f, 0.92f);
            colors.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
            b.colors = colors;
            var t = Label("Texto", img.transform, text, size, fg ?? Texto, TextAnchor.MiddleCenter, FontStyle.Bold);
            Anclar(t.rectTransform, Vector2.zero, Vector2.one, new Vector2(12, 4), new Vector2(-12, -4));
            return b;
        }

        public static void SetBotonTexto(Button b, string text)
        {
            var t = b.GetComponentInChildren<Text>();
            if (t != null) t.text = text;
        }

        public static LayoutElement Alto(Component c, float h)
        {
            var le = c.gameObject.TryGetComponent<LayoutElement>(out var __c) ? __c : c.gameObject.AddComponent<LayoutElement>();
            le.minHeight = h;
            le.preferredHeight = h;
            return le;
        }

        public static void AsegurarEventSystem()
        {
            if (EventSystem.current != null) return;
            if (Object.FindAnyObjectByType<EventSystem>() != null) return;
            var go = new GameObject("EventSystem", typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM
            go.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
#else
            go.AddComponent<StandaloneInputModule>();
#endif
        }

        public static void AsegurarRaycasterFisico(Camera cam)
        {
            if (cam != null && cam.GetComponent<PhysicsRaycaster>() == null)
                cam.gameObject.AddComponent<PhysicsRaycaster>();
        }

        /// <summary>Etiqueta 3D con lienzo en espacio de mundo. Tamaño en unidades de mundo.</summary>
        public static Text Etiqueta3D(string name, Transform parent, Vector3 localPos, Vector2 size, string text, Color fg, Color? bg = null, int maxFont = 60)
        {
            const float ppu = 500f;
            var go = new GameObject(name, typeof(RectTransform));
            var rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.localPosition = localPos;
            rt.localRotation = Quaternion.identity;
            rt.sizeDelta = size * ppu;
            rt.localScale = Vector3.one / ppu;
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.dynamicPixelsPerUnit = 1f;
            Transform holder = go.transform;
            if (bg.HasValue)
            {
                var img = Panel("Fondo", go.transform, bg.Value);
                img.raycastTarget = false;
                Anclar(img.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            }
            var t = Label("Texto", holder, text, maxFont, fg, TextAnchor.MiddleCenter, FontStyle.Bold);
            Anclar(t.rectTransform, Vector2.zero, Vector2.one, new Vector2(8, 4), new Vector2(-8, -4));
            t.resizeTextForBestFit = true;
            t.resizeTextMinSize = 8;
            t.resizeTextMaxSize = maxFont;
            t.verticalOverflow = VerticalWrapMode.Truncate;
            return t;
        }

        public static string Hex(Color c) => ColorUtility.ToHtmlStringRGB(c);
    }
}
