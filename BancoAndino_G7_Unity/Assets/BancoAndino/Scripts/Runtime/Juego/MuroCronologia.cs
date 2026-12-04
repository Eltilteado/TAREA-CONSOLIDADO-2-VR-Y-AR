using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace BancoAndino
{
    /// <summary>Muro de cronología del capítulo 4: muestra cada día con el estado del plan.</summary>
    public class MuroCronologia : MonoBehaviour
    {
        public Text[] dias = new Text[4];
        public Image[] fondos = new Image[4];
        public Text resultado;

        void OnEnable() { SesionIncidente.Cambio += Refrescar; Refrescar(); }
        void OnDisable() => SesionIncidente.Cambio -= Refrescar;

        void Refrescar()
        {
            var esc = SesionIncidente.Escenario;
            if (esc == null) return;
            for (int i = 0; i < 4 && i < esc.dias.Count; i++)
            {
                var d = esc.dias[i];
                var dec = SesionIncidente.Decisiones.Length > i ? SesionIncidente.Decisiones[i] : null;
                bool ok = dec != null && dec.EsCorrecta(d) && SesionIncidente.Modo == ModoJuego.Defensa;
                bool pendiente = dec == null || !dec.Completa;
                if (dias[i] != null)
                    dias[i].text = $"{d.fecha.ToUpperInvariant()}\n{d.objeto}\n{(SesionIncidente.Modo == ModoJuego.Ataque ? "Ignorado (caso)" : pendiente ? "Pendiente" : ok ? "Respuesta eficaz" : "Respuesta insuficiente")}";
                if (fondos[i] != null)
                    fondos[i].color = SesionIncidente.Modo == ModoJuego.Ataque ? new Color(0.45f, 0.14f, 0.1f) : pendiente ? new Color(0.25f, 0.28f, 0.32f) : ok ? new Color(0.12f, 0.45f, 0.25f) : new Color(0.5f, 0.36f, 0.04f);
            }
            if (resultado != null)
            {
                var r = IncidentTimer.Calcular();
                resultado.text = SesionIncidente.Modo == ModoJuego.Ataque
                    ? "MARTES 9:11 A. M. · LA ORDEN LLEGA TARDE · EL DINERO SALE"
                    : r.fondosRetenidos ? "VIERNES · FONDOS CONGELADOS · EL DINERO NO SALE" : $"CONGELAMIENTO: {r.momento.ToUpperInvariant()}";
                resultado.color = r.fondosRetenidos && SesionIncidente.Modo == ModoJuego.Defensa ? UIKit.Verde : UIKit.Ambar;
            }
        }
    }

}
