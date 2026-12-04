using UnityEngine;

namespace BancoAndino
{
    /// <summary>Pulso suave del anillo ámbar que marca el objeto a inspeccionar.</summary>
    public class FocoPulso : MonoBehaviour
    {
        public float amplitud = 0.08f;
        public float velocidad = 2.4f;
        Vector3 _base;

        void Awake() => _base = transform.localScale;

        void Update()
        {
            float k = 1f + Mathf.Sin(Time.time * velocidad) * amplitud;
            transform.localScale = _base * k;
        }
    }
}
