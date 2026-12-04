using UnityEngine;

namespace BancoAndino
{
    /// <summary>
    /// Controla la escena Respuesta_AR. Con Vuforia instalado asegura la ARCamera;
    /// sin Vuforia activa un modo simulado (tarjetas sobre la mesa y botones de
    /// día) para que la escena también se pueda probar en el Editor.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public class ARSceneController : MonoBehaviour
    {
        public Camera camaraSimulada;
        public bool modoSimulado { get; private set; }

        void Awake()
        {
            if (ARTargetBinder.VuforiaDisponible)
            {
                ARTargetBinder.AsegurarARCamera();
                modoSimulado = false;
            }
            else
            {
                modoSimulado = true;
                var pc = gameObject.AddComponent<PreviewController>();
                pc.camara = camaraSimulada != null ? camaraSimulada : Camera.main;
                // Las tarjetas miden 15 cm: cámara mucho más cerca que en la vista previa.
                pc.offsetCamara = new Vector3(0f, 0.12f, -0.15f);
            }
        }

        void Start()
        {
            var dir = IncidentDirector.Instancia;
            if (dir == null) return;
            dir.SetAyuda(modoSimulado
                ? "Vuforia no está instalado: modo simulado. Elige una tarjeta abajo y toca el objeto marcado."
                : "Enfoca una tarjeta con la cámara y toca el objeto marcado con el anillo ámbar.");
        }
    }
}
