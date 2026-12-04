using UnityEngine;

namespace BancoAndino
{
    /// <summary>Oculta este objeto cuando Vuforia está disponible (solo sirve para el modo simulado).</summary>
    public class SoloModoSimulado : MonoBehaviour
    {
        void Awake()
        {
            if (ARTargetBinder.VuforiaDisponible) gameObject.SetActive(false);
        }
    }
}
