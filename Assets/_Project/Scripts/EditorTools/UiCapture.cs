using System.IO;
using UnityEngine;
using UnityEngine.UI;

namespace FruitFactory.Editor
{
    /// <summary>
    /// Снимок кадра с интерфейсом в заданном разрешении (Play Mode): overlay-канвасы временно переводятся
    /// в режим камеры и поднимаются над миром. Нужен, когда Game view не рисуется (редактор без фокуса).
    /// </summary>
    internal static class UiCapture
    {
        public static void Capture(string path, int width, int height)
        {
            var camera = UnityEngine.Camera.main;
            var canvases = Object.FindObjectsByType<Canvas>();
            var rt = new RenderTexture(width, height, 24);
            camera.targetTexture = rt;
            camera.aspect = (float)width / height;
            foreach (var canvas in canvases)
            {
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = camera;
                canvas.planeDistance = 1f;
                canvas.sortingLayerName = "FX";
                canvas.sortingOrder += 1000;
                var scaler = canvas.GetComponent<CanvasScaler>();
                if (scaler != null)
                    scaler.matchWidthOrHeight = width < height ? 0f : 1f;
            }

            Canvas.ForceUpdateCanvases();
            camera.Render();
            RenderTexture.active = rt;
            var texture = new Texture2D(width, height, TextureFormat.RGB24, false);
            texture.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            texture.Apply();
            File.WriteAllBytes(path, texture.EncodeToPNG());

            RenderTexture.active = null;
            camera.targetTexture = null;
            camera.ResetAspect();
            foreach (var canvas in canvases)
            {
                canvas.sortingOrder -= 1000;
                canvas.sortingLayerName = "Default";
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            }

            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(texture);
        }
    }
}
