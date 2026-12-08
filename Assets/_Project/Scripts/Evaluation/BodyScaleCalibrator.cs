using System;
using UnityEngine;
using EstimulacionMotriz.Captura;

namespace EstimulacionMotriz.Evaluation
{
    public class BodyScaleCalibrator
    {
        public const int MuestrasRequeridas = 30;
        const float AnchoMinimoPlausible = 0.05f;
        const float VisibilidadMinima = 0.5f;

        int _muestras;
        float _suma;

        public bool EstaCalibrado => _muestras >= MuestrasRequeridas;
        public float Progreso => Mathf.Clamp01(_muestras / (float)MuestrasRequeridas);
        public float AnchoHombros => _muestras > 0 ? _suma / _muestras : 0f;

        public void Reiniciar() { _muestras = 0; _suma = 0f; }

        public void AcumularMuestra(PoseFrame f)
        {
            if (EstaCalibrado) return;
            if (!f.TieneCuerpo || f.VisHombroIzq < VisibilidadMinima || f.VisHombroDer < VisibilidadMinima) return;
            float ancho = Vector2.Distance(f.HombroIzq, f.HombroDer);
            if (ancho < AnchoMinimoPlausible) return;
            _suma += ancho;
            _muestras++;
        }

        public float Normalizar(float distancia)
        {
            if (!EstaCalibrado) throw new InvalidOperationException("BodyScaleCalibrator no está calibrado.");
            return distancia / AnchoHombros;
        }
    }
}
