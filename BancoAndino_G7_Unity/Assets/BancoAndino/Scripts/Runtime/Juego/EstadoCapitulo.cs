using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace BancoAndino
{
    /// <summary>Activa objetos solo dentro de un rango de capítulos (por ejemplo, la alerta del sábado o el muro del martes).</summary>
    public class EstadoCapitulo : MonoBehaviour
    {
        public int desde;
        public int hasta = 5;
        public List<GameObject> objetos = new List<GameObject>();
        public bool tambienEnExploracionLibre = true;

        void Update()
        {
            int c = GameManager.Progreso.capituloActual;
            bool on = (GameManager.ExploracionLibre && tambienEnExploracionLibre) || (c >= desde && c <= hasta);
            foreach (var o in objetos) if (o != null && o.activeSelf != on) o.SetActive(on);
        }
    }

}
