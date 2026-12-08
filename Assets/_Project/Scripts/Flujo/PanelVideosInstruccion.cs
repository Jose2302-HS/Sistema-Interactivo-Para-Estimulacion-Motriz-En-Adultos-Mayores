using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;
using EstimulacionMotriz.UI;

namespace EstimulacionMotriz.Flujo
{
    public static class DisposicionVideos
    {
        public static Rect Celda(int cantidad, int indice)
        {
            if (cantidad <= 1) return Rect.MinMaxRect(0.12f, 0.22f, 0.88f, 0.95f);
            return indice == 0 ? Rect.MinMaxRect(0.03f, 0.22f, 0.49f, 0.95f)
                               : Rect.MinMaxRect(0.51f, 0.22f, 0.97f, 0.95f);
        }
    }

    public class PanelVideosInstruccion
    {
        const int AnchoMaximoTextura = 1280;   

        class Celda
        {
            public RectTransform contenedor;
            public RawImage imagen;
            public AspectRatioFitter ajuste;
            public TMP_Text aviso;
            public VideoPlayer reproductor;
            public RenderTexture textura;
        }

        readonly RectTransform _raiz;
        readonly GameObject _raizReproductores;
        readonly Celda[] _celdas = new Celda[2];

        public RectTransform Raiz { get { return _raiz; } }

        public PanelVideosInstruccion(Transform padre, Action alVolver)
        {
            _raiz = UIFactory.CrearPanel(padre, "PanelVideosInstruccion", UIFactory.ColorFondo, true);
            for (int i = 0; i < _celdas.Length; i++) _celdas[i] = CrearCelda(i);
            UIFactory.CrearBoton(_raiz, "Atrás", 36, UIFactory.ColorBotonSecundario, 0.04f, 0.04f, 0.26f, 0.17f, () => alVolver());

            _raizReproductores = new GameObject("ReproductoresVideo");
        }

        Celda CrearCelda(int numero)
        {
            var c = new Celda();
            c.contenedor = UIFactory.CrearPanel(_raiz, "CeldaVideo" + numero, new Color(0f, 0f, 0f, 0.45f), false);

            var go = new GameObject("Video", typeof(RectTransform), typeof(RawImage), typeof(AspectRatioFitter));
            go.transform.SetParent(c.contenedor, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            c.imagen = go.GetComponent<RawImage>();
            c.imagen.raycastTarget = false;
            c.ajuste = go.GetComponent<AspectRatioFitter>();
            c.ajuste.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            c.ajuste.aspectRatio = 16f / 9f;

            c.aviso = UIFactory.CrearTexto(c.contenedor, "", 32, TextAlignmentOptions.Center, 0.05f, 0.40f, 0.95f, 0.60f);
            c.contenedor.gameObject.SetActive(false);
            return c;
        }

        public void Mostrar(VideoClip videoUno, VideoClip videoDos)
        {
            Detener();

            var clips = new List<VideoClip>();
            if (videoUno != null) clips.Add(videoUno);
            if (videoDos != null) clips.Add(videoDos);

            for (int i = 0; i < clips.Count && i < _celdas.Length; i++)
                Reproducir(_celdas[i], clips[i], DisposicionVideos.Celda(clips.Count, i));
        }

        void Reproducir(Celda c, VideoClip clip, Rect lugar)
        {
            UIFactory.Anclar(c.contenedor, lugar.xMin, lugar.yMin, lugar.xMax, lugar.yMax);
            c.contenedor.gameObject.SetActive(true);
            c.aviso.text = "";

            float reduccion = clip.width > AnchoMaximoTextura ? AnchoMaximoTextura / (float)clip.width : 1f;
            int ancho = Mathf.Max(2, Mathf.RoundToInt(clip.width * reduccion));
            int alto = Mathf.Max(2, Mathf.RoundToInt(clip.height * reduccion));
            c.textura = new RenderTexture(ancho, alto, 0, RenderTextureFormat.ARGB32);
            c.imagen.texture = c.textura;
            c.ajuste.aspectRatio = clip.height > 0 ? clip.width / (float)clip.height : 16f / 9f;

            var go = new GameObject("Reproductor " + clip.name, typeof(VideoPlayer));
            go.transform.SetParent(_raizReproductores.transform, false);
            var vp = go.GetComponent<VideoPlayer>();
            vp.playOnAwake = false;
            vp.source = VideoSource.VideoClip;
            vp.clip = clip;
            vp.isLooping = true;
            vp.audioOutputMode = VideoAudioOutputMode.None;      
            vp.timeUpdateMode = VideoTimeUpdateMode.GameTime;      
            vp.renderMode = VideoRenderMode.RenderTexture;
            vp.targetTexture = c.textura;
            vp.aspectRatio = VideoAspectRatio.Stretch;           
            vp.skipOnDrop = true;
            vp.errorReceived += (origen, mensaje) =>
            {
                Debug.LogWarning("[Videos] No se pudo reproducir '" + clip.name + "': " + mensaje);
                c.aviso.text = "No se pudo reproducir este video.";
            };
            vp.prepareCompleted += origen => origen.Play();
            c.reproductor = vp;
            vp.Prepare();
        }

        public void Detener()
        {
            foreach (var c in _celdas)
            {
                if (c.reproductor != null)
                {
                    c.reproductor.Stop();
                    UnityEngine.Object.Destroy(c.reproductor.gameObject);
                    c.reproductor = null;
                }
                if (c.textura != null)
                {
                    c.imagen.texture = null;
                    c.textura.Release();
                    UnityEngine.Object.Destroy(c.textura);
                    c.textura = null;
                }
                c.contenedor.gameObject.SetActive(false);
            }
        }
    }
}
