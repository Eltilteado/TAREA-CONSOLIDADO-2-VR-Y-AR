using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace BancoAndino
{
    /// <summary>Luz que respira levemente (pantallas, racks) para dar vida sin distraer.</summary>
    public class LuzViva : MonoBehaviour
    {
        public float amplitud = 0.08f;
        public float velocidad = 0.7f;
        Light _l; float _base;
        void Awake() { _l = GetComponent<Light>(); if (_l != null) _base = _l.intensity; }
        void Update() { if (_l != null) _l.intensity = _base * (1f + Mathf.Sin(Time.time * velocidad + transform.position.x) * amplitud); }
    }
}
