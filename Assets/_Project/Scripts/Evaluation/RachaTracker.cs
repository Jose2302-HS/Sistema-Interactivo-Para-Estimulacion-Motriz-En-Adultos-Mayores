namespace EstimulacionMotriz.Evaluation
{
    public struct MetricasEvaluacion
    {
        public float TiempoTotalSeg;
        public float TiempoCumpliendoSeg;
        public float MejorRachaSeg;
        public int Interrupciones;
        public int Repeticiones;
        public int RepeticionesObjetivo;
        public float TiempoReaccionMedioSeg;
        public int Errores;
    }

    public class RachaTracker
    {
        float _total, _cumpliendo, _mejor, _actual;
        int _interrupciones;
        bool _veniaCumpliendo;

        public void Reiniciar()
        {
            _total = _cumpliendo = _mejor = _actual = 0f;
            _interrupciones = 0;
            _veniaCumpliendo = false;
        }

        public void Registrar(bool cumple, float dt)
        {
            _total += dt;
            if (cumple)
            {
                _cumpliendo += dt;
                _actual += dt;
                if (_actual > _mejor) _mejor = _actual;
            }
            else
            {
                if (_veniaCumpliendo) _interrupciones++;
                _actual = 0f;
            }
            _veniaCumpliendo = cumple;
        }

        public void PausarPorTracking()
        {
            _actual = 0f;
            _veniaCumpliendo = false; 
        }

        public MetricasEvaluacion Snapshot() => new MetricasEvaluacion
        {
            TiempoTotalSeg = _total,
            TiempoCumpliendoSeg = _cumpliendo,
            MejorRachaSeg = _mejor,
            Interrupciones = _interrupciones
        };
    }
}
