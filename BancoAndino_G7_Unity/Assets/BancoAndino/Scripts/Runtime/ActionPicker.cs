using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace BancoAndino
{
    /// <summary>
    /// Panel que se abre al tocar un objeto: muestra la evidencia del día y
    /// permite elegir acción, responsable y plazo (modo Defensa). En modo
    /// Ataque muestra lo que ocurrió y las opciones quedan como consulta.
    /// </summary>
    public class ActionPicker : MonoBehaviour
    {
        public static ActionPicker Instancia { get; private set; }

        GameObject _panel;
        RectTransform _contenido;
        ScrollRect _scroll;
        int _dia = -1;
        readonly int[] _sel = { -1, -1, -1 };
        string _mensaje;
        bool _mensajeOk;

        public int DiaAbierto => Abierto ? _dia : -1;
        public bool Abierto => _panel != null && _panel.activeSelf;

        void Awake() => Instancia = this;

        void OnEnable() => SesionIncidente.Cambio += AlCambiar;
        void OnDisable() => SesionIncidente.Cambio -= AlCambiar;

        void Start()
        {
            if (_panel == null) Construir();
        }

        void Construir()
        {
            var canvas = IncidentDirector.Lienzo;
            if (canvas == null) return;
            var bg = UIKit.Panel("Panel_ActionPicker", canvas.transform, UIKit.Gris);
            UIKit.Anclar(bg.rectTransform, new Vector2(0.5f, 0.12f), new Vector2(0.99f, 0.88f), Vector2.zero, Vector2.zero);
            _panel = bg.gameObject;

            var scrollGo = UIKit.Rect("Scroll", bg.transform);
            UIKit.Anclar(scrollGo, Vector2.zero, Vector2.one, new Vector2(10, 10), new Vector2(-10, -10));
            _scroll = scrollGo.gameObject.AddComponent<ScrollRect>();
            _scroll.horizontal = false;
            _scroll.movementType = ScrollRect.MovementType.Clamped;
            _scroll.scrollSensitivity = 30;
            var viewport = UIKit.Rect("Viewport", scrollGo);
            UIKit.Anclar(viewport, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            viewport.gameObject.AddComponent<RectMask2D>();
            var vpImg = viewport.gameObject.AddComponent<Image>();
            vpImg.color = new Color(0, 0, 0, 0.001f);
            _contenido = UIKit.Rect("Contenido", viewport);
            _contenido.anchorMin = new Vector2(0, 1);
            _contenido.anchorMax = new Vector2(1, 1);
            _contenido.pivot = new Vector2(0.5f, 1);
            _contenido.offsetMin = _contenido.offsetMax = Vector2.zero;
            var vlg = _contenido.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(16, 16, 12, 16);
            vlg.spacing = 10;
            vlg.childControlHeight = true;
            vlg.childControlWidth = true;
            vlg.childForceExpandHeight = false;
            vlg.childForceExpandWidth = true;
            var fit = _contenido.gameObject.AddComponent<ContentSizeFitter>();
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            _scroll.viewport = viewport;
            _scroll.content = _contenido;

            _panel.SetActive(false);
        }

        public void Abrir(int dia)
        {
            SesionIncidente.AsegurarInicializada();
            if (_panel == null) Construir();
            if (_panel == null || dia < 0 || dia >= SesionIncidente.Escenario.dias.Count) return;
            if (PlanBuilder.Instancia != null) PlanBuilder.Instancia.Cerrar();
            _dia = dia;
            var dec = SesionIncidente.Decisiones[dia];
            _sel[0] = dec.accion; _sel[1] = dec.responsable; _sel[2] = dec.plazo;
            _mensaje = null;
            _panel.SetActive(true);
            _panel.transform.SetAsLastSibling();
            Redibujar();
            _scroll.verticalNormalizedPosition = 1f;
        }

        public void Cerrar()
        {
            if (_panel != null) _panel.SetActive(false);
        }

        void AlCambiar()
        {
            if (Abierto) Redibujar();
        }

        /// <summary>Selecciona una opción. grupo: 0 acción, 1 responsable, 2 plazo.</summary>
        public void Seleccionar(int grupo, int opcion)
        {
            _sel[grupo] = opcion;
            _mensaje = null;
            Redibujar();
        }

        public void Confirmar()
        {
            if (_dia < 0 || _sel[0] < 0 || _sel[1] < 0 || _sel[2] < 0) return;
            var d = SesionIncidente.Escenario.dias[_dia];
            var fallos = new List<string>();
            if (!d.acciones[_sel[0]].correcta) fallos.Add("la acción");
            if (!d.responsables[_sel[1]].correcta) fallos.Add("el responsable");
            if (!d.plazos[_sel[2]].correcta) fallos.Add("el plazo");
            _mensajeOk = fallos.Count == 0;
            _mensaje = _mensajeOk
                ? "Acción ejecutada. " + d.cambioDefensa
                : "La secuencia no cambia. Revisa " + string.Join(", ", fallos) + ".";
            SesionIncidente.Decidir(_dia, _sel[0], _sel[1], _sel[2]);
        }

        void Redibujar()
        {
            if (_contenido == null || _dia < 0) return;
            for (int i = _contenido.childCount - 1; i >= 0; i--)
            {
                var c = _contenido.GetChild(i).gameObject;
                c.SetActive(false);
                Destroy(c);
            }

            var d = SesionIncidente.Escenario.dias[_dia];
            bool defensa = SesionIncidente.Modo == ModoJuego.Defensa;

            var fila = UIKit.Rect("Encabezado", _contenido);
            var h = fila.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.childControlWidth = true; h.childControlHeight = true; h.childForceExpandWidth = false; h.spacing = 10;
            var titulo = UIKit.Label("Titulo", fila, $"{d.fecha} · {d.modulo}", 34, UIKit.Texto, TextAnchor.MiddleLeft, FontStyle.Bold);
            titulo.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            var cerrar = UIKit.Boton("Cerrar", fila, "Cerrar", UIKit.Azul, 26);
            var le = cerrar.gameObject.AddComponent<LayoutElement>();
            le.minWidth = 140; le.preferredWidth = 140; le.minHeight = 56;
            cerrar.onClick.AddListener(Cerrar);

            var modo = UIKit.Label("Modo", _contenido, defensa ? "MODO DEFENSA · elige acción, responsable y plazo" : "MODO ATAQUE · así ocurrió", 24,
                defensa ? UIKit.AzulClaro : UIKit.Ambar, TextAnchor.MiddleLeft, FontStyle.Bold);

            Caja("Evidencia", $"<b>Evidencia · {d.objeto}</b>\n{d.evidenciaAtaque}", UIKit.Ambar, UIKit.TextoOscuro);
            if (!defensa)
                Caja("Ocurrio", $"<b>Lo que ocurrió</b>\n{d.loQueOcurrio}\n<i>Cambia a modo Defensa para decidir.</i>", new Color32(70, 80, 95, 255), UIKit.Texto);

            Grupo(0, "Acción", d.acciones, defensa);
            Grupo(1, "Responsable", d.responsables, defensa);
            Grupo(2, "Plazo", d.plazos, defensa);

            if (defensa)
            {
                bool listo = _sel[0] >= 0 && _sel[1] >= 0 && _sel[2] >= 0;
                var asignar = UIKit.Boton("Asignar", _contenido, "Asignar al plan", listo ? UIKit.Verde : UIKit.GrisInactivo, 30);
                asignar.interactable = listo;
                UIKit.Alto(asignar, 72);
                asignar.onClick.AddListener(Confirmar);

                if (_mensaje == null && SesionIncidente.DiaResuelto(_dia))
                {
                    _mensaje = "Acción ejecutada. " + d.cambioDefensa;
                    _mensajeOk = true;
                }
                if (_mensaje != null)
                    Caja("Resultado", (_mensajeOk ? "[OK] " : "[!] ") + _mensaje, _mensajeOk ? UIKit.Verde : UIKit.Ambar,
                        _mensajeOk ? UIKit.Texto : UIKit.TextoOscuro);
            }
            LayoutRebuilder.ForceRebuildLayoutImmediate(_contenido);
        }

        void Caja(string nombre, string texto, Color fondo, Color fg)
        {
            var img = UIKit.Panel(nombre, _contenido, fondo);
            var v = img.gameObject.AddComponent<VerticalLayoutGroup>();
            v.padding = new RectOffset(16, 16, 12, 12);
            v.childControlHeight = true; v.childControlWidth = true; v.childForceExpandHeight = false;
            var t = UIKit.Label("Texto", img.transform, texto, 27, fg);
            t.supportRichText = true;
        }

        void Grupo(int grupo, string titulo, List<OpcionDecision> opciones, bool interactivo)
        {
            UIKit.Label("Titulo_" + titulo, _contenido, titulo, 28, UIKit.GrisClaro, TextAnchor.MiddleLeft, FontStyle.Bold);
            for (int i = 0; i < opciones.Count; i++)
            {
                bool sel = _sel[grupo] == i;
                var color = sel ? UIKit.Azul : UIKit.GrisBoton;
                var b = UIKit.Boton($"Opcion_{grupo}_{i}", _contenido, (sel ? "> " : "") + opciones[i].texto, color, 26);
                var t = b.GetComponentInChildren<Text>();
                t.alignment = TextAnchor.MiddleLeft;
                t.fontStyle = sel ? FontStyle.Bold : FontStyle.Normal;
                var v = b.gameObject.AddComponent<VerticalLayoutGroup>();
                v.padding = new RectOffset(18, 18, 12, 12);
                v.childControlHeight = true; v.childControlWidth = true; v.childForceExpandHeight = false;
                b.gameObject.AddComponent<LayoutElement>().minHeight = 64;
                b.interactable = interactivo;
                int g = grupo, o = i;
                b.onClick.AddListener(() => Seleccionar(g, o));
            }
        }
    }
}
