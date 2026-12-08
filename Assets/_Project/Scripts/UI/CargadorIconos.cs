using System;
using System.Collections.Generic;
using UnityEngine;

namespace EstimulacionMotriz.UI
{
    public static class CargadorIconos
    {
        const string Carpeta = "Iconos/";

        static readonly Dictionary<string, Sprite> _sprites = new Dictionary<string, Sprite>();
        static readonly Dictionary<string, Texture2D> _texturas = new Dictionary<string, Texture2D>();
        static readonly Dictionary<string, Sprite> _opcionales = new Dictionary<string, Sprite>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ReiniciarEstado()
        {
            _sprites.Clear();
            _texturas.Clear();
            _opcionales.Clear();
        }

        public static Sprite ObtenerSprite(string nombre, string base64Respaldo)
        {
            Sprite resultado;
            if (_sprites.TryGetValue(nombre, out resultado) && resultado != null) return resultado;

            resultado = BuscarPropio(nombre);
            if (resultado != null)
            {
                Debug.Log("[Iconos] '" + nombre + "': se usa tu PNG (Resources/" + Carpeta + nombre + ").");
            }
            else
            {
                Debug.Log("[Iconos] '" + nombre + "': se usa el icono incrustado (no se encontró Resources/" + Carpeta + nombre + ").");
                var textura = DecodificarRespaldo(nombre, base64Respaldo);
                resultado = textura == null ? null : CrearSprite(textura);
            }
            _sprites[nombre] = resultado;
            return resultado;
        }

        public static Sprite ObtenerSpriteOpcional(string nombre)
        {
            Sprite resultado;
            if (_opcionales.TryGetValue(nombre, out resultado)) return resultado;

            resultado = BuscarPropio(nombre);
            if (resultado != null)
                Debug.Log("[Iconos] '" + nombre + "': se usa tu PNG (Resources/" + Carpeta + nombre + ").");
            _opcionales[nombre] = resultado;
            return resultado;
        }

        public static Texture2D ObtenerTextura(string nombre, string base64Respaldo)
        {
            Texture2D resultado;
            if (_texturas.TryGetValue(nombre, out resultado) && resultado != null) return resultado;

            var propio = BuscarPropio(nombre);
            if (propio != null)
            {
                Debug.Log("[Iconos] '" + nombre + "': se usa tu PNG (Resources/" + Carpeta + nombre + ").");
                resultado = propio.texture;
            }
            else
            {
                Debug.Log("[Iconos] '" + nombre + "': se usa el icono incrustado (no se encontró Resources/" + Carpeta + nombre + ").");
                resultado = DecodificarRespaldo(nombre, base64Respaldo);
            }
            _texturas[nombre] = resultado;
            return resultado;
        }

        static Sprite BuscarPropio(string nombre)
        {
            var sprite = Resources.Load<Sprite>(Carpeta + nombre);
            if (sprite != null) return sprite;

            var textura = Resources.Load<Texture2D>(Carpeta + nombre);
            if (textura != null) return CrearSprite(textura);

            return null;
        }

        static Sprite CrearSprite(Texture2D textura)
        {
            return Sprite.Create(textura, new Rect(0, 0, textura.width, textura.height), new Vector2(0.5f, 0.5f), 100f);
        }

        static Texture2D DecodificarRespaldo(string nombre, string base64)
        {
            var textura = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                if (!textura.LoadImage(Convert.FromBase64String(base64)))
                {
                    Debug.LogError("[Iconos] No se pudo decodificar el icono incrustado '" + nombre + "'.");
                    return null;
                }
            }
            catch (FormatException e)
            {
                Debug.LogError("[Iconos] El texto Base64 del icono '" + nombre + "' no es válido: " + e.Message);
                return null;
            }
            textura.wrapMode = TextureWrapMode.Clamp;
            textura.filterMode = FilterMode.Bilinear;
            return textura;
        }
    }
}
