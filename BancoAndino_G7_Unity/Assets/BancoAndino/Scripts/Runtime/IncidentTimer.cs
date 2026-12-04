using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace BancoAndino
{
    public struct ResultadoIncidente
    {
        public int minutosPerdidos;
        public string momento;
        public bool fondosRetenidos;
        public bool planCompleto;
        public int correctas;
        public int primerDiaCorrecto;
        public bool horaEsSimulacion;
    }

    /// <summary>
    /// Calcula el tiempo perdido entre el inicio del incidente y el congelamiento
    /// efectivo, y lo muestra en los anclajes Cronometro_3D y en la interfaz.
    /// Regla: el congelamiento ocurre en el primer día con decisión correcta
    /// (acción + responsable + plazo). Los fondos quedan retenidos solo si el
    /// plan completo es correcto, lo que implica congelar el viernes.
    /// </summary>
    public class IncidentTimer : MonoBehaviour
    {
        public static IncidentTimer Instancia { get; private set; }
        public float velocidadAnimacion = 4f;

        float _mostrado;
        int _objetivo;

        void OnEnable()
        {
            Instancia = this;
            SesionIncidente.Cambio += Recalcular;
            Recalcular();
            _mostrado = _objetivo;
            Escribir();
        }

        void OnDisable()
        {
            SesionIncidente.Cambio -= Recalcular;
            if (Instancia == this) Instancia = null;
        }

        public static ResultadoIncidente Calcular() => Calcular(SesionIncidente.Modo);

        /// <summary>Calcula el resultado para un modo concreto (permite comparar ataque y defensa).</summary>
        public static ResultadoIncidente Calcular(ModoJuego modo)
        {
            var esc = SesionIncidente.Escenario;
            var r = new ResultadoIncidente { primerDiaCorrecto = -1 };
            if (esc == null) return r;

            r.minutosPerdidos = esc.minutosCongelamientoAtaque;
            r.momento = esc.momentoCongelamientoAtaque;
            r.horaEsSimulacion = false;
            if (modo == ModoJuego.Ataque) return r;

            var dec = SesionIncidente.Decisiones;
            for (int i = 0; i < esc.dias.Count && i < dec.Length; i++)
            {
                var d = esc.dias[i];
                if (!dec[i].EsCorrecta(d)) continue;
                r.correctas++;
                if (d.minutosCongelamiento < r.minutosPerdidos)
                {
                    r.minutosPerdidos = d.minutosCongelamiento;
                    r.momento = d.momentoCongelamiento;
                    r.horaEsSimulacion = d.horaEsSimulacion;
                    r.primerDiaCorrecto = i;
                }
            }
            r.planCompleto = r.correctas == esc.dias.Count && esc.dias.Count > 0;
            r.fondosRetenidos = r.planCompleto;
            return r;
        }

        public static string Formatear(int minutos)
        {
            int d = minutos / 1440, h = (minutos % 1440) / 60, m = minutos % 60;
            return d > 0 ? $"{d} d {h:00} h {m:00} min" : $"{h} h {m:00} min";
        }

        void Recalcular()
        {
            _objetivo = Calcular().minutosPerdidos;
        }

        void Update()
        {
            if (!Mathf.Approximately(_mostrado, _objetivo))
            {
                float paso = Mathf.Max(30f, Mathf.Abs(_objetivo - _mostrado) * velocidadAnimacion * Time.deltaTime);
                _mostrado = Mathf.MoveTowards(_mostrado, _objetivo, paso);
            }
            Escribir();
        }

        void Escribir()
        {
            var r = Calcular();
            string valor = Formatear(Mathf.RoundToInt(_mostrado));
            string modo = SesionIncidente.Modo == ModoJuego.Ataque ? "ATAQUE" : "DEFENSA";
            Color c = r.fondosRetenidos ? UIKit.Verde : UIKit.Ambar;
            foreach (var disp in CronometroDisplay.Todos)
                disp.Mostrar($"TIEMPO PERDIDO · {modo}", valor, r.fondosRetenidos ? "Congelamiento el viernes" : "Congelamiento tardío", c);
        }
    }
}
