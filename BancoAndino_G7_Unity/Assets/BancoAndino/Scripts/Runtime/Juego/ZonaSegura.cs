using UnityEngine;

namespace BancoAndino
{
    /// <summary>Ajusta el rectángulo a Screen.safeArea (muescas y bordes redondeados).</summary>
    public class ZonaSegura : MonoBehaviour
    {
        Rect _ultima;
        void Update()
        {
            var sa = Screen.safeArea;
            if (sa == _ultima || Screen.width <= 0 || Screen.height <= 0) return;
            _ultima = sa;
            var rt = (RectTransform)transform;
            rt.anchorMin = new Vector2(sa.xMin / Screen.width, sa.yMin / Screen.height);
            rt.anchorMax = new Vector2(sa.xMax / Screen.width, sa.yMax / Screen.height);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }
    }
}
