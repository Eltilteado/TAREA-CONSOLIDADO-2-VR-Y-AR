using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;
#endif

namespace BancoAndino
{
    /// <summary>
    /// Cámara en primera persona para PC y tacto.
    /// - Mirar: arrastrar con clic izquierdo o con un dedo (360° horizontal, vertical limitada).
    /// - Toque/clic corto: inspeccionar un objeto o moverse a un punto.
    /// - Vista de inspección: órbita alrededor del objeto, zoom con rueda o pinza.
    /// Distingue toque de arrastre por umbral de distancia, ignora gestos que
    /// empiezan sobre la interfaz y no mezcla ratón y tacto en el mismo gesto.
    /// En AR no se usa: allí la cámara la mueve el seguimiento físico.
    /// </summary>
    public class CameraController : MonoBehaviour
    {
        public static CameraController Instancia { get; private set; }

        [Header("Mirar")]
        [Tooltip("Grados por cada pantalla completa arrastrada (se multiplica por Ajustes.Sensibilidad).")]
        public float gradosPorPantalla = 180f;
        public float pitchMin = -55f;
        public float pitchMax = 60f;
        public float suavizado = 14f;

        [Header("Toque")]
        [Tooltip("Desplazamiento mínimo, en milímetros físicos, para considerar arrastre.")]
        public float umbralMilimetros = 2.5f;
        public float duracionMaximaToque = 0.7f;

        [Header("Zoom de inspección")]
        public float velocidadZoomRueda = 0.15f;
        public float velocidadZoomPinza = 0.006f;

        public Camera Camara { get; private set; }
        public bool Inspeccionando => _objetivoInspeccion != null;
        public InteractableObject ObjetivoInspeccion => _objetivoInspeccion;

        /// <summary>Bloqueo externo (transiciones, paneles modales).</summary>
        public bool Bloqueado { get; set; }

        float _yaw, _pitch, _yawObj, _pitchObj;
        Vector3 _posBase;

        // Gesto en curso
        enum Fuente { Ninguna, Raton, Tacto }
        Fuente _fuente;
        Vector2 _inicio, _ultimo;
        float _tInicio;
        bool _arrastre, _sobreUI;
        float _distPinzaPrev;
        bool _pinza;

        // Inspección
        InteractableObject _objetivoInspeccion;
        float _orbYaw, _orbPitch, _orbDist, _orbYawObj, _orbPitchObj, _orbDistObj;
        float _orbYawInicial;
        [Tooltip("Giro máximo alrededor del objeto en inspección (evita que la cámara atraviese la pared de atrás).")]
        public float orbitaMaxima = 75f;
        Vector3 _volverPos; float _volverYaw, _volverPitch;
        float _mezclaInspeccion;

        readonly List<RaycastResult> _uiHits = new List<RaycastResult>();

        public event System.Action<InteractableObject> ObjetoTocado;
        public event System.Action<HotspotNode> HotspotTocado;

        void Awake()
        {
            Instancia = this;
            Camara = GetComponent<Camera>();
            var e = transform.eulerAngles;
            _yaw = _yawObj = e.y;
            _pitch = _pitchObj = NormalizarPitch(e.x);
            _posBase = transform.position;
        }

        void OnEnable()
        {
#if ENABLE_INPUT_SYSTEM
            EnhancedTouchSupport.Enable();
#endif
        }

        void OnDestroy() { if (Instancia == this) Instancia = null; }

        static float NormalizarPitch(float x) => x > 180f ? x - 360f : x;

        /// <summary>Mueve la cámara a una posición. yaw null = conserva la orientación.</summary>
        public void Teletransportar(Vector3 pos, float? yaw)
        {
            _posBase = pos;
            if (yaw.HasValue) { _yaw = _yawObj = yaw.Value; _pitch = _pitchObj = 0f; }
            if (!Inspeccionando) Aplicar(true);
        }

        public float Yaw => _yawObj;
        public float Pitch => _pitchObj;

        /// <summary>Gira la vista (usado por pruebas y por el arrastre).</summary>
        public void Girar(float dYaw, float dPitch)
        {
            _yawObj += dYaw;
            _pitchObj = Mathf.Clamp(_pitchObj + dPitch, pitchMin, pitchMax);
        }

        // ------------------------------------------------------------------
        public void EntrarInspeccion(InteractableObject obj)
        {
            if (obj == null) return;
            if (!Inspeccionando) { _volverPos = _posBase; _volverYaw = _yawObj; _volverPitch = _pitchObj; }
            _objetivoInspeccion = obj;
            var dir = obj.Centro - _posBase; dir.y = 0;
            _orbYaw = _orbYawObj = dir.sqrMagnitude > 0.001f ? Quaternion.LookRotation(dir).eulerAngles.y : _yawObj;
            _orbYawInicial = _orbYaw;
            _orbPitch = _orbPitchObj = 18f;
            _orbDist = _orbDistObj = Mathf.Clamp(obj.distanciaInspeccion, obj.distanciaMin, obj.distanciaMax);
            _mezclaInspeccion = 0f;
        }

        public void SalirInspeccion()
        {
            if (!Inspeccionando) return;
            _objetivoInspeccion = null;
            _posBase = _volverPos; _yawObj = _volverYaw; _pitchObj = _volverPitch;
        }

        public void ZoomInspeccion(float delta)
        {
            if (!Inspeccionando) return;
            _orbDistObj = Mathf.Clamp(_orbDistObj * (1f - delta), _objetivoInspeccion.distanciaMin, _objetivoInspeccion.distanciaMax);
        }

        // ------------------------------------------------------------------
        void Update()
        {
            LeerEntrada();
            Aplicar(false);
        }

        void Aplicar(bool inmediato)
        {
            float k = inmediato ? 1f : 1f - Mathf.Exp(-suavizado * Time.unscaledDeltaTime);
            if (Inspeccionando)
            {
                _orbYaw = Mathf.LerpAngle(_orbYaw, _orbYawObj, k);
                _orbPitch = Mathf.Lerp(_orbPitch, _orbPitchObj, k);
                _orbDist = Mathf.Lerp(_orbDist, _orbDistObj, k);
                _mezclaInspeccion = Mathf.MoveTowards(_mezclaInspeccion, 1f, Time.unscaledDeltaTime * 2.5f);
                var centro = _objetivoInspeccion.Centro;
                var rot = Quaternion.Euler(_orbPitch, _orbYaw, 0);
                var pos = centro - rot * Vector3.forward * _orbDist;
                float m = inmediato ? 1f : _mezclaInspeccion * _mezclaInspeccion * (3f - 2f * _mezclaInspeccion);
                transform.position = Vector3.Lerp(transform.position, pos, inmediato ? 1f : Mathf.Max(k, m * 0.5f));
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(centro - transform.position), inmediato ? 1f : Mathf.Max(k, m * 0.5f));
                return;
            }
            _yaw = Mathf.LerpAngle(_yaw, _yawObj, k);
            _pitch = Mathf.Lerp(_pitch, _pitchObj, k);
            transform.rotation = Quaternion.Euler(_pitch, _yaw, 0);
            transform.position = inmediato ? _posBase : Vector3.Lerp(transform.position, _posBase, 1f - Mathf.Exp(-18f * Time.unscaledDeltaTime));
        }

        // ------------------------------------------------------------------
        float UmbralPx
        {
            get
            {
                float dpi = Screen.dpi > 1f ? Screen.dpi : 160f;
                return Mathf.Max(8f, umbralMilimetros / 25.4f * dpi);
            }
        }

        bool SobreUI(Vector2 pos)
        {
            var es = EventSystem.current;
            if (es == null) return false;
            _uiHits.Clear();
            es.RaycastAll(new PointerEventData(es) { position = pos }, _uiHits);
            foreach (var h in _uiHits)
                if (h.module is UnityEngine.UI.GraphicRaycaster) return true;
            return false;
        }

        bool PuedeActuar => !Bloqueado && (HotspotNavigation.Instancia == null || !HotspotNavigation.Instancia.EnTransicion)
                            && (UIManager.Instancia == null || !UIManager.Instancia.BloqueaMundo);

        void LeerEntrada()
        {
#if ENABLE_INPUT_SYSTEM
            // Tacto tiene prioridad: si hay dedos en pantalla se ignora el ratón (evita eventos duplicados).
            var toques = Touch.activeTouches;
            if (toques.Count > 0 || _fuente == Fuente.Tacto)
            {
                LeerTacto(toques);
                return;
            }
            var mouse = Mouse.current;
            if (mouse == null) return;

            float rueda = mouse.scroll.ReadValue().y;
            if (Mathf.Abs(rueda) > 0.01f && Inspeccionando && !SobreUI(mouse.position.ReadValue()))
                ZoomInspeccion(Mathf.Sign(rueda) * velocidadZoomRueda);

            var pos = mouse.position.ReadValue();
            if (mouse.leftButton.wasPressedThisFrame) Empezar(Fuente.Raton, pos);
            else if (_fuente == Fuente.Raton && mouse.leftButton.isPressed) Mover(pos);
            else if (_fuente == Fuente.Raton && mouse.leftButton.wasReleasedThisFrame) Terminar(pos);
            else if (_fuente == Fuente.Raton && !mouse.leftButton.isPressed) _fuente = Fuente.Ninguna;

            if (!mouse.leftButton.isPressed && PuedeActuar) Hover(pos);
#endif
        }

#if ENABLE_INPUT_SYSTEM
        void LeerTacto(UnityEngine.InputSystem.Utilities.ReadOnlyArray<Touch> toques)
        {
            if (toques.Count >= 2)
            {
                // Pinza: cancela el toque (no activa nada) y hace zoom en inspección.
                float d = Vector2.Distance(toques[0].screenPosition, toques[1].screenPosition);
                if (!_pinza) { _pinza = true; _distPinzaPrev = d; _arrastre = true; }
                else
                {
                    if (Inspeccionando && !_sobreUI) ZoomInspeccion((d - _distPinzaPrev) * velocidadZoomPinza);
                    _distPinzaPrev = d;
                }
                _fuente = Fuente.Tacto;
                return;
            }
            if (toques.Count == 1)
            {
                var t = toques[0];
                if (_fuente != Fuente.Tacto || t.phase == UnityEngine.InputSystem.TouchPhase.Began) Empezar(Fuente.Tacto, t.screenPosition);
                else if (t.phase == UnityEngine.InputSystem.TouchPhase.Ended || t.phase == UnityEngine.InputSystem.TouchPhase.Canceled)
                {
                    if (t.phase == UnityEngine.InputSystem.TouchPhase.Canceled) _arrastre = true;
                    Terminar(t.screenPosition);
                }
                else if (!_pinza) Mover(t.screenPosition);
                return;
            }
            // Sin dedos: el gesto terminó (por ejemplo tras una pinza).
            _fuente = Fuente.Ninguna;
            _pinza = false;
        }
#endif

        void Empezar(Fuente f, Vector2 pos)
        {
            _fuente = f;
            _inicio = _ultimo = pos;
            _tInicio = Time.unscaledTime;
            _arrastre = false;
            _pinza = false;
            _sobreUI = SobreUI(pos);
        }

        void Mover(Vector2 pos)
        {
            if (_sobreUI) { _ultimo = pos; return; }
            if (!_arrastre && (pos - _inicio).magnitude > UmbralPx) _arrastre = true;
            if (_arrastre && !Bloqueado && (UIManager.Instancia == null || UIManager.Instancia.PermiteMirar))
            {
                var d = pos - _ultimo;
                float escala = gradosPorPantalla * Ajustes.Sensibilidad / Mathf.Max(1, Screen.height);
                float invY = Ajustes.InvertirY ? -1f : 1f;
                if (Inspeccionando)
                {
                    _orbYawObj = Mathf.Clamp(_orbYawObj + d.x * escala, _orbYawInicial - orbitaMaxima, _orbYawInicial + orbitaMaxima);
                    _orbPitchObj = Mathf.Clamp(_orbPitchObj - d.y * escala * invY, -10f, 70f);
                }
                else
                {
                    // Arrastrar hacia la izquierda gira la vista hacia la derecha (como "agarrar" la escena).
                    Girar(-d.x * escala, d.y * escala * invY);
                }
            }
            _ultimo = pos;
        }

        void Terminar(Vector2 pos)
        {
            bool toque = !_arrastre && !_sobreUI && !_pinza && (Time.unscaledTime - _tInicio) <= duracionMaximaToque
                         && (pos - _inicio).magnitude <= UmbralPx;
            _fuente = Fuente.Ninguna;
            _pinza = false;
            if (toque && PuedeActuar) Tocar(pos);
        }

        HotspotNode _hover;
        void Hover(Vector2 pos)
        {
            HotspotNode n = null;
            if (Camara != null && !Inspeccionando && !SobreUI(pos))
            {
                ResolverRayo(Camara.ScreenPointToRay(pos), out _, out n, 40f);
            }
            if (n == _hover) return;
            if (_hover != null) _hover.SetHover(false);
            _hover = n;
            if (_hover != null) _hover.SetHover(true);
        }

        /// <summary>Resuelve un toque corto en pantalla: objeto interactivo o punto de navegación.</summary>
        public bool Tocar(Vector2 pantalla)
        {
            if (Camara == null || Inspeccionando) return false;
            var ray = Camara.ScreenPointToRay(pantalla);
            return TocarRayo(ray, pantalla);
        }

        public bool TocarRayo(Ray ray, Vector2? pantalla = null)
        {
            ResolverRayo(ray, out var obj, out var nodo);
            // Ayuda táctil: si el dedo cae junto a un objeto (sobre el mueble, la pared de al lado...),
            // se elige el objeto disponible más cercano en pantalla que se vea desde la cámara.
            if (obj == null && nodo == null && pantalla.HasValue && Camara != null) obj = ObjetoCercanoEnPantalla(pantalla.Value);
            if (obj != null)
            {
                if (!obj.Disponible) return false;
                if (Vector3.Distance(_posBase, obj.Centro) > obj.distanciaMaxima)
                {
                    UIManager.Instancia?.Aviso("Está demasiado lejos. Acércate usando los puntos del suelo.");
                    return false;
                }
                ObjetoTocado?.Invoke(obj);
                obj.Interactuar();
                return true;
            }
            if (nodo != null && HotspotNavigation.Instancia != null)
            {
                HotspotTocado?.Invoke(nodo);
                return HotspotNavigation.Instancia.MoverA(nodo);
            }
            return false;
        }

        /// <summary>
        /// Resuelve qué toca un rayo. Las paredes, puertas y estructuras lo detienen; los
        /// muebles no: el rayo sigue hasta 1,8 m dentro del mueble para alcanzar lo que está
        /// apoyado sobre él (formularios, monitores, carpetas...). Antes, la caja de colisión
        /// del escritorio tapaba objetos obligatorios y la historia no podía avanzar.
        /// </summary>
        public static bool ResolverRayo(Ray ray, out InteractableObject obj, out HotspotNode nodo, float alcance = 60f)
        {
            obj = null; nodo = null;
            var hits = Physics.RaycastAll(ray, alcance, Capas.MascaraToque, QueryTriggerInteraction.Collide);
            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            float primerMueble = -1f;
            foreach (var h in hits)
            {
                var o = h.collider.GetComponentInParent<InteractableObject>();
                if (o != null)
                {
                    if (!o.Disponible) continue;           // los objetos de otro capítulo ni tapan ni se activan
                    obj = o; return true;
                }
                var n = h.collider.GetComponentInParent<HotspotNode>();
                if (n != null)
                {
                    if (primerMueble >= 0f) continue;      // no se camina «a través» de un mueble
                    nodo = n; return true;
                }
                if (h.collider.gameObject.layer == Capas.Mueble)
                {
                    if (primerMueble < 0f) primerMueble = h.distance;
                    if (h.distance - primerMueble > 1.8f) return false;
                    continue;
                }
                return false;                               // pared, puerta o estructura
            }
            return false;
        }

        /// <summary>Objeto disponible más cercano al punto de pantalla (radio ≈ 7 % del alto) que se vea desde la cámara.</summary>
        InteractableObject ObjetoCercanoEnPantalla(Vector2 pantalla)
        {
            float radio = Mathf.Max(28f, Screen.height * 0.07f);
            InteractableObject mejor = null;
            float mejorD = radio;
            foreach (var o in InteractableObject.Todos)
            {
                if (o == null || !o.Disponible) continue;
                var col = o.GetComponent<Collider>();
                var c = col != null ? col.bounds.center : o.Centro;
                var p = Camara.WorldToScreenPoint(c);
                if (p.z <= 0f) continue;
                float d = Vector2.Distance(pantalla, (Vector2)p);
                if (d >= mejorD) continue;
                if (!ResolverRayo(Camara.ScreenPointToRay(p), out var visto, out _) || visto != o) continue;
                mejor = o; mejorD = d;
            }
            return mejor;
        }

        /// <summary>Para pruebas: procesa un gesto completo (inicio, puntos intermedios y fin).</summary>
        public bool SimularGesto(Vector2 inicio, Vector2 fin, float duracion)
        {
            Empezar(Fuente.Raton, inicio);
            _tInicio = Time.unscaledTime - duracion;
            Mover(Vector2.Lerp(inicio, fin, 0.5f));
            Mover(fin);
            bool eraToque = !_arrastre && !_sobreUI && duracion <= duracionMaximaToque && (fin - inicio).magnitude <= UmbralPx;
            Terminar(fin);
            return eraToque;
        }
    }
}
