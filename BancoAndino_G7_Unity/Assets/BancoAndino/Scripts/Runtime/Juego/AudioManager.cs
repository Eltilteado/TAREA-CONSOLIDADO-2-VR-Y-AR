using System.Collections.Generic;
using UnityEngine;

namespace BancoAndino
{
    public enum SonidoId { Clic, Hotspot, Evidencia, Alerta, Telefono, Exito, Error, Dialogo, Capitulo, Notificacion }

    /// <summary>
    /// Ambiente, música y efectos. Todos los sonidos se sintetizan en el
    /// dispositivo al iniciar (sin archivos de terceros ni conexión): ambiente
    /// de oficina, ventilación de servidores, música instrumental discreta,
    /// timbre de teléfono, notificaciones y confirmaciones. Volúmenes
    /// independientes y silencio en Ajustes.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        const int Frecuencia = 22050;
        static AudioManager _instancia;
        static readonly Dictionary<SonidoId, AudioClip> Efectos = new Dictionary<SonidoId, AudioClip>();
        static AudioClip _ambOficina, _ambServidores, _musica;

        AudioSource _musicaSrc, _oficinaSrc, _servidoresSrc, _sfxSrc;
        float _objServidores, _objOficina = 1f;

        /// <summary>Música generada (para exportarla al video de exposición).</summary>
        public static AudioClip ClipMusica => _musica;

        public static AudioManager Instancia
        {
            get
            {
                if (_instancia == null && Application.isPlaying)
                {
                    _instancia = FindAnyObjectByType<AudioManager>();
                    if (_instancia == null) _instancia = new GameObject("AudioManager").AddComponent<AudioManager>();
                }
                return _instancia;
            }
        }

        void Awake()
        {
            if (_instancia != null && _instancia != this) { Destroy(gameObject); return; }
            _instancia = this;
            DontDestroyOnLoad(gameObject);
            Generar();
            _musicaSrc = Fuente(_musica, true);
            _oficinaSrc = Fuente(_ambOficina, true);
            _servidoresSrc = Fuente(_ambServidores, true);
            _sfxSrc = Fuente(null, false);
            _musicaSrc.Play(); _oficinaSrc.Play(); _servidoresSrc.Play();
            Ajustes.Cambio += AplicarVolumen;
            AplicarVolumen();
        }

        void OnDestroy()
        {
            Ajustes.Cambio -= AplicarVolumen;
            if (_instancia == this) _instancia = null;
        }

        AudioSource Fuente(AudioClip c, bool loop)
        {
            var s = gameObject.AddComponent<AudioSource>();
            s.clip = c; s.loop = loop; s.playOnAwake = false; s.spatialBlend = 0f;
            return s;
        }

        void AplicarVolumen()
        {
            AudioListener.volume = Ajustes.Silencio ? 0f : Ajustes.VolumenGeneral;
        }

        float _duck = 1f;
        /// <summary>Factor actual de la música (1 = normal; baja mientras habla el narrador).</summary>
        public float FactorMusica => _duck;

        void Update()
        {
            float k = 1f - Mathf.Exp(-1.5f * Time.unscaledDeltaTime);
            // Ducking: con el narrador hablando, música al 25 % y ambiente al 55 % (bajada rápida, subida lenta).
            float objetivo = Narrador.Hablando ? 0.25f : 1f;
            float vel = objetivo < _duck ? 6f : 1.2f;
            _duck = Mathf.Lerp(_duck, objetivo, 1f - Mathf.Exp(-vel * Time.unscaledDeltaTime));
            float ambDuck = Mathf.Lerp(0.55f, 1f, (_duck - 0.25f) / 0.75f);
            if (_musicaSrc != null) _musicaSrc.volume = Ajustes.VolumenMusica * 0.55f * _duck;
            float amb = Ajustes.VolumenAmbiente;
            if (_oficinaSrc != null) _oficinaSrc.volume = Mathf.Lerp(_oficinaSrc.volume, amb * 0.35f * _objOficina * ambDuck, k);
            if (_servidoresSrc != null) _servidoresSrc.volume = Mathf.Lerp(_servidoresSrc.volume, amb * 0.55f * _objServidores * ambDuck, k);
        }

        /// <summary>Ajusta el ambiente según la zona (más ventilación en servidores, algo en monitoreo).</summary>
        public void ZonaActual(string zona)
        {
            _objServidores = zona == "servidores" ? 1f : zona == "monitoreo" ? 0.25f : 0.05f;
            _objOficina = zona == "servidores" ? 0.3f : 1f;
        }

        public static void Reproducir(SonidoId id, float volumen = 1f)
        {
            var a = Instancia;
            if (a == null || a._sfxSrc == null) return;
            if (Efectos.TryGetValue(id, out var c)) a._sfxSrc.PlayOneShot(c, volumen * Ajustes.VolumenEfectos);
        }

        /// <summary>Fuente 3D en un objeto del mundo (teléfono, terminal...).</summary>
        public static AudioSource Fuente3D(GameObject go, SonidoId id, bool loop, float volumen)
        {
            _ = Instancia;
            var s = go.TryGetComponent<AudioSource>(out var __c) ? __c : go.AddComponent<AudioSource>();
            s.clip = Efectos.TryGetValue(id, out var c) ? c : null;
            s.loop = loop; s.spatialBlend = 1f; s.minDistance = 1.5f; s.maxDistance = 14f;
            s.rolloffMode = AudioRolloffMode.Linear; s.volume = volumen * Ajustes.VolumenEfectos; s.playOnAwake = false;
            return s;
        }

        // ------------------------------------------------------------------
        // Síntesis
        static void Generar()
        {
            if (_musica != null) return;
            var rnd = new System.Random(7);
            _ambOficina = Bucle("Amb_Oficina", 8f, (t, i, n) =>
            {
                // Ruido marrón suave + zumbido eléctrico leve
                return 0f;
            }, rnd, true, 0.18f, 0.012f, 50f);
            _ambServidores = Bucle("Amb_Servidores", 6f, null, rnd, false, 0.32f, 0.05f, 120f);
            _musica = Musica();

            Efectos[SonidoId.Clic] = Tono("Clic", 0.05f, t => Mathf.Sin(2 * Mathf.PI * 1800 * t) * Env(t, 0.002f, 0.045f) * 0.35f);
            Efectos[SonidoId.Hotspot] = Ruido("Hotspot", 0.45f, rnd, (t, r) => r * Mathf.Sin(Mathf.PI * t / 0.45f) * 0.18f, 0.08f);
            Efectos[SonidoId.Evidencia] = Tono("Evidencia", 0.55f, t =>
                (Mathf.Sin(2 * Mathf.PI * 1046.5f * t) * Env(t, 0.005f, 0.25f) + Mathf.Sin(2 * Mathf.PI * 1568f * Mathf.Max(0, t - 0.12f)) * Env(t - 0.12f, 0.005f, 0.4f)) * 0.25f);
            Efectos[SonidoId.Alerta] = Tono("Alerta", 0.8f, t =>
            {
                float p = t % 0.27f;
                return (t < 0.81f ? Mathf.Sin(2 * Mathf.PI * 880 * t) * Env(p, 0.01f, 0.18f) : 0f) * 0.2f;
            });
            Efectos[SonidoId.Telefono] = Tono("Telefono", 3f, t =>
            {
                bool on = t < 2f;
                float trem = 0.5f + 0.5f * Mathf.Sign(Mathf.Sin(2 * Mathf.PI * 20 * t));
                return on ? (Mathf.Sin(2 * Mathf.PI * 440 * t) + Mathf.Sin(2 * Mathf.PI * 480 * t)) * 0.12f * trem * Env(t, 0.02f, 2f) : 0f;
            });
            Efectos[SonidoId.Exito] = Tono("Exito", 0.9f, t =>
            {
                float s = 0f; float[] f = { 523.25f, 659.25f, 783.99f, 1046.5f };
                for (int i = 0; i < 4; i++) { float tt = t - i * 0.09f; if (tt > 0) s += Mathf.Sin(2 * Mathf.PI * f[i] * tt) * Env(tt, 0.005f, 0.5f); }
                return s * 0.15f;
            });
            Efectos[SonidoId.Error] = Tono("Error", 0.45f, t =>
                (Mathf.Sin(2 * Mathf.PI * 330 * t) * Env(t, 0.005f, 0.18f) + Mathf.Sin(2 * Mathf.PI * 262 * Mathf.Max(0, t - 0.17f)) * Env(t - 0.17f, 0.005f, 0.25f)) * 0.2f);
            Efectos[SonidoId.Dialogo] = Tono("Dialogo", 0.08f, t => Mathf.Sin(2 * Mathf.PI * 620 * t) * Env(t, 0.004f, 0.07f) * 0.12f);
            Efectos[SonidoId.Capitulo] = Tono("Capitulo", 1.8f, t =>
                (Mathf.Sin(2 * Mathf.PI * 220 * t) + 0.6f * Mathf.Sin(2 * Mathf.PI * 329.6f * t) + 0.4f * Mathf.Sin(2 * Mathf.PI * 440 * t)) * Env(t, 0.25f, 1.5f) * 0.12f);
            Efectos[SonidoId.Notificacion] = Tono("Notificacion", 0.3f, t => Mathf.Sin(2 * Mathf.PI * 1318.5f * t) * Env(t, 0.004f, 0.25f) * 0.18f);
        }

        static float Env(float t, float ataque, float caida)
        {
            if (t < 0f) return 0f;
            if (t < ataque) return t / ataque;
            return Mathf.Exp(-(t - ataque) * 5f / Mathf.Max(0.001f, caida));
        }

        static AudioClip Tono(string nombre, float dur, System.Func<float, float> f)
        {
            int n = Mathf.CeilToInt(dur * Frecuencia);
            var d = new float[n];
            for (int i = 0; i < n; i++) d[i] = Mathf.Clamp(f(i / (float)Frecuencia), -1f, 1f);
            var c = AudioClip.Create(nombre, n, 1, Frecuencia, false);
            c.SetData(d, 0);
            return c;
        }

        static AudioClip Ruido(string nombre, float dur, System.Random rnd, System.Func<float, float, float> f, float filtro)
        {
            int n = Mathf.CeilToInt(dur * Frecuencia);
            var d = new float[n];
            float y = 0f;
            for (int i = 0; i < n; i++)
            {
                float r = (float)(rnd.NextDouble() * 2 - 1);
                y += (r - y) * filtro;
                d[i] = f(i / (float)Frecuencia, y * 3f);
            }
            var c = AudioClip.Create(nombre, n, 1, Frecuencia, false);
            c.SetData(d, 0);
            return c;
        }

        /// <summary>Bucle de ambiente sin cortes: ruido filtrado + zumbido, con fundido cruzado entre el final y el inicio.</summary>
        static AudioClip Bucle(string nombre, float dur, System.Func<float, int, int, float> extra, System.Random rnd, bool marron, float gananciaRuido, float gananciaZumbido, float zumbido)
        {
            int n = Mathf.CeilToInt(dur * Frecuencia);
            int cruce = Frecuencia / 2;
            var d = new float[n + cruce];
            float y = 0f, y2 = 0f;
            for (int i = 0; i < d.Length; i++)
            {
                float r = (float)(rnd.NextDouble() * 2 - 1);
                if (marron) { y = Mathf.Clamp(y + r * 0.02f, -1f, 1f) * 0.998f; y2 += (y - y2) * 0.2f; }
                else { y += (r - y) * 0.25f; y2 += (y - y2) * 0.35f; }
                float t = i / (float)Frecuencia;
                float hum = Mathf.Sin(2 * Mathf.PI * zumbido * t) + 0.5f * Mathf.Sin(2 * Mathf.PI * zumbido * 2 * t);
                float lento = 0.85f + 0.15f * Mathf.Sin(2 * Mathf.PI * t / dur);
                d[i] = (y2 * (marron ? 6f : 2.2f) * gananciaRuido + hum * gananciaZumbido) * lento;
            }
            var salida = new float[n];
            for (int i = 0; i < n; i++)
            {
                if (i < cruce) { float a = i / (float)cruce; salida[i] = d[i] * a + d[n + i] * (1f - a); }
                else salida[i] = d[i];
            }
            var c = AudioClip.Create(nombre, n, 1, Frecuencia, false);
            c.SetData(salida, 0);
            return c;
        }

        /// <summary>
        /// Música instrumental de suspenso tecnológico (32 s en bucle, la menor, 96 BPM):
        /// pulso grave en corcheas, arpegio apagado en semicorcheas, colchón de acordes
        /// y un «tic» de reloj discreto. Sintetizada aquí, sin archivos de terceros.
        /// </summary>
        static AudioClip Musica()
        {
            const float bpm = 96f;
            float negra = 60f / bpm, corchea = negra / 2f, semi = negra / 4f;
            int compases = 8;
            float dur = compases * 4 * negra;
            int n = Mathf.CeilToInt(dur * Frecuencia);
            var d = new float[n];
            // Progresión (un acorde por compás): Am, Am, F, F, C, C, G, E
            float[][] acordes =
            {
                new[] { 110f, 220f, 261.63f, 329.63f }, new[] { 110f, 220f, 261.63f, 329.63f },
                new[] { 87.31f, 174.61f, 220f, 261.63f }, new[] { 87.31f, 174.61f, 220f, 261.63f },
                new[] { 65.41f, 196f, 261.63f, 329.63f }, new[] { 65.41f, 196f, 261.63f, 329.63f },
                new[] { 98f, 196f, 246.94f, 293.66f }, new[] { 82.41f, 207.65f, 246.94f, 329.63f },
            };
            int[] patron = { 1, 2, 3, 2, 1, 3, 2, 3, 1, 2, 3, 2, 1, 3, 2, 1 };   // índices de arpegio por semicorchea
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Frecuencia;
                int compas = Mathf.Min(compases - 1, (int)(t / (4 * negra)));
                var ac = acordes[compas];
                float tc = t - compas * 4 * negra;

                // Colchón: acordes suaves con fundido por compás y leve vibrato
                float envPad = Mathf.Clamp01(tc / 0.6f) * Mathf.Clamp01((4 * negra - tc) / 0.5f);
                float pad = 0f;
                for (int k = 1; k < 4; k++)
                {
                    float f = ac[k] * (1f + 0.002f * Mathf.Sin(2 * Mathf.PI * 0.3f * t + k));
                    pad += Mathf.Sin(2 * Mathf.PI * f * t) + 0.25f * Mathf.Sin(2 * Mathf.PI * f * 2f * t);
                }
                pad *= envPad * 0.05f;

                // Pulso grave en corcheas (onda casi cuadrada filtrada)
                float tp = tc % corchea;
                float envBajo = Mathf.Exp(-tp * 7f);
                float bajoRaw = Mathf.Sign(Mathf.Sin(2 * Mathf.PI * ac[0] * t)) * 0.6f + Mathf.Sin(2 * Mathf.PI * ac[0] * t);
                lp += (bajoRaw - lp) * 0.08f;
                float bajo = lp * envBajo * 0.16f;

                // Arpegio en semicorcheas, apagado (plucked), entra desde el compás 3
                int paso = (int)(tc / semi) % 16;
                float ts = tc % semi;
                float fa = ac[patron[paso]] * 2f;
                float envA = Mathf.Exp(-ts * 22f) * (compas >= 2 ? 1f : 0.35f);
                float arp = (Mathf.Sin(2 * Mathf.PI * fa * t) + 0.3f * Mathf.Sin(2 * Mathf.PI * fa * 3f * t)) * envA * 0.045f;

                // Tic de reloj en cada negra (el tiempo corre)
                float tn = tc % negra;
                float tic = tn < 0.012f ? Mathf.Sin(2 * Mathf.PI * 3200f * t) * (1f - tn / 0.012f) * 0.05f : 0f;

                d[i] = Mathf.Clamp(pad + bajo + arp + tic, -1f, 1f);
            }
            // Fundido cruzado corto en el punto de bucle
            int cruce = Frecuencia / 20;
            for (int i = 0; i < cruce; i++) { float a = i / (float)cruce; d[i] *= a; d[n - 1 - i] *= a; }
            var c = AudioClip.Create("Musica_Contrarreloj", n, 1, Frecuencia, false);
            c.SetData(d, 0);
            return c;
        }
    }
}
