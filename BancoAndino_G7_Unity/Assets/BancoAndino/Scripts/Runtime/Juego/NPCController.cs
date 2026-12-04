using System.Linq;
using UnityEngine;

namespace BancoAndino
{
    /// <summary>
    /// Personaje: reproduce su animación de reposo en bucle, gira suavemente
    /// hacia el jugador al conversar y ejecuta gestos (saludar, señalar).
    /// Usa clips Legacy importados del .glb (Quaternius, CC0). Si el modelo
    /// no trae animaciones, aplica una respiración procedimental.
    /// </summary>
    public class NPCController : MonoBehaviour
    {
        public string nombre;
        public string clipReposo = "Idle";
        public string clipSaludo = "Wave";
        public string clipSenalar = "Interact";
        public bool sentado;
        public Transform modelo;
        public float giroMaximo = 70f;

        Animation _anim;
        Quaternion _rotBase, _rotObjetivo;
        bool _conversando;
        Vector3 _escalaBase;

        void Awake()
        {
            if (modelo == null) modelo = transform.childCount > 0 ? transform.GetChild(0) : transform;
            _anim = GetComponentInChildren<Animation>();
            _rotBase = _rotObjetivo = transform.rotation;
            _escalaBase = modelo.localScale;
        }

        void Start()
        {
            if (_anim == null) return;
            foreach (AnimationState s in _anim)
            {
                bool reposo = Coincide(s.name, sentado ? "Sitting" : clipReposo) || Coincide(s.name, sentado ? "SitIdle" : "Idle_Neutral");
                s.wrapMode = reposo ? WrapMode.Loop : WrapMode.Once;
            }
            Reposo();
            // Desfase para que los personajes no se muevan sincronizados.
            var st = EstadoActual();
            if (st != null) st.normalizedTime = Random.value;
        }

        static bool Coincide(string clip, string nombre) =>
            !string.IsNullOrEmpty(nombre) && (clip == nombre || clip.EndsWith("|" + nombre) || clip.EndsWith("_" + nombre));

        string Buscar(params string[] nombres)
        {
            if (_anim == null) return null;
            foreach (var n in nombres)
                foreach (AnimationState s in _anim)
                    if (Coincide(s.name, n)) return s.name;
            return null;
        }

        AnimationState EstadoActual()
        {
            if (_anim == null) return null;
            foreach (AnimationState s in _anim) if (_anim.IsPlaying(s.name)) return s;
            return null;
        }

        void Reposo()
        {
            var c = sentado ? Buscar("SitIdle", "Sitting", "Man_Sitting", "Female_Sitting") : Buscar(clipReposo, "Idle_Neutral", "Man_Idle", "Female_Idle", "Man_Standing", "Female_Standing");
            if (c != null)
            {
                _anim[c].wrapMode = WrapMode.Loop;
                _anim.CrossFade(c, 0.3f);
            }
        }

        public void Gesto(string gesto)
        {
            if (_anim == null || sentado) return;
            string c = gesto == "saludar" ? Buscar(clipSaludo, "Wave", "Man_Clapping", "Female_Clapping")
                     : gesto == "senalar" ? Buscar(clipSenalar, "Interact", "PickUp", "Man_Standing", "Female_Standing") : null;
            if (c == null) return;
            _anim[c].wrapMode = WrapMode.Once;
            _anim.CrossFade(c, 0.2f);
            var reposo = sentado ? Buscar("SitIdle", "Sitting") : Buscar(clipReposo, "Idle_Neutral", "Man_Idle", "Female_Idle");
            if (reposo != null) _anim.CrossFadeQueued(reposo, 0.3f, QueueMode.CompleteOthers);
        }

        public void EmpezarConversacion(Vector3 posJugador)
        {
            _conversando = true;
            var dir = posJugador - transform.position;
            dir.y = 0;
            if (dir.sqrMagnitude < 0.01f) return;
            var mirar = Quaternion.LookRotation(dir);
            // Limita el giro para que no se vea brusco ni atraviese el escritorio.
            float delta = Mathf.DeltaAngle(_rotBase.eulerAngles.y, mirar.eulerAngles.y);
            _rotObjetivo = Quaternion.Euler(0, _rotBase.eulerAngles.y + Mathf.Clamp(delta, -giroMaximo, giroMaximo), 0);
        }

        public void TerminarConversacion()
        {
            _conversando = false;
            _rotObjetivo = _rotBase;
        }

        void Update()
        {
            transform.rotation = Quaternion.Slerp(transform.rotation, _rotObjetivo, 1f - Mathf.Exp(-4f * Time.deltaTime));
            if (_anim == null && modelo != null)
            {
                float r = 1f + Mathf.Sin(Time.time * 1.6f + GetInstanceID()) * 0.012f;
                modelo.localScale = new Vector3(_escalaBase.x, _escalaBase.y * r, _escalaBase.z);
            }
        }

        public bool Conversando => _conversando;
        public string[] Clips => _anim == null ? new string[0] : _anim.Cast<AnimationState>().Select(s => s.name).ToArray();
    }
}
