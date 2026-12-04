using System;
using UnityEngine;
using UnityEngine.UI;

namespace BancoAndino
{
    /// <summary>
    /// Modo ataque: reconstrucción jugable de la Kill Chain. Nadie responde y el
    /// ataque avanza fase por fase; el jugador señala qué control lo habría cortado.
    /// Se abre al cerrar el expediente (una vez), desde la pausa y desde los resultados.
    /// Al terminar u omitir, la partida sigue en modo defensa.
    /// </summary>
    public partial class UIManager
    {
        GameObject _panelAtaque;
        RectTransform _atqContenido;
        ScrollRect _atqScroll;
        Action _atqAlTerminar;
        int _atqFase, _atqElegido, _atqAciertos;

        public bool AtaqueAbierto => _panelAtaque != null && _panelAtaque.activeSelf;
        public int FaseAtaqueActual => _atqFase;
        public int AciertosAtaque => _atqAciertos;

        void ConstruirAtaque()
        {
            _panelAtaque = Modal("Panel_Ataque", "Modo ataque · Kill Chain", new Vector2(0.1f, 0.05f), new Vector2(0.9f, 0.96f), out var cuerpo);
            _atqContenido = UIKit2.Scroll(cuerpo, out _atqScroll);
            UIKit.SetBotonTexto(_panelAtaque.transform.Find("Ventana/Cerrar").GetComponent<Button>(), "Omitir");
        }

        public void AbrirAtaque(Action alTerminar = null)
        {
            _atqAlTerminar = alTerminar;
            _atqFase = 0;
            _atqElegido = -1;
            _atqAciertos = 0;
            SesionIncidente.AsegurarInicializada();
            SesionIncidente.SetModo(ModoJuego.Ataque);   // el cronómetro y el muro muestran la reconstrucción
            DibujarAtaque();
            AbrirModal(_panelAtaque);
            Narrador.Decir("atk_intro");
        }

        /// <summary>El jugador señala el control que habría cortado la fase actual. Devuelve si acertó.</summary>
        public bool ElegirControl(int opcion)
        {
            if (!AtaqueAbierto || _atqFase >= CadenaAtaque.Fases.Count || _atqElegido >= 0) return false;
            _atqElegido = opcion;
            bool ok = opcion == CadenaAtaque.Fases[_atqFase].correcto;
            if (ok) _atqAciertos++;
            AudioManager.Reproducir(ok ? SonidoId.Notificacion : SonidoId.Error);
            Narrador.Decir(ok ? "atk_ok" : "atk_mal");
            DibujarAtaque();
            _atqScroll.verticalNormalizedPosition = 0f;
            return ok;
        }

        public void SiguienteFase()
        {
            if (!AtaqueAbierto || _atqElegido < 0) return;
            _atqFase++;
            _atqElegido = -1;
            if (_atqFase >= CadenaAtaque.Fases.Count)
            {
                AudioManager.Reproducir(SonidoId.Alerta);
                Narrador.Decir("atk_fin");
            }
            else AudioManager.Reproducir(SonidoId.Clic);
            DibujarAtaque();
            _atqScroll.verticalNormalizedPosition = 1f;
        }

        /// <summary>Cierra el modo ataque (terminado u omitido) y continúa en modo defensa.</summary>
        public void TerminarAtaque()
        {
            if (!AtaqueAbierto) return;
            _panelAtaque.SetActive(false);
            Narrador.Detener();
            GameManager.Progreso.ataqueVisto = true;
            SesionIncidente.SetModo(ModoJuego.Defensa);   // también guarda el progreso
            var cb = _atqAlTerminar;
            _atqAlTerminar = null;
            if (!ResultadosAbiertos) Notificacion("Modo defensa: ahora tus decisiones cuentan.", UIKit.Verde);
            cb?.Invoke();
            Refrescar();
        }

        void DibujarAtaque()
        {
            Limpiar(_atqContenido);
            var fases = CadenaAtaque.Fases;
            var rojo = new Color(0.45f, 0.13f, 0.1f, 1f);

            // Barra de las siete fases
            var barra = UIKit.Rect("Fases", _atqContenido);
            UIKit2.Horizontal(barra.gameObject, 0, 8);
            UIKit2.Tam(barra, 76);
            for (int i = 0; i < fases.Count; i++)
            {
                var chip = UIKit2.Panel("Fase_" + i, barra, i < _atqFase ? rojo : i == _atqFase ? UIKit.Ambar : new Color(1, 1, 1, 0.08f));
                var t = UIKit.Label("Texto", chip.transform, $"{i + 1}. {fases[i].nombre}", 19, i == _atqFase ? UIKit.TextoOscuro : UIKit.Blanco, TextAnchor.MiddleCenter, FontStyle.Bold);
                UIKit2.Estirar(t.rectTransform, 6, 4, 6, 4);
            }

            if (_atqFase >= fases.Count) { DibujarFinAtaque(rojo); return; }

            var f = fases[_atqFase];
            Caja(_atqContenido, $"<b>Fase {_atqFase + 1} de {fases.Count} · {f.nombre}</b>\n{f.queHace}", rojo, UIKit.Blanco);
            UIKit.Label("Pregunta", _atqContenido, "¿Qué control habría cortado el ataque aquí?", 27, UIKit.Cian, TextAnchor.MiddleLeft, FontStyle.Bold);
            for (int i = 0; i < f.controles.Length; i++)
            {
                bool respondida = _atqElegido >= 0;
                string marca = !respondida ? "" : i == f.correcto ? "[OK] " : i == _atqElegido ? "[!] " : "";
                var color = !respondida ? UIKit.PetroleoClaro : i == f.correcto ? UIKit.Verde : UIKit.GrisBoton;
                var b = UIKit2.Boton("Control_" + i, _atqContenido, marca + f.controles[i], color, 25);
                b.GetComponentInChildren<Text>().alignment = TextAnchor.MiddleLeft;
                UIKit2.Vertical(b.gameObject, 18, 0).childAlignment = TextAnchor.MiddleLeft;
                UIKit2.Tam(b, 72);
                b.interactable = !respondida || i == f.correcto;
                int k = i;
                b.onClick.AddListener(() => ElegirControl(k));
            }
            if (_atqElegido >= 0)
            {
                bool ok = _atqElegido == f.correcto;
                Caja(_atqContenido, $"<b>{(ok ? "Correcto." : "Eso no lo detiene.")}</b> {f.porQue}\n<b>NIST CSF 2.0:</b> {f.nist}", ok ? new Color(0.12f, 0.45f, 0.25f, 1f) : UIKit.Ambar, ok ? UIKit.Blanco : UIKit.TextoOscuro);
                var sig = UIKit2.Boton("SiguienteFase", _atqContenido, _atqFase == fases.Count - 1 ? "Ver qué pasó ►" : "Nadie lo aplicó: siguiente fase ►", UIKit.PetroleoClaro, 27);
                UIKit2.Tam(sig, 76);
                sig.onClick.AddListener(SiguienteFase);
            }
            LayoutRebuilder.ForceRebuildLayoutImmediate(_atqContenido);
        }

        void DibujarFinAtaque(Color rojo)
        {
            var at = ResultsManager.Ataque;
            Caja(_atqContenido, $"<b>El ataque se completó: el dinero sale del banco.</b>\nCongelamiento: {at.momento}\nTiempo perdido: {IncidentTimer.Formatear(at.minutosPerdidos)}\nSeñalaste el control correcto en {_atqAciertos} de {CadenaAtaque.Fases.Count} fases.", rojo, UIKit.Blanco);
            var def = UIKit2.Boton("IrADefensa", _atqContenido, "Continuar en modo defensa ►", UIKit.Verde, 29);
            UIKit2.Tam(def, 84);
            def.onClick.AddListener(TerminarAtaque);
            UIKit.Label("Resumen", _atqContenido, "EL CONTROL QUE CORTA CADA FASE", 24, UIKit.Cian, TextAnchor.MiddleLeft, FontStyle.Bold);
            for (int i = 0; i < CadenaAtaque.Fases.Count; i++)
            {
                var f = CadenaAtaque.Fases[i];
                Caja(_atqContenido, $"<b>{i + 1}. {f.nombre}</b>: {f.controles[f.correcto]}\n<size=22>NIST CSF 2.0: {f.nist}</size>", new Color(1, 1, 1, 0.07f), UIKit.Blanco);
            }
            LayoutRebuilder.ForceRebuildLayoutImmediate(_atqContenido);
        }
    }
}
