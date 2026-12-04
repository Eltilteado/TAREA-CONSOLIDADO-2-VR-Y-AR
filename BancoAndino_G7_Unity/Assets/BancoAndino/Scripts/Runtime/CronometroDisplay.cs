using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace BancoAndino
{
    /// <summary>Pantalla 3D del anclaje Cronometro_3D.</summary>
    public class CronometroDisplay : MonoBehaviour
    {
        public static readonly List<CronometroDisplay> Todos = new List<CronometroDisplay>();
        public Text titulo;
        public Text valor;
        public Text detalle;

        void OnEnable() { if (!Todos.Contains(this)) Todos.Add(this); }
        void OnDisable() => Todos.Remove(this);

        public void Mostrar(string t, string v, string d, Color c)
        {
            if (titulo != null) titulo.text = t;
            if (valor != null) { valor.text = v; valor.color = c; }
            if (detalle != null) { detalle.text = d; detalle.color = c; }
        }
    }
}
