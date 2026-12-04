using System;
using System.Collections.Generic;
using UnityEngine;

namespace BancoAndino
{
    [Serializable]
    public class OpcionDecision
    {
        public string texto;
        public bool correcta;

        public OpcionDecision(string texto, bool correcta)
        {
            this.texto = texto;
            this.correcta = correcta;
        }
    }

    [Serializable]
    public class DiaIncidente
    {
        public string id;
        public string fecha;
        public string modulo;
        public string objeto;
        [TextArea(2, 5)] public string evidenciaAtaque;
        [TextArea(2, 5)] public string loQueOcurrio;
        [TextArea(2, 5)] public string cambioDefensa;
        public List<OpcionDecision> acciones = new List<OpcionDecision>();
        public List<OpcionDecision> responsables = new List<OpcionDecision>();
        public List<OpcionDecision> plazos = new List<OpcionDecision>();

        [Tooltip("Minutos desde el inicio del incidente hasta el congelamiento si la decisión de este día es la primera correcta.")]
        public int minutosCongelamiento;
        public string momentoCongelamiento;
        [Tooltip("Marca si la hora usada es un dato de simulación (no aparece en el caso).")]
        public bool horaEsSimulacion = true;
    }

    /// <summary>
    /// Datos editables del escenario 6 «Respuesta a incidentes». Las horas que
    /// no aparecen en el caso se marcan como dato de simulación.
    /// </summary>
    [CreateAssetMenu(menuName = "Banco Andino/Escenario de incidente", fileName = "Escenario6_RespuestaIncidentes")]
    public class EscenarioData : ScriptableObject
    {
        public string titulo = "Caso Banco Andino · Escenario 6 «Respuesta a incidentes»";
        public string grupo = "Grupo 7 · NRC 30188";
        public string inicioEtiqueta = "Viernes 5 feb, 08:30 (dato de simulación)";
        public List<DiaIncidente> dias = new List<DiaIncidente>();

        [Header("Modo Ataque (secuencia del caso)")]
        public int minutosCongelamientoAtaque = 5801;
        public string momentoCongelamientoAtaque = "Martes 9 feb, 9:11 a. m. (hora del caso): la orden se lee y el congelamiento llega tarde";

        public const string Sim = " (dato de simulación)";

        public static EscenarioData CrearPorDefecto()
        {
            var e = CreateInstance<EscenarioData>();
            e.name = "Escenario6_RespuestaIncidentes";

            // T0 = viernes 5 feb 08:30 (simulación). Congelamientos a las 11:00 (simulación).
            e.dias.Add(new DiaIncidente
            {
                id = "Viernes",
                fecha = "Viernes 5 de febrero",
                modulo = "Puesto de Hugo Benavides",
                objeto = "Impresora",
                evidenciaAtaque = "La impresora está apagada junto al escritorio: indicador sin luz y bandeja vacía. Hugo ve la impresora apagada y lo interpreta como una avería común.",
                loQueOcurrio = "Se trata como una falla de hardware y nadie revisa las confirmaciones SWIFT que debían imprimirse.",
                cambioDefensa = "Se concilian los mensajes SWIFT con el registro del sistema, se detectan las órdenes no autorizadas y se escala de inmediato. El congelamiento se solicita el mismo viernes.",
                acciones =
                {
                    new OpcionDecision("Reiniciar la impresora y revisar el lunes", false),
                    new OpcionDecision("Conciliar los mensajes SWIFT con el registro del sistema y escalar de inmediato", true),
                    new OpcionDecision("Pedir un técnico de soporte para la impresora", false),
                },
                responsables =
                {
                    new OpcionDecision("Hugo Benavides, solo", false),
                    new OpcionDecision("Hugo Benavides escala a Jefatura de Operaciones y al equipo de respuesta (CSIRT)", true),
                    new OpcionDecision("Proveedor externo de impresoras", false),
                },
                plazos =
                {
                    new OpcionDecision("Inmediato: el mismo viernes", true),
                    new OpcionDecision("El lunes, al volver del fin de semana", false),
                    new OpcionDecision("Cuando llegue el técnico", false),
                },
                minutosCongelamiento = 150,
                momentoCongelamiento = "Viernes 5 feb, 11:00" + Sim,
            });

            e.dias.Add(new DiaIncidente
            {
                id = "Sabado",
                fecha = "Sábado 6 de febrero",
                modulo = "Estación SWIFT",
                objeto = "Monitor SWIFT",
                evidenciaAtaque = "El monitor de la estación SWIFT muestra el icono de alerta y el mensaje «A file is missing or changed».",
                loQueOcurrio = "El mensaje se toma como un problema técnico del software y no se activa la respuesta a incidentes.",
                cambioDefensa = "La estación se aísla, se preserva la evidencia y se activa el CSIRT. Se confirma el fraude y se pide el congelamiento.",
                acciones =
                {
                    new OpcionDecision("Reinstalar el software SWIFT para quitar el mensaje", false),
                    new OpcionDecision("Aislar la estación, preservar evidencia y activar el plan de respuesta", true),
                    new OpcionDecision("Ignorar el aviso hasta el lunes", false),
                },
                responsables =
                {
                    new OpcionDecision("Operador de turno", false),
                    new OpcionDecision("CSIRT / Seguridad de la Información con Jefatura de Operaciones", true),
                    new OpcionDecision("Mesa de ayuda de TI", false),
                },
                plazos =
                {
                    new OpcionDecision("Inmediato: el mismo sábado", true),
                    new OpcionDecision("El lunes en horario de oficina", false),
                    new OpcionDecision("En la próxima ventana de mantenimiento", false),
                },
                minutosCongelamiento = 1590,
                momentoCongelamiento = "Sábado 6 feb, 11:00" + Sim,
            });

            e.dias.Add(new DiaIncidente
            {
                id = "Lunes",
                fecha = "Lunes 8 de febrero",
                modulo = "Mesa de coordinación",
                objeto = "Teléfono",
                evidenciaAtaque = "El banco solicita congelar los fondos. El calendario indica feriado en Filipinas.",
                loQueOcurrio = "La solicitud se envía por los canales habituales y no hay quien la atienda por el feriado.",
                cambioDefensa = "La solicitud se envía desde el viernes por SWIFT y se confirma por teléfono con el banco corresponsal y el banco receptor, previendo el feriado.",
                acciones =
                {
                    new OpcionDecision("Enviar la solicitud por correo y esperar respuesta", false),
                    new OpcionDecision("Solicitar el congelamiento por SWIFT y confirmarlo por teléfono con el corresponsal y el banco receptor, considerando el feriado", true),
                    new OpcionDecision("Esperar a que pase el feriado en Filipinas", false),
                },
                responsables =
                {
                    new OpcionDecision("Asistente administrativo", false),
                    new OpcionDecision("Jefatura de Operaciones con el área Legal / Cumplimiento", true),
                    new OpcionDecision("Nadie: se espera respuesta automática", false),
                },
                plazos =
                {
                    new OpcionDecision("Antes del cierre, con acuse de recibo", true),
                    new OpcionDecision("Cuando respondan", false),
                    new OpcionDecision("Al día siguiente del feriado", false),
                },
                minutosCongelamiento = 4470,
                momentoCongelamiento = "Lunes 8 feb, 11:00" + Sim,
            });

            e.dias.Add(new DiaIncidente
            {
                id = "Martes",
                fecha = "Martes 9 de febrero",
                modulo = "Puesto de seguimiento",
                objeto = "Orden de congelamiento",
                evidenciaAtaque = "La pantalla de recepción y el sello de hora muestran que la orden se lee a las 9:11 a. m. El congelamiento llega tarde.",
                loQueOcurrio = "Nadie hace seguimiento a la recepción de la orden y se pierde el margen para retener los fondos.",
                cambioDefensa = "Cada orden tiene responsable y plazo. Se confirma la recepción y se registra el sello de hora; los fondos ya estaban retenidos desde el viernes.",
                acciones =
                {
                    new OpcionDecision("Dar por recibida la orden sin confirmar", false),
                    new OpcionDecision("Confirmar la recepción y lectura de la orden y registrar el sello de hora", true),
                    new OpcionDecision("Reenviar la misma orden sin llamar", false),
                },
                responsables =
                {
                    new OpcionDecision("Área Legal / Cumplimiento con el CSIRT", true),
                    new OpcionDecision("Hugo Benavides, solo", false),
                    new OpcionDecision("Sin responsable asignado", false),
                },
                plazos =
                {
                    new OpcionDecision("Confirmación en menos de una hora tras el envío" + Sim, true),
                    new OpcionDecision("Al final del día", false),
                    new OpcionDecision("Sin plazo definido", false),
                },
                minutosCongelamiento = 5801,
                momentoCongelamiento = "Martes 9 feb, 9:11 a. m. (hora del caso)",
                horaEsSimulacion = false,
            });

            return e;
        }
    }
}
