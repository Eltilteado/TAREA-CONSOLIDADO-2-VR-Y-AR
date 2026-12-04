using System;
using UnityEngine;
using UnityEngine.UI;

namespace BancoAndino
{
    /// <summary>Controles adicionales para la interfaz construida por código: paneles redondeados, deslizadores, interruptores.</summary>
    public static class UIKit2
    {
        static Sprite _redondeado, _circulo;

        /// <summary>Sprite de rectángulo redondeado (9-slice) generado en tiempo de ejecución.</summary>
        public static Sprite Redondeado
        {
            get
            {
                if (_redondeado != null) return _redondeado;
                const int s = 64, r = 18;
                var tex = new Texture2D(s, s, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = "UI_Redondeado" };
                var px = new Color32[s * s];
                for (int y = 0; y < s; y++)
                    for (int x = 0; x < s; x++)
                    {
                        float dx = Mathf.Max(0, Mathf.Max(r - x, x - (s - 1 - r)));
                        float dy = Mathf.Max(0, Mathf.Max(r - y, y - (s - 1 - r)));
                        float d = Mathf.Sqrt(dx * dx + dy * dy);
                        byte a = (byte)(Mathf.Clamp01(r - d + 0.5f) * 255);
                        px[y * s + x] = new Color32(255, 255, 255, a);
                    }
                tex.SetPixels32(px);
                tex.Apply(false, true);
                _redondeado = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(r + 2, r + 2, r + 2, r + 2));
                return _redondeado;
            }
        }

        public static Sprite Circulo
        {
            get
            {
                if (_circulo != null) return _circulo;
                const int s = 64;
                var tex = new Texture2D(s, s, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "UI_Circulo" };
                var px = new Color32[s * s];
                float c = (s - 1) / 2f;
                for (int y = 0; y < s; y++)
                    for (int x = 0; x < s; x++)
                    {
                        float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c));
                        px[y * s + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(c - d + 0.5f) * 255));
                    }
                tex.SetPixels32(px);
                tex.Apply(false, true);
                _circulo = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f));
                return _circulo;
            }
        }

        public static Image Panel(string nombre, Transform parent, Color color)
        {
            var img = UIKit.Panel(nombre, parent, color);
            img.sprite = Redondeado;
            img.type = Image.Type.Sliced;
            return img;
        }

        public static Button Boton(string nombre, Transform parent, string texto, Color fondo, int tam = 30, Color? fg = null)
        {
            var b = UIKit.Boton(nombre, parent, texto, fondo, tam, fg);
            var img = b.GetComponent<Image>();
            img.sprite = Redondeado;
            img.type = Image.Type.Sliced;
            var nav = b.navigation; nav.mode = Navigation.Mode.None; b.navigation = nav;
            return b;
        }

        public static void Estirar(RectTransform rt, float izq = 0, float abajo = 0, float der = 0, float arriba = 0)
            => UIKit.Anclar(rt, Vector2.zero, Vector2.one, new Vector2(izq, abajo), new Vector2(-der, -arriba));

        public static VerticalLayoutGroup Vertical(GameObject go, int pad = 16, float esp = 10, bool expandirAncho = true)
        {
            var v = go.TryGetComponent<VerticalLayoutGroup>(out var __c) ? __c : go.AddComponent<VerticalLayoutGroup>();
            v.padding = new RectOffset(pad, pad, pad, pad);
            v.spacing = esp;
            v.childControlHeight = true; v.childControlWidth = true;
            v.childForceExpandHeight = false; v.childForceExpandWidth = expandirAncho;
            return v;
        }

        public static HorizontalLayoutGroup Horizontal(GameObject go, int pad = 8, float esp = 10)
        {
            var h = go.TryGetComponent<HorizontalLayoutGroup>(out var __c) ? __c : go.AddComponent<HorizontalLayoutGroup>();
            h.padding = new RectOffset(pad, pad, pad, pad);
            h.spacing = esp;
            h.childControlHeight = true; h.childControlWidth = true;
            h.childForceExpandHeight = true; h.childForceExpandWidth = true;
            return h;
        }

        public static LayoutElement Tam(Component c, float minAlto = -1, float prefAncho = -1, float flexAncho = -1)
        {
            var le = c.TryGetComponent<LayoutElement>(out var __c) ? __c : c.gameObject.AddComponent<LayoutElement>();
            if (minAlto >= 0) { le.minHeight = minAlto; le.preferredHeight = minAlto; le.flexibleHeight = 0; }
            if (prefAncho >= 0) { le.preferredWidth = prefAncho; le.minWidth = prefAncho; }
            if (flexAncho >= 0) le.flexibleWidth = flexAncho;
            return le;
        }

        /// <summary>Contenedor con scroll vertical. Devuelve el contenido (con VerticalLayoutGroup).</summary>
        public static RectTransform Scroll(Transform parent, out ScrollRect scroll)
        {
            var sGo = UIKit.Rect("Scroll", parent);
            Estirar(sGo);
            scroll = sGo.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 40;
            var vp = UIKit.Rect("Viewport", sGo);
            Estirar(vp);
            vp.gameObject.AddComponent<RectMask2D>();
            vp.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, 0.001f);
            var cont = UIKit.Rect("Contenido", vp);
            cont.anchorMin = new Vector2(0, 1); cont.anchorMax = new Vector2(1, 1); cont.pivot = new Vector2(0.5f, 1);
            cont.offsetMin = cont.offsetMax = Vector2.zero;
            Vertical(cont.gameObject, 12, 10);
            cont.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.viewport = vp; scroll.content = cont;
            return cont;
        }

        /// <summary>Fila con etiqueta y deslizador (0..1).</summary>
        public static Slider Deslizador(Transform parent, string etiqueta, float valor, Action<float> alCambiar, float min = 0f, float max = 1f)
        {
            var fila = UIKit.Rect("Fila_" + etiqueta, parent);
            Tam(fila, 70);
            var lab = UIKit.Label("Etiqueta", fila, etiqueta, 28, UIKit.Blanco);
            UIKit.Anclar(lab.rectTransform, new Vector2(0, 0), new Vector2(0.38f, 1), Vector2.zero, Vector2.zero);

            var sRt = UIKit.Rect("Slider", fila);
            UIKit.Anclar(sRt, new Vector2(0.4f, 0.25f), new Vector2(1, 0.75f), new Vector2(0, 0), new Vector2(-20, 0));
            var bg = sRt.gameObject.AddComponent<Image>();
            bg.sprite = Redondeado; bg.type = Image.Type.Sliced; bg.color = new Color(1, 1, 1, 0.15f);
            var fillArea = UIKit.Rect("Fill Area", sRt); Estirar(fillArea, 6, 6, 6, 6);
            var fill = UIKit.Panel("Fill", fillArea, UIKit.Cian); fill.sprite = Redondeado; fill.type = Image.Type.Sliced;
            Estirar(fill.rectTransform);
            var handleArea = UIKit.Rect("Handle Area", sRt); Estirar(handleArea, 14, 0, 14, 0);
            var handle = UIKit.Panel("Handle", handleArea, UIKit.Blanco); handle.sprite = Circulo;
            handle.rectTransform.sizeDelta = new Vector2(44, 0);
            handle.rectTransform.anchorMin = new Vector2(0, -0.4f); handle.rectTransform.anchorMax = new Vector2(0, 1.4f);
            var s = sRt.gameObject.AddComponent<Slider>();
            s.fillRect = fill.rectTransform; s.handleRect = handle.rectTransform; s.targetGraphic = handle;
            s.minValue = min; s.maxValue = max; s.value = valor;
            var nav = s.navigation; nav.mode = Navigation.Mode.None; s.navigation = nav;
            s.onValueChanged.AddListener(v => alCambiar(v));
            return s;
        }

        /// <summary>Botón que alterna entre dos estados con texto «Etiqueta: Sí/No».</summary>
        public static Button Interruptor(Transform parent, string etiqueta, Func<bool> leer, Action<bool> escribir, string si = "Sí", string no = "No")
        {
            Button b = null;
            b = Boton("Interruptor_" + etiqueta, parent, "", UIKit.PetroleoClaro, 28);
            Tam(b, 70);
            void Pintar()
            {
                bool v = leer();
                UIKit.SetBotonTexto(b, $"{etiqueta}: {(v ? si : no)}");
                b.GetComponent<Image>().color = v ? UIKit.PetroleoClaro : UIKit.GrisBoton;
            }
            b.onClick.AddListener(() => { escribir(!leer()); Pintar(); AudioManager.Reproducir(SonidoId.Clic); });
            Pintar();
            return b;
        }
    }
}
