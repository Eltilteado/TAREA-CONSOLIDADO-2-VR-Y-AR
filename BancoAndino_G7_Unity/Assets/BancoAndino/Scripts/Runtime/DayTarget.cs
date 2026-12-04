using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace BancoAndino
{
    public enum CondicionEstado
    {
        /// <summary>Modo Ataque o Defensa sin decisión correcta: la secuencia del caso.</summary>
        SinResolver,
        /// <summary>Modo Defensa con la decisión correcta de este día.</summary>
        Resuelto,
        /// <summary>El plan completo es correcto: fondos retenidos desde el viernes.</summary>
        FondosRetenidos,
        /// <summary>Siempre visible mientras el módulo está activo.</summary>
        Siempre,
    }

    [Serializable]
    public class ObjetoEstado
    {
        public GameObject objeto;
        public CondicionEstado mostrarCuando;
    }

    [Serializable]
    public class MaterialEstado
    {
        public Renderer renderer;
        public Material sinResolver;
        public Material resuelto;
    }

    [Serializable]
    public class TextoEstado
    {
        public Text texto;
        [TextArea] public string sinResolver;
        [TextArea] public string resuelto;
        public Color colorSinResolver = new Color32(242, 169, 0, 255);
        public Color colorResuelto = new Color32(46, 158, 79, 255);
    }

    /// <summary>
    /// Raíz del módulo de un día. Muestra el módulo cuando su tarjeta se detecta
    /// (o cuando se elige en la vista previa) y aplica los estados visibles
    /// según el modo (Ataque/Defensa) y la decisión del jugador.
    /// </summary>
    public class DayTarget : MonoBehaviour
    {
        [Tooltip("0 = Viernes, 1 = Sábado, 2 = Lunes, 3 = Martes")]
        public int indiceDia;
        public string nombreTarjeta = "Tarjeta_Viernes";
        public Transform foco;
        public List<ObjetoEstado> objetos = new List<ObjetoEstado>();
        public List<MaterialEstado> materiales = new List<MaterialEstado>();
        public List<TextoEstado> textos = new List<TextoEstado>();

        public bool Rastreado { get; private set; }
        public static readonly List<DayTarget> Activos = new List<DayTarget>();

        void OnEnable()
        {
            if (!Activos.Contains(this)) Activos.Add(this);
            SesionIncidente.Cambio += Aplicar;
            SesionIncidente.AsegurarInicializada();
            Aplicar();
        }

        void OnDisable()
        {
            Activos.Remove(this);
            SesionIncidente.Cambio -= Aplicar;
        }

        /// <summary>Llamado por la integración AR (tarjeta detectada/perdida) o por la vista previa.</summary>
        public void SetRastreado(bool rastreado)
        {
            Rastreado = rastreado;
            if (rastreado)
            {
                SesionIncidente.SetDiaActivo(indiceDia);
                // Evidencia compartida con la exploración 3D: volver a escanear no la duplica.
                if (EvidenceManager.Registrar(EvidenceManager.EvidenciaDeTarjeta(indiceDia)) && IncidentDirector.Instancia != null)
                    IncidentDirector.Instancia.Avisar("Evidencia registrada: " + EvidenceManager.Buscar(EvidenceManager.EvidenciaDeTarjeta(indiceDia)).titulo);
            }
            else if (SesionIncidente.DiaActivo == indiceDia)
            {
                var otro = Activos.Find(t => t != this && t.Rastreado);
                SesionIncidente.SetDiaActivo(otro != null ? otro.indiceDia : -1);
            }
        }

        public void SetVisible(bool visible)
        {
            foreach (var r in GetComponentsInChildren<Renderer>(true)) r.enabled = visible;
            foreach (var c in GetComponentsInChildren<Collider>(true)) c.enabled = visible;
            foreach (var c in GetComponentsInChildren<Canvas>(true)) c.enabled = visible;
            if (visible)
            {
                Aplicar();
                // Animación controlada por C#: el diorama aparece con un escalado suave sobre la tarjeta.
                if (isActiveAndEnabled) { StopAllCoroutines(); StartCoroutine(Aparecer()); }
            }
        }

        Vector3 _escalaBase;
        bool _escalaCapturada;

        System.Collections.IEnumerator Aparecer()
        {
            if (!_escalaCapturada) { _escalaBase = transform.localScale; _escalaCapturada = true; }
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.45f)
            {
                float e = 1f - Mathf.Pow(1f - t, 3f);
                float rebote = 1f + Mathf.Sin(t * Mathf.PI) * 0.06f;
                transform.localScale = _escalaBase * Mathf.Max(0.01f, e * rebote);
                yield return null;
            }
            transform.localScale = _escalaBase;
        }

        public void Aplicar()
        {
            bool resuelto = SesionIncidente.DiaResuelto(indiceDia);
            bool retenidos = SesionIncidente.Modo == ModoJuego.Defensa && IncidentTimer.Calcular().fondosRetenidos;

            foreach (var o in objetos)
            {
                if (o.objeto == null) continue;
                bool show = o.mostrarCuando switch
                {
                    CondicionEstado.SinResolver => !resuelto,
                    CondicionEstado.Resuelto => resuelto,
                    CondicionEstado.FondosRetenidos => retenidos,
                    _ => true,
                };
                if (o.objeto.activeSelf != show) o.objeto.SetActive(show);
            }
            foreach (var m in materiales)
            {
                if (m.renderer == null) continue;
                var mat = resuelto ? m.resuelto : m.sinResolver;
                if (mat != null) m.renderer.sharedMaterial = mat;
            }
            foreach (var t in textos)
            {
                if (t.texto == null) continue;
                t.texto.text = resuelto ? t.resuelto : t.sinResolver;
                t.texto.color = resuelto ? t.colorResuelto : t.colorSinResolver;
            }
        }
    }
}
