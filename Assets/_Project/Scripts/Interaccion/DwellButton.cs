using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using EstimulacionMotriz.UI;

namespace EstimulacionMotriz.Interaccion
{
    [RequireComponent(typeof(Button))]
    public class DwellButton : MonoBehaviour
    {
        public static readonly List<DwellButton> Todos = new List<DwellButton>();

        RectTransform _rect;
        Button _boton;
        RectTransform _relleno;

        public RectTransform Rect => _rect;
        public bool Disponible => isActiveAndEnabled && _boton != null && _boton.interactable;

        void Awake()
        {
            _rect = (RectTransform)transform;
            _boton = GetComponent<Button>();
        }

        void OnEnable() { Todos.Add(this); PonerProgreso(0f); }
        void OnDisable() { Todos.Remove(this); }

        public void AsignarRelleno(RectTransform relleno)
        {
            _relleno = relleno;
            PonerProgreso(0f);
        }

        public void PonerProgreso(float p)
        {
            if (_relleno != null) UIFactory.PonerBarra(_relleno, p);
        }

        public void Activar()
        {
            if (_boton != null) _boton.onClick.Invoke();
        }
    }
}
