using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace BancoAndino
{
    /// <summary>
    /// Sonido de un objeto mientras su objetivo está pendiente (teléfono que suena,
    /// alerta de la terminal). Muestra subtítulo de sonido si está activado.
    /// </summary>
    public class SonidoPendiente : MonoBehaviour
    {
        public SonidoId sonido = SonidoId.Telefono;
        public int capitulo = 3;
        public string objetivoQueLoDetiene;
        public float intervalo = 6f;
        public string subtitulo = "[Teléfono sonando]";
        public float volumen = 0.7f;
        public Transform vibrar;
        AudioSource _src;
        float _proximo;
        Vector3 _basePos;

        void Start()
        {
            _src = AudioManager.Fuente3D(gameObject, sonido, false, volumen);
            _proximo = Time.time + 2f;
            if (vibrar != null) _basePos = vibrar.localPosition;
        }

        bool Activo => GameManager.Progreso.capituloActual == capitulo && !GameManager.ExploracionLibre
                       && !GameManager.Progreso.objetivos.Contains(objetivoQueLoDetiene);

        void Update()
        {
            bool activo = Activo;
            if (activo && Time.time >= _proximo && (UIManager.Instancia == null || !UIManager.Instancia.HayModal))
            {
                _proximo = Time.time + intervalo;
                if (_src != null && _src.clip != null) { _src.volume = volumen * Ajustes.VolumenEfectos; _src.Play(); }
                UIManager.Instancia?.SubtituloSonido(subtitulo);
            }
            if (!activo && _src != null && _src.isPlaying) _src.Stop();
            if (vibrar != null)
                vibrar.localPosition = _basePos + (_src != null && _src.isPlaying ? new Vector3(Mathf.Sin(Time.time * 60f) * 0.002f, 0, 0) : Vector3.zero);
        }
    }

}
