using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace BancoAndino
{
    /// <summary>Material emisivo que parpadea suavemente (alertas, LED). Sin destellos agresivos.</summary>
    public class ParpadeoEmisivo : MonoBehaviour
    {
        public Renderer objetivo;
        public Color color = new Color(1f, 0.66f, 0f);
        public float velocidad = 1.6f;
        public float minimo = 0.25f;
        public float maximo = 1.3f;
        MaterialPropertyBlock _mpb;

        void Update()
        {
            if (objetivo == null) return;
            _mpb ??= new MaterialPropertyBlock();
            float k = Mathf.Lerp(minimo, maximo, 0.5f + 0.5f * Mathf.Sin(Time.time * velocidad * Mathf.PI * 2f));
            _mpb.SetColor("_EmissionColor", color * k);
            _mpb.SetColor("_Color", color);
            objetivo.SetPropertyBlock(_mpb);
        }
    }

}
