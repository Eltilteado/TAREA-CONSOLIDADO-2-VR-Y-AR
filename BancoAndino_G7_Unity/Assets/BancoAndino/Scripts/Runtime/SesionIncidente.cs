using System;
using UnityEngine;

namespace BancoAndino
{
    public enum ModoJuego { Ataque, Defensa }

    [Serializable]
    public class Decision
    {
        public int accion = -1;
        public int responsable = -1;
        public int plazo = -1;

        public bool Completa => accion >= 0 && responsable >= 0 && plazo >= 0;

        public bool EsCorrecta(DiaIncidente d) =>
            Completa && d.acciones[accion].correcta && d.responsables[responsable].correcta && d.plazos[plazo].correcta;
    }

    /// <summary>
    /// Estado compartido por los cuatro módulos: modo, día enfocado y decisiones.
    /// </summary>
    public static class SesionIncidente
    {
        public static EscenarioData Escenario { get; private set; }
        public static ModoJuego Modo { get; private set; } = ModoJuego.Ataque;
        public static int DiaActivo { get; private set; } = -1;
        public static Decision[] Decisiones { get; private set; } = new Decision[0];

        public static event Action Cambio;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ReiniciarEstatico()
        {
            Escenario = null;
            Modo = ModoJuego.Ataque;
            DiaActivo = -1;
            Decisiones = new Decision[0];
            Cambio = null;
        }

        public static void Inicializar(EscenarioData escenario)
        {
            Escenario = escenario != null ? escenario : EscenarioData.CrearPorDefecto();
            Decisiones = new Decision[Escenario.dias.Count];
            for (int i = 0; i < Decisiones.Length; i++) Decisiones[i] = new Decision();
            // Recupera el progreso guardado (compartido entre AR y exploración 3D).
            GameManager.RestaurarEnSesion(Decisiones);
            for (int i = 0; i < Decisiones.Length; i++)
            {
                var d = Decisiones[i]; var dia = Escenario.dias[i];
                if (d.accion >= dia.acciones.Count || d.responsable >= dia.responsables.Count || d.plazo >= dia.plazos.Count)
                    d.accion = d.responsable = d.plazo = -1;
            }
            Modo = (ModoJuego)Mathf.Clamp(GameManager.Progreso.modo, 0, 1);
            Notificar();
        }

        public static void AsegurarInicializada()
        {
            if (Escenario == null) Inicializar(null);
        }

        public static void SetModo(ModoJuego modo)
        {
            Modo = modo;
            GameManager.Guardar();
            Notificar();
        }

        public static void SetDiaActivo(int dia)
        {
            if (DiaActivo == dia) return;
            DiaActivo = dia;
            Notificar();
        }

        public static void Decidir(int dia, int accion, int responsable, int plazo)
        {
            AsegurarInicializada();
            var d = Decisiones[dia];
            d.accion = accion;
            d.responsable = responsable;
            d.plazo = plazo;
            GameManager.Guardar();
            Notificar();
        }

        public static void Reiniciar()
        {
            AsegurarInicializada();
            foreach (var d in Decisiones) { d.accion = d.responsable = d.plazo = -1; }
            GameManager.Guardar();
            Notificar();
        }

        public static bool DiaResuelto(int dia)
        {
            if (Escenario == null || dia < 0 || dia >= Decisiones.Length) return false;
            return Modo == ModoJuego.Defensa && Decisiones[dia].EsCorrecta(Escenario.dias[dia]);
        }

        public static void Notificar() => Cambio?.Invoke();
    }
}
