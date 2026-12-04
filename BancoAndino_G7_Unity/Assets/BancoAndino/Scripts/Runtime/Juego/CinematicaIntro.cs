using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace BancoAndino
{
    /// <summary>
    /// Cinemática inicial hecha en Unity (sin video): planos del banco —vestíbulo,
    /// Operaciones, monitoreo, sala de crisis y recepción— con movimientos suaves de
    /// cámara, franjas de cine, título, narración del contexto con subtítulos y música.
    /// Termina con un fundido hacia la cámara del jugador. «Omitir» (o Esc / Espacio)
    /// la salta en cualquier momento sin bloquear el tutorial.
    /// </summary>
    public class CinematicaIntro : MonoBehaviour
    {
        public static CinematicaIntro Instancia { get; private set; }

        [Serializable]
        public class Plano
        {
            public Vector3 desde, hasta, mirarDesde, mirarHasta;
            public string narracion;
            public string rotulo;
            public string titulo;
            public Plano(Vector3 d, Vector3 h, Vector3 md, Vector3 mh, string n, string r, string t = null)
            { desde = d; hasta = h; mirarDesde = md; mirarHasta = mh; narracion = n; rotulo = r; titulo = t; }
        }

        public List<Plano> planos = new List<Plano>
        {
            new Plano(new Vector3(0f, 2.3f, -15.0f), new Vector3(0f, 1.9f, -12.6f), new Vector3(0f, 1.9f, -6f), new Vector3(-1.5f, 1.6f, -4.5f),
                "intro_1", "BANCO ANDINO · OFICINA PRINCIPAL", "BANCO ANDINO\n<size=60>CONTRARRELOJ</size>"),
            new Plano(new Vector3(-7.4f, 2.0f, 2.0f), new Vector3(-8.9f, 1.65f, 3.7f), new Vector3(-11.3f, 1.2f, 5.0f), new Vector3(-11.4f, 1.0f, 5.4f),
                "intro_2", "VIERNES 5 DE FEBRERO · OPERACIONES"),
            new Plano(new Vector3(7.0f, 2.0f, 1.6f), new Vector3(9.0f, 1.65f, 3.5f), new Vector3(11.2f, 1.3f, 4.6f), new Vector3(11.2f, 1.1f, 5.0f),
                "intro_3", "SÁBADO 6 DE FEBRERO · MONITOREO DE SEGURIDAD"),
            new Plano(new Vector3(4.0f, 2.1f, 9.0f), new Vector3(7.4f, 1.8f, 12.2f), new Vector3(9.5f, 1.3f, 14.5f), new Vector3(10.5f, 1.6f, 15.6f),
                "intro_4", "LUNES 8 DE FEBRERO · SALA DE CRISIS"),
            new Plano(new Vector3(5.6f, 1.8f, -0.4f), new Vector3(9.2f, 1.7f, 1.3f), new Vector3(11.5f, 1.4f, 1.9f), new Vector3(11.8f, 2.1f, 1.9f),
                "intro_5", "MARTES 9 DE FEBRERO · 9:11 A. M."),
            new Plano(new Vector3(0f, 1.75f, -12.4f), new Vector3(0f, 1.65f, -10.2f), new Vector3(-0.6f, 1.5f, -7.6f), new Vector3(-1.7f, 1.4f, -7.6f),
                "intro_6", null, "HOY · TÚ ERES EL ANALISTA"),
        };

        public bool Reproduciendo { get; private set; }
        public bool Omitida { get; private set; }
        public int PlanoActual { get; private set; } = -1;

        bool _omitir;
        Canvas _lienzo;
        Image _negro;
        Text _titulo, _rotulo;
        CanvasGroup _grupoTitulo;

        void Awake() => Instancia = this;
        void OnDestroy() { if (Instancia == this) Instancia = null; }

        public void Omitir() { if (Reproduciendo) _omitir = true; }

        // ------------------------------------------------------------------
        void ConstruirUI()
        {
            if (_lienzo != null) { _lienzo.gameObject.SetActive(true); return; }
            var go = new GameObject("Lienzo_Cinematica", typeof(RectTransform));
            go.layer = 5;
            go.transform.SetParent(transform, false);
            _lienzo = go.AddComponent<Canvas>();
            _lienzo.renderMode = RenderMode.ScreenSpaceOverlay;
            _lienzo.sortingOrder = 50;
            var sc = go.AddComponent<CanvasScaler>();
            sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            sc.referenceResolution = new Vector2(1920, 1080);
            sc.matchWidthOrHeight = 0.6f;
            go.AddComponent<GraphicRaycaster>();

            var arriba = UIKit.Panel("Franja_Superior", go.transform, Color.black);
            UIKit.Anclar(arriba.rectTransform, new Vector2(0, 0.89f), Vector2.one, Vector2.zero, Vector2.zero);
            var abajo = UIKit.Panel("Franja_Inferior", go.transform, Color.black);
            UIKit.Anclar(abajo.rectTransform, Vector2.zero, new Vector2(1, 0.11f), Vector2.zero, Vector2.zero);

            var t = UIKit.Label("Titulo", go.transform, "", 96, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            t.supportRichText = true;
            t.raycastTarget = false;
            UIKit.Anclar(t.rectTransform, new Vector2(0.1f, 0.35f), new Vector2(0.9f, 0.7f), Vector2.zero, Vector2.zero);
            t.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(3, -3);
            _titulo = t;
            _grupoTitulo = t.gameObject.AddComponent<CanvasGroup>();
            _grupoTitulo.alpha = 0f;

            _rotulo = UIKit.Label("Rotulo", go.transform, "", 30, UIKit.Cian, TextAnchor.LowerLeft, FontStyle.Bold);
            _rotulo.raycastTarget = false;
            UIKit.Anclar(_rotulo.rectTransform, new Vector2(0.04f, 0.115f), new Vector2(0.8f, 0.2f), Vector2.zero, Vector2.zero);
            _rotulo.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(2, -2);

            var omitir = UIKit2.Boton("Boton_Omitir", go.transform, "Omitir ►", new Color(1, 1, 1, 0.14f), 28);
            UIKit.Anclar(omitir.GetComponent<RectTransform>(), new Vector2(1, 0), new Vector2(1, 0), new Vector2(-250, 22), new Vector2(-30, 96));
            omitir.onClick.AddListener(Omitir);

            _negro = UIKit.Panel("Negro", go.transform, Color.black);
            UIKit2.Estirar(_negro.rectTransform);
            _negro.raycastTarget = false;
        }

        Coroutine _fundido;

        /// <summary>Un solo fundido a la vez: el nuevo reemplaza al anterior (evita que dos fundidos se peleen al omitir).</summary>
        void Fundir(float a, float dur)
        {
            if (_fundido != null) StopCoroutine(_fundido);
            _fundido = StartCoroutine(Negro(a, dur));
        }

        IEnumerator Negro(float a, float dur)
        {
            float a0 = _negro.color.a;
            for (float t = 0; t < 1f; t += Time.unscaledDeltaTime / Mathf.Max(0.01f, dur))
            {
                _negro.color = new Color(0, 0, 0, Mathf.Lerp(a0, a, t));
                yield return null;
            }
            _negro.color = new Color(0, 0, 0, a);
            _fundido = null;
        }

        IEnumerator FundirYEsperar(float a, float dur)
        {
            Fundir(a, dur);
            while (_fundido != null) yield return null;
        }

        /// <summary>Reproduce la cinemática completa (o hasta que se omita) y devuelve el control al jugador.</summary>
        public IEnumerator Reproducir()
        {
            if (Reproduciendo) yield break;
            Reproduciendo = true;
            _omitir = false;
            Omitida = false;
            ConstruirUI();
            var camCtrl = CameraController.Instancia;
            var cam = camCtrl != null ? camCtrl.transform : (Camera.main != null ? Camera.main.transform : null);
            if (camCtrl != null) camCtrl.enabled = false;
            UIManager.Instancia?.MostrarHUD(false);
            _negro.color = Color.black;

            for (int i = 0; i < planos.Count && !_omitir; i++)
            {
                PlanoActual = i;
                var p = planos[i];
                var linea = Narrador.Buscar(p.narracion);
                float dur = Mathf.Max(4.5f, (linea != null ? linea.duracion : 4f) + 0.35f);
                _rotulo.text = p.rotulo ?? "";
                _titulo.text = p.titulo ?? "";
                if (cam != null) { cam.position = p.desde; cam.rotation = Quaternion.LookRotation(p.mirarDesde - p.desde); }
                Fundir(0f, i == 0 ? 1.0f : 0.35f);
                if (!string.IsNullOrEmpty(p.narracion)) Narrador.Decir(p.narracion);
                float t = 0f;
                while (t < dur && !_omitir)
                {
                    t += Time.unscaledDeltaTime;
                    float k = Mathf.Clamp01(t / dur);
                    float e = k * k * (3f - 2f * k);
                    if (cam != null)
                    {
                        var pos = Vector3.Lerp(p.desde, p.hasta, e);
                        cam.position = pos;
                        cam.rotation = Quaternion.LookRotation(Vector3.Lerp(p.mirarDesde, p.mirarHasta, e) - pos);
                    }
                    if (_grupoTitulo != null) _grupoTitulo.alpha = string.IsNullOrEmpty(p.titulo) ? 0f : Mathf.Clamp01(Mathf.Min(t / 0.8f, (dur - t) / 0.6f));
                    if (t > dur - 0.35f && i < planos.Count - 1 && _fundido == null && _negro.color.a < 0.01f) Fundir(1f, 0.3f);
                    yield return null;
                }
            }

            Omitida = _omitir;
            _omitir = false;
            if (Omitida) Narrador.Detener();
            yield return FundirYEsperar(1f, 0.3f);
            _grupoTitulo.alpha = 0f;
            _rotulo.text = "";
            if (camCtrl != null) camCtrl.enabled = true;
            var sm = StoryManager.Instancia;
            if (HotspotNavigation.Instancia != null && sm != null && sm.Capitulo != null) HotspotNavigation.Instancia.ColocarEn(sm.Capitulo.nodoInicio);
            UIManager.Instancia?.MostrarHUD(true);
            GameManager.Progreso.introVista = true;
            GameManager.Guardar();
            yield return FundirYEsperar(0f, 0.5f);
            _lienzo.gameObject.SetActive(false);
            PlanoActual = -1;
            Reproduciendo = false;
        }

        void Update()
        {
            if (!Reproduciendo) return;
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null && (kb.escapeKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame)) Omitir();
#endif
        }
    }
}
