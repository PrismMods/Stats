using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace Stats.UI
{
    /// <summary>Takes what is on the screen at the end of this frame as a small picture, without making the game wait for it. A camera that films the player (CamDisplay's, also in Quartz) is not in it.</summary>
    internal sealed class Frame : MonoBehaviour
    {
        private const int High = 720;
        private Action<byte[], int, int> _take;
        private readonly List<CanvasRenderer> _cameras = new List<CanvasRenderer>();

        /// <summary>take: gets its colours, four bytes each, from the bottom row up, and its size; not called when it can't be had.</summary>
        internal static void Take(Action<byte[], int, int> take)
        {
            if (SystemInfo.supportsAsyncGPUReadback && Screen.height > 0) new GameObject("Stats frame").AddComponent<Frame>()._take = take;
        }

        // Just before it is drawn: Quartz turns its picture on again in every LateUpdate. So a camera is off the screen for this one frame.
        private void HideCameras()
        {
            foreach (RawImage image in FindObjectsByType<RawImage>(FindObjectsSortMode.None))
                if (image.texture is WebCamTexture && !image.canvasRenderer.cull) { image.canvasRenderer.cull = true; _cameras.Add(image.canvasRenderer); }
        }

        private void ShowCameras()
        {
            Canvas.willRenderCanvases -= HideCameras;
            foreach (CanvasRenderer camera in _cameras) if (camera != null) camera.cull = false;
            _cameras.Clear();
        }

        private void OnDestroy() => ShowCameras();

        private IEnumerator Start()
        {
            Canvas.willRenderCanvases += HideCameras;
            yield return new WaitForEndOfFrame();
            RenderTexture screen = RenderTexture.GetTemporary(Screen.width, Screen.height, 0), small = RenderTexture.GetTemporary(Mathf.Max(1, High * Screen.width / Screen.height), High, 0);
            try
            {
                ScreenCapture.CaptureScreenshotIntoRenderTexture(screen);
                ShowCameras();
                // It comes upside down where pictures begin at the top.
                bool turned = SystemInfo.graphicsUVStartsAtTop;
                Graphics.Blit(screen, small, new Vector2(1f, turned ? -1f : 1f), new Vector2(0f, turned ? 1f : 0f));
                AsyncGPUReadbackRequest read = AsyncGPUReadback.Request(small, 0, TextureFormat.RGBA32);
                while (!read.done) yield return null;
                if (!read.hasError) _take(read.GetData<byte>().ToArray(), small.width, small.height);
            }
            finally
            {
                RenderTexture.ReleaseTemporary(screen);
                RenderTexture.ReleaseTemporary(small);
                Destroy(gameObject);
            }
        }

        /// <summary>As a file. For any thread.</summary>
        internal static byte[] Jpg(byte[] pixels, int wide, int high) => ImageConversion.EncodeArrayToJPG(pixels, GraphicsFormat.R8G8B8A8_SRGB, (uint)wide, (uint)high, 0, 85);
    }
}
