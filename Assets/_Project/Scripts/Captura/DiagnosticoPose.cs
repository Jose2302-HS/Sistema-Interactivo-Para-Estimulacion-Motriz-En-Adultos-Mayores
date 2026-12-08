using UnityEngine;
using EstimulacionMotriz.Core;
using EstimulacionMotriz.Evaluation;

namespace EstimulacionMotriz.Captura
{
    public class DiagnosticoPose : MonoBehaviour
    {
        const string Recordatorio =
            "Panel de operador - F1\n" +
            "Diagnóstico de pose - F3\n" +
            "Esc: cancelar y volver al menú";

        [SerializeField, Tooltip("Muestra en la esquina superior izquierda el recordatorio de atajos (F1, F3 y Esc). Está desmarcado: las teclas siguen funcionando igual. Márcalo si quieres volver a verlo.")]
        bool mostrarRecordatorioDeAtajos = false;

        bool _visible = false;   
        readonly ParametrosEvaluacion _parametrosPorDefecto = new ParametrosEvaluacion();  
        GUIStyle _estilo, _estiloRecordatorio;

        void Update()
        {
            if (Input.GetKeyDown(KeyCode.F3)) _visible = !_visible;
        }

        void OnGUI()
        {
            if (_estilo == null)
            {
                _estilo = new GUIStyle(GUI.skin.label) { fontSize = 15 };
                _estilo.normal.textColor = Color.yellow;

                _estiloRecordatorio = new GUIStyle(GUI.skin.label) { fontSize = 14 };
                _estiloRecordatorio.normal.textColor = new Color(1f, 1f, 1f, 0.55f);
            }

            float yRecordatorio = 6f;
            if (_visible)
            {
                DibujarPanel();
                yRecordatorio = 8f + 236f + 6f;
            }

            if (mostrarRecordatorioDeAtajos)
                GUI.Label(new Rect(10f, yRecordatorio, 420f, 66f), Recordatorio, _estiloRecordatorio);
        }

        void DibujarPanel()
        {
            string t = "DIAGNÓSTICO DE POSE (F3 oculta)\n"
                     + "Detecciones/s: " + PoseBridge.DeteccionesPorSegundo.ToString("F1") + "\n"
                     + "Último dato hace: " + PoseBridge.SegundosDesdeUltimaPublicacion.ToString("F2") + " s\n";

            if (PoseBridge.TryObtener(out PoseFrame f))
            {
                t += "HombroIzq: " + Fmt(f.HombroIzq, f.VisHombroIzq) + "\n"
                   + "HombroDer: " + Fmt(f.HombroDer, f.VisHombroDer) + "\n"
                   + "MunecaIzq: " + Fmt(f.MunecaIzq, f.VisMunecaIzq) + "\n"
                   + "MunecaDer: " + Fmt(f.MunecaDer, f.VisMunecaDer) + "\n";

                var gm = GameManager.Instance;
                if (gm != null && gm.Escala.EstaCalibrado)
                {
                    float altD = gm.Escala.Normalizar(f.HombroDer.y - f.MunecaDer.y);
                    float altI = gm.Escala.Normalizar(f.HombroIzq.y - f.MunecaIzq.y);
                    t += "ALTURA muñeca sobre hombro (anchos de hombro)\n"
                       + "   Der: " + altD.ToString("F2") + "    Izq: " + altI.ToString("F2") + "\n"
                       + "Así se interpretan (valores por defecto):\n"
                       + "   Der: " + Estado(f, Mano.Derecha, gm) + "\n"
                       + "   Izq: " + Estado(f, Mano.Izquierda, gm);
                }
                else
                {
                    t += "(La altura en anchos de hombro aparece al calibrar)";
                }
            }
            else
            {
                t += "SIN CUERPO / SIN TRACKING";
            }

            GUI.Box(new Rect(8, 8, 470, 236), GUIContent.none);
            GUI.Label(new Rect(14, 10, 460, 232), t, _estilo);
        }

        string Estado(PoseFrame f, Mano mano, GameManager gm)
        {
            float altura;
            switch (LecturaMuneca.Leer(f, mano, gm.Escala, _parametrosPorDefecto, -1f, out altura))
            {
                case EstadoMuneca.Visible: return "se ve";
                case EstadoMuneca.FueraDeVista: return "FUERA DE VISTA (se asume mano abajo)";
                default: return "NO FIABLE (cuenta como 'no te veo')";
            }
        }

        static string Fmt(Vector2 p, float vis) =>
            "x=" + p.x.ToString("F2") + " y=" + p.y.ToString("F2") + " vis=" + vis.ToString("F2");
    }
}
