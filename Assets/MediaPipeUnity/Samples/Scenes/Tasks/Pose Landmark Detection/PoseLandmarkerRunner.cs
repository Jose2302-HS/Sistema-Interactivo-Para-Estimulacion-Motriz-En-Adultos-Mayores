// Copyright (c) 2023 homuler
//
// Use of this source code is governed by an MIT-style
// license that can be found in the LICENSE file or at
// https://opensource.org/licenses/MIT.

using System.Collections;
using UnityEngine;

using Mediapipe.Tasks.Vision.PoseLandmarker;
using UnityEngine.Rendering;
using EstimulacionMotriz.Captura; // [PROYECTO]

namespace Mediapipe.Unity.Sample.PoseLandmarkDetection
{
  public class PoseLandmarkerRunner : VisionTaskApiRunner<PoseLandmarker>
  {
    [SerializeField] private PoseLandmarkerResultAnnotationController _poseLandmarkerResultAnnotationController;

    private Experimental.TextureFramePool _textureFramePool;

    public readonly PoseLandmarkDetectionConfig config = new PoseLandmarkDetectionConfig();

    public override void Stop()
    {
      base.Stop();
      _textureFramePool?.Dispose();
      _textureFramePool = null;
    }

    protected override IEnumerator Run()
    {
      Debug.Log($"Delegate = {config.Delegate}");
      Debug.Log($"Model = {config.ModelName}");
      Debug.Log($"Running Mode = {config.RunningMode}");
      Debug.Log($"NumPoses = {config.NumPoses}");
      Debug.Log($"MinPoseDetectionConfidence = {config.MinPoseDetectionConfidence}");
      Debug.Log($"MinPosePresenceConfidence = {config.MinPosePresenceConfidence}");
      Debug.Log($"MinTrackingConfidence = {config.MinTrackingConfidence}");
      Debug.Log($"OutputSegmentationMasks = {config.OutputSegmentationMasks}");

      yield return AssetLoader.PrepareAssetAsync(config.ModelPath);

      var options = config.GetPoseLandmarkerOptions(config.RunningMode == Tasks.Vision.Core.RunningMode.LIVE_STREAM ? OnPoseLandmarkDetectionOutput : null);
      taskApi = PoseLandmarker.CreateFromOptions(options);
      var imageSource = ImageSourceProvider.ImageSource;

      yield return imageSource.Play();

      if (!imageSource.isPrepared)
      {
        Logger.LogError(TAG, "Failed to start ImageSource, exiting...");
        yield break;
      }

      // Use RGBA32 as the input format.
      // TODO: When using GpuBuffer, MediaPipe assumes that the input format is BGRA, so maybe the following code needs to be fixed.
      _textureFramePool = new Experimental.TextureFramePool(imageSource.textureWidth, imageSource.textureHeight, TextureFormat.RGBA32, 10);
      PoseBridge.EstablecerRelacionAspecto(imageSource.textureWidth, imageSource.textureHeight); // [PROYECTO]

      // NOTE: The screen will be resized later, keeping the aspect ratio.
      screen.Initialize(imageSource);

      SetupAnnotationController(_poseLandmarkerResultAnnotationController, imageSource);
      _poseLandmarkerResultAnnotationController.InitScreen(imageSource.textureWidth, imageSource.textureHeight);

      var transformationOptions = imageSource.GetTransformationOptions();
      var flipHorizontally = transformationOptions.flipHorizontally;
      var flipVertically = transformationOptions.flipVertically;
      var imageProcessingOptions = new Tasks.Vision.Core.ImageProcessingOptions(rotationDegrees: (int)transformationOptions.rotationAngle);

      AsyncGPUReadbackRequest req = default;
      var waitUntilReqDone = new WaitUntil(() => req.done);
      var result = PoseLandmarkerResult.Alloc(options.numPoses, options.outputSegmentationMasks);

      while (true)
      {
        if (isPaused)
        {
          yield return new WaitWhile(() => isPaused);
        }

        if (!_textureFramePool.TryGetTextureFrame(out var textureFrame))
        {
          yield return new WaitForEndOfFrame();
          continue;
        }

        // Copy current image to TextureFrame
        req = textureFrame.ReadTextureAsync(imageSource.GetCurrentTexture(), flipHorizontally, flipVertically);
        yield return waitUntilReqDone;

        if (req.hasError)
        {
          Debug.LogError($"Failed to read texture from the image source, exiting...");
          break;
        }

        var image = textureFrame.BuildCPUImage();
        switch (taskApi.runningMode)
        {
          case Tasks.Vision.Core.RunningMode.IMAGE:
            if (taskApi.TryDetect(image, imageProcessingOptions, ref result))
            {
              _poseLandmarkerResultAnnotationController.DrawNow(result);
              PublicarEnProyecto(result); // [PROYECTO]
            }
            else
            {
              _poseLandmarkerResultAnnotationController.DrawNow(default);
              PoseBridge.PublicarSinCuerpo(); // [PROYECTO]
            }
            break;
          case Tasks.Vision.Core.RunningMode.VIDEO:
            if (taskApi.TryDetectForVideo(image, GetCurrentTimestampMillisec(), imageProcessingOptions, ref result))
            {
              _poseLandmarkerResultAnnotationController.DrawNow(result);
              PublicarEnProyecto(result); // [PROYECTO]
            }
            else
            {
              _poseLandmarkerResultAnnotationController.DrawNow(default);
              PoseBridge.PublicarSinCuerpo(); // [PROYECTO]
            }
            break;
          case Tasks.Vision.Core.RunningMode.LIVE_STREAM:
            taskApi.DetectAsync(image, GetCurrentTimestampMillisec(), imageProcessingOptions);
            break;
        }

        textureFrame.Release();
      }
    }

    private void OnPoseLandmarkDetectionOutput(PoseLandmarkerResult result, Image image, long timestamp)
    {
      _poseLandmarkerResultAnnotationController.DrawLater(result);
      PublicarEnProyecto(result); // [PROYECTO] puede ejecutarse fuera del hilo principal
    }

    // [PROYECTO] Copia hombros y muñecas a PoseBridge usando solo números (sin tipos del plugin).
    // En modo LIVE_STREAM este método corre en un hilo del plugin: no llamar APIs de Unity aquí.
    private static void PublicarEnProyecto(PoseLandmarkerResult result)
    {
      if (result.poseLandmarks == null || result.poseLandmarks.Count == 0)
      {
        PoseBridge.PublicarSinCuerpo();
        return;
      }

      // Si el compilador marca error en ".landmarks": abre PoseLandmarkerResult.cs, clic derecho
      // sobre NormalizedLandmarks > Ir a definición (F12) y revisa el nombre real del campo.
      var lm = result.poseLandmarks[0].landmarks;
      if (lm == null || lm.Count < 17)
      {
        PoseBridge.PublicarSinCuerpo();
        return;
      }

      var hI = lm[11]; // hombro izquierdo
      var hD = lm[12]; // hombro derecho
      var mI = lm[15]; // muñeca izquierda
      var mD = lm[16]; // muñeca derecha

      PoseBridge.Publicar(
        hI.x, hI.y, Visibilidad(hI.visibility),
        hD.x, hD.y, Visibilidad(hD.visibility),
        mI.x, mI.y, Visibilidad(mI.visibility),
        mD.x, mD.y, Visibilidad(mD.visibility));
    }

    // Acepta float o float? (según cómo defina el plugin el campo "visibility").
    private static float Visibilidad(float? v) => v ?? 1f;
  }
}
