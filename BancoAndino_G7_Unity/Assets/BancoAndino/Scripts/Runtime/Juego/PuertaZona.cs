using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace BancoAndino
{
    /// <summary>
    /// Puerta de una zona: cerrada (con letrero del motivo) hasta el capítulo
    /// indicado; después se desliza y deja de bloquear el paso.
    /// </summary>
    public class PuertaZona : MonoBehaviour
    {
        public int capituloMinimo;
        public Transform hoja;
        public Vector3 desplazamientoAbierta = new Vector3(1.3f, 0, 0);
        public Collider bloqueo;
        public Text letrero;
        public string textoCerrada = "ACCESO RESTRINGIDO";
        public string textoAbierta = "";
        Vector3 _cerrada;
        bool _abierta;

        void Awake() { if (hoja != null) _cerrada = hoja.localPosition; }

        bool DebeAbrir => GameManager.ExploracionLibre || GameManager.Progreso.capituloActual >= capituloMinimo;

        void Start()
        {
            _abierta = DebeAbrir;
            Aplicar(true);
        }

        void Update()
        {
            bool abrir = DebeAbrir;
            if (abrir != _abierta)
            {
                _abierta = abrir;
                if (abrir) AudioManager.Reproducir(SonidoId.Notificacion, 0.6f);
            }
            Aplicar(false);
        }

        void Aplicar(bool inmediato)
        {
            if (hoja != null)
            {
                var obj = _cerrada + (_abierta ? desplazamientoAbierta : Vector3.zero);
                hoja.localPosition = inmediato ? obj : Vector3.Lerp(hoja.localPosition, obj, 1f - Mathf.Exp(-3f * Time.deltaTime));
            }
            if (bloqueo != null) bloqueo.enabled = !_abierta;
            if (letrero != null)
            {
                letrero.text = _abierta ? textoAbierta : textoCerrada;
                letrero.color = _abierta ? UIKit.Cian : UIKit.Ambar;
            }
        }
    }

}
