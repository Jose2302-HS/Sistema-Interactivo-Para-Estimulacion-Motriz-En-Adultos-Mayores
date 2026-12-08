using UnityEngine;

namespace EstimulacionMotriz.Captura
{
    public class MousePoseSource : IPoseSource
    {
        public string Nombre => "Mouse (simulado)";

        const float AlturaReposo = 0.95f;

        public bool TryGetFrame(out PoseFrame frame)
        {
            if (Input.GetKey(KeyCode.T)) { frame = default(PoseFrame); return false; }

            float aspecto = Screen.height > 0 ? (float)Screen.width / Screen.height : 1f;

            var mouse = new Vector2(
                Mathf.Clamp01(Input.mousePosition.x / Screen.width) * aspecto,
                Mathf.Clamp01(1f - Input.mousePosition.y / Screen.height));

            var hombroIzq = new Vector2(0.3f * aspecto, 0.5f);
            var hombroDer = new Vector2(0.7f * aspecto, 0.5f);

            bool ambas = Input.GetKey(KeyCode.LeftControl);
            bool soloIzq = Input.GetKey(KeyCode.LeftShift) && !ambas;

            Vector2 reposoIzq = new Vector2(hombroIzq.x, AlturaReposo);
            Vector2 reposoDer = new Vector2(hombroDer.x, AlturaReposo);

            frame = new PoseFrame
            {
                TieneCuerpo = true,
                HombroIzq = hombroIzq,
                HombroDer = hombroDer,
                MunecaIzq = (ambas || soloIzq) ? mouse : reposoIzq,
                MunecaDer = (ambas || !soloIzq) ? mouse : reposoDer,
                VisHombroIzq = 1f, VisHombroDer = 1f, VisMunecaIzq = 1f, VisMunecaDer = 1f
            };
            return true;
        }
    }
}
