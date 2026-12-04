using System;
using System.Collections.Generic;
using UnityEngine;

namespace BancoAndino
{
    /// <summary>
    /// Reproduce diálogos breves con subtítulos y opciones. Las opciones son
    /// preguntas del analista que obtienen una respuesta corta; no bloquean la
    /// historia. La presentación la hace UIManager (caja de diálogo).
    /// </summary>
    public class DialogueManager : MonoBehaviour
    {
        public static DialogueManager Instancia { get; private set; }

        List<LineaDialogo> _lineas;
        int _indice;
        Action _alTerminar;
        Action<string> _gesto;
        string _respuestaPendiente;
        string _hablanteRespuesta;

        public bool Activo => _lineas != null;
        public string DialogoActual { get; private set; }

        void Awake() => Instancia = this;
        void OnDestroy() { if (Instancia == this) Instancia = null; }

        public void Iniciar(string id, Action<string> gesto, Action alTerminar)
        {
            if (!Guion.Dialogos.TryGetValue(id ?? "", out var lineas) || lineas.Count == 0)
            {
                Debug.LogWarning("[BancoAndino] Diálogo inexistente: " + id);
                alTerminar?.Invoke();
                return;
            }
            DialogoActual = id;
            _lineas = lineas;
            _indice = 0;
            _alTerminar = alTerminar;
            _gesto = gesto;
            _respuestaPendiente = null;
            Mostrar();
        }

        void Mostrar()
        {
            var l = _lineas[_indice];
            if (!string.IsNullOrEmpty(l.gesto)) _gesto?.Invoke(l.gesto);
            AudioManager.Reproducir(SonidoId.Dialogo);
            UIManager.Instancia?.MostrarDialogo(l.hablante, l.texto, l.opciones, Avanzar, Elegir);
        }

        /// <summary>Elegir una pregunta: se muestra la respuesta y luego se continúa.</summary>
        public void Elegir(int i)
        {
            if (!Activo) return;
            var l = _lineas[_indice];
            if (l.opciones == null || i < 0 || i >= l.opciones.Count) { Avanzar(); return; }
            _respuestaPendiente = l.opciones[i].respuesta;
            _hablanteRespuesta = l.hablante;
            UIManager.Instancia?.MostrarDialogo(Guion.Analista, l.opciones[i].texto, null, MostrarRespuesta, null);
        }

        void MostrarRespuesta()
        {
            if (_respuestaPendiente == null) { Avanzar(); return; }
            var r = _respuestaPendiente;
            _respuestaPendiente = null;
            UIManager.Instancia?.MostrarDialogo(_hablanteRespuesta, r, null, Avanzar, null);
        }

        public void Avanzar()
        {
            if (!Activo) return;
            _indice++;
            if (_indice >= _lineas.Count) { Terminar(); return; }
            Mostrar();
        }

        public void Terminar()
        {
            if (!Activo) return;
            _lineas = null;
            DialogoActual = null;
            UIManager.Instancia?.OcultarDialogo();
            var cb = _alTerminar;
            _alTerminar = null;
            cb?.Invoke();
        }

        /// <summary>Para pruebas y para el botón «Saltar»: termina el diálogo completo.</summary>
        public void Saltar()
        {
            while (Activo) Avanzar();
        }
    }
}
