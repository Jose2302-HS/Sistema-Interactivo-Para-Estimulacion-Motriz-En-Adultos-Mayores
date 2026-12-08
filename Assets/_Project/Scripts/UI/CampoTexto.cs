using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using EstimulacionMotriz.Flujo;

namespace EstimulacionMotriz.UI
{
    public class CampoTexto : MonoBehaviour
    {
        public int maximo = ReglasParticipante.LongitudMaximaAlias;
        public Func<bool> bloqueado;     
        public Action alConfirmar;      

        TMP_Text _texto;
        string _sugerencia = "";
        string _valor = "";

        public string Valor { get { return _valor; } }

        public void Vaciar() { _valor = ""; Pintar(); }

        public static CampoTexto Crear(Transform padre, string sugerencia, float tamano, float xMin, float yMin, float xMax, float yMax)
        {
            var fondo = UIFactory.CrearPanel(padre, "CampoTexto", new Color(1f, 1f, 1f, 0.14f), true);
            UIFactory.Anclar(fondo, xMin, yMin, xMax, yMax);

            var campo = fondo.gameObject.AddComponent<CampoTexto>();
            campo._sugerencia = sugerencia;
            campo._texto = UIFactory.CrearTexto(fondo, "", tamano, TextAlignmentOptions.Left, 0.03f, 0f, 0.97f, 1f);
            campo.Pintar();
            return campo;
        }

        void OnEnable() { Pintar(); }

        void Update()
        {
            if (bloqueado != null && bloqueado()) return;

            foreach (char c in Input.inputString)
            {
                if (c == '\b')
                {
                    if (_valor.Length > 0) _valor = _valor.Substring(0, _valor.Length - 1);
                }
                else if (c == '\n' || c == '\r')
                {
                    if (alConfirmar != null) alConfirmar();
                }
                else if (ReglasParticipante.EsCaracterPermitido(c) && _valor.Length < maximo && !(c == ' ' && _valor.Length == 0))
                {
                    _valor += c;
                }
            }
            Pintar();  
        }

        void Pintar()
        {
            if (_texto == null) return;
            bool cursor = ((int)(Time.unscaledTime * 2f)) % 2 == 0;
            if (_valor.Length == 0)
            {
                _texto.text = cursor ? "|" + _sugerencia : " " + _sugerencia;
                _texto.color = new Color(1f, 1f, 1f, 0.40f);
            }
            else
            {
                _texto.text = _valor + (cursor ? "|" : " ");
                _texto.color = Color.white;
            }
        }
    }
}
