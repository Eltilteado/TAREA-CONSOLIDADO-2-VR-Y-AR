using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace BancoAndino
{
    /// <summary>Tablero 3D del anclaje Panel_Plan: lista acciones y responsables.</summary>
    public class PanelPlanDisplay : MonoBehaviour
    {
        public static readonly List<PanelPlanDisplay> Todos = new List<PanelPlanDisplay>();
        public Text titulo;
        public Text cuerpo;
        public Text pie;

        void OnEnable()
        {
            if (!Todos.Contains(this)) Todos.Add(this);
            if (PlanBuilder.Instancia != null) PlanBuilder.Instancia.Refrescar();
        }

        void OnDisable() => Todos.Remove(this);

        public void Mostrar(string t, string c, string p)
        {
            if (titulo != null) titulo.text = t;
            if (cuerpo != null) cuerpo.text = c;
            if (pie != null) pie.text = p;
        }
    }
}
