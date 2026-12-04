using UnityEngine;
using UnityEngine.EventSystems;

namespace BancoAndino
{
    /// <summary>
    /// Objeto táctil (impresora, monitor, teléfono, orden de congelamiento...).
    /// Un toque abre la evidencia y las opciones de acción, responsable y plazo.
    /// Requiere un Collider y un PhysicsRaycaster en la cámara.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class InteractableEvidence : MonoBehaviour, IPointerClickHandler
    {
        public int indiceDia;

        public void OnPointerClick(PointerEventData eventData) => Abrir();

        public void Abrir()
        {
            SesionIncidente.SetDiaActivo(indiceDia);
            var picker = ActionPicker.Instancia;
            if (picker != null) picker.Abrir(indiceDia);
        }
    }
}
