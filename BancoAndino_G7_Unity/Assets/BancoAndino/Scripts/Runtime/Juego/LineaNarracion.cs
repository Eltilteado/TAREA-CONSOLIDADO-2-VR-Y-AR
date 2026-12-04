namespace BancoAndino
{
    /// <summary>Tramo de subtítulo sincronizado con la voz (segundos desde el inicio del audio).</summary>
    public struct CueNarracion
    {
        public float inicio, fin;
        public string texto;
        public CueNarracion(float i, float f, string t) { inicio = i; fin = f; texto = t; }
    }

    /// <summary>Una línea del narrador: id del audio (Resources/Narracion/&lt;id&gt;), texto, duración y subtítulos.</summary>
    public class LineaNarracion
    {
        public readonly string id;
        public readonly string texto;
        public readonly float duracion;
        public readonly CueNarracion[] cues;
        public LineaNarracion(string id, string texto, float duracion, CueNarracion[] cues)
        {
            this.id = id; this.texto = texto; this.duracion = duracion; this.cues = cues;
        }
    }
}
