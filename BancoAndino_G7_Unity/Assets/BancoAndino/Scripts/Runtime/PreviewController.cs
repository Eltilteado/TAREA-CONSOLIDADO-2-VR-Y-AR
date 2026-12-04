using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace BancoAndino
{
    /// <summary>
    /// Vista previa en Windows sin cámara ni Vuforia: botones para recorrer los
    /// cuatro días, cámara que encuadra cada módulo y órbita con el ratón
    /// (clic derecho para girar, rueda para acercar).
    /// </summary>
    public class PreviewController : MonoBehaviour
    {
        public Camera camara;
        public List<DayTarget> modulos = new List<DayTarget>();
        public Vector3 offsetCamara = new Vector3(0f, 2.7f, -3.3f);
        public float suavizado = 5f;

        int _sel = -1;
        float _yaw;
        float _zoom = 1f;
        Vector3 _centro;
        readonly List<Button> _botones = new List<Button>();

        public int Seleccionado => _sel;

        void Start()
        {
            if (camara == null) camara = Camera.main;
            if (modulos.Count == 0) modulos.AddRange(FindObjectsByType<DayTarget>(FindObjectsSortMode.None));
            modulos.Sort((a, b) => a.indiceDia.CompareTo(b.indiceDia));
            ConstruirBarra();
            Seleccionar(0, true);
        }

        void ConstruirBarra()
        {
            var canvas = IncidentDirector.Lienzo;
            if (canvas == null) return;
            var barra = UIKit.Panel("Barra_Dias", canvas.transform, UIKit.Gris);
            UIKit.Anclar(barra.rectTransform, new Vector2(0, 0), new Vector2(1, 0), Vector2.zero, new Vector2(0, 104));
            var h = barra.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.padding = new RectOffset(16, 16, 14, 14);
            h.spacing = 12;
            h.childControlWidth = true; h.childControlHeight = true;
            h.childForceExpandWidth = true; h.childForceExpandHeight = true;
            var esc = SesionIncidente.Escenario;
            for (int i = 0; i < modulos.Count; i++)
            {
                string txt = esc != null && modulos[i].indiceDia < esc.dias.Count ? esc.dias[modulos[i].indiceDia].fecha : modulos[i].name;
                var b = UIKit.Boton("Dia_" + i, barra.transform, txt, UIKit.Azul, 28);
                int k = i;
                b.onClick.AddListener(() => Seleccionar(k, false));
                _botones.Add(b);
            }
            var todos = UIKit.Boton("Vista_General", barra.transform, "Vista general", UIKit.GrisBoton, 28);
            todos.onClick.AddListener(() => Seleccionar(-1, false));
            _botones.Add(todos);
            if (IncidentDirector.Instancia != null)
                IncidentDirector.Instancia.SetAyuda("Elige un día abajo y toca el objeto marcado con el anillo ámbar. Clic derecho: girar · rueda: acercar.");
        }

        public void Seleccionar(int i, bool inmediato)
        {
            _sel = i;
            _yaw = 0f;
            _zoom = 1f;
            for (int k = 0; k < modulos.Count; k++) modulos[k].SetRastreado(k == i);
            for (int k = 0; k < _botones.Count; k++)
            {
                var img = _botones[k].GetComponent<Image>();
                bool activo = (k == i) || (i < 0 && k == _botones.Count - 1);
                img.color = activo ? UIKit.Ambar : (k == _botones.Count - 1 ? UIKit.GrisBoton : UIKit.Azul);
                _botones[k].GetComponentInChildren<Text>().color = activo ? UIKit.TextoOscuro : UIKit.Texto;
            }
            if (ActionPicker.Instancia != null) ActionPicker.Instancia.Cerrar();
            _centro = CentroObjetivo();
            if (inmediato && camara != null) ColocarCamara(1f);
        }

        Vector3 CentroObjetivo()
        {
            if (_sel >= 0 && _sel < modulos.Count) return modulos[_sel].transform.position + Vector3.up * offsetCamara.y * 0.13f;
            if (modulos.Count == 0) return Vector3.zero;
            var c = Vector3.zero;
            foreach (var m in modulos) c += m.transform.position;
            return c / modulos.Count + Vector3.up * offsetCamara.y * 0.11f;
        }

        Vector3 OffsetActual()
        {
            float esc = _sel >= 0 ? 1f : Mathf.Max(1f, modulos.Count * 1.25f);
            return Quaternion.Euler(0, _yaw, 0) * (offsetCamara * esc * _zoom);
        }

        void ColocarCamara(float t)
        {
            var pos = _centro + OffsetActual();
            camara.transform.position = Vector3.Lerp(camara.transform.position, pos, t);
            var rot = Quaternion.LookRotation(_centro - pos, Vector3.up);
            camara.transform.rotation = Quaternion.Slerp(camara.transform.rotation, rot, t);
        }

        void Update()
        {
            if (camara == null) return;
#if ENABLE_INPUT_SYSTEM
            var mouse = Mouse.current;
            if (mouse != null)
            {
                if (mouse.rightButton.isPressed) _yaw += mouse.delta.ReadValue().x * 0.25f;
                float s = mouse.scroll.ReadValue().y;
                if (Mathf.Abs(s) > 0.01f) _zoom = Mathf.Clamp(_zoom * (s > 0 ? 0.9f : 1.1f), 0.45f, 1.8f);
            }
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.digit1Key.wasPressedThisFrame) Seleccionar(0, false);
                if (kb.digit2Key.wasPressedThisFrame) Seleccionar(1, false);
                if (kb.digit3Key.wasPressedThisFrame) Seleccionar(2, false);
                if (kb.digit4Key.wasPressedThisFrame) Seleccionar(3, false);
                if (kb.digit0Key.wasPressedThisFrame) Seleccionar(-1, false);
            }
#endif
            ColocarCamara(1f - Mathf.Exp(-suavizado * Time.deltaTime));
        }
    }
}
