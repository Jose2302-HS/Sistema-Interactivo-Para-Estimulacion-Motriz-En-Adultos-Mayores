using UnityEngine;

namespace EstimulacionMotriz.Captura
{
    public class EntradaCamara : MonoBehaviour
    {
        [Tooltip("Actívalo solo si, al levantar tu mano DERECHA, se mueve la muñeca IZQUIERDA en el diagnóstico.")]
        [SerializeField] bool invertirIzquierdaDerecha = false;

        void Awake()
        {
            PoseBridge.UsarCamara = true;
            PoseBridge.InvertirIzqDer = invertirIzquierdaDerecha;
        }

        void OnDestroy()
        {
            PoseBridge.UsarCamara = false;
        }
    }
}
