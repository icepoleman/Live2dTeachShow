using System;
using System.IO;
using System.Collections;
using Live2D.Cubism.Framework.Json;
using Live2D.Cubism.Framework.Motion;
using Live2D.Cubism.Core;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Animations;
using UnityEngine.InputSystem;
using UnityEngine.Networking;

/// <summary>
/// Initialize model.
/// </summary>
public class InitModel : MonoBehaviour
{

    // Keep references so we can play motions later
    private CubismModel _model;
    private Animator _animator;

    private Animation _legacyAnimation; 

    void Start()
    {
        // Load model (example path). Adjust as needed or expose a field.
        var path = Application.streamingAssetsPath + "/runtime/mark_free_t04.model3.json";
        var model3Json = CubismModel3Json.LoadAtPath(path, BuiltinLoadAssetAtPath);

        _model = model3Json.ToModel();

        if (_model != null)
        {
            // Ensure Animator exists on model root for Playables output
            var root = _model.gameObject;
            _animator = root.GetComponent<Animator>();
            if (_animator == null)
            {
                //_animator = root.AddComponent<Animator>();

            }
                _legacyAnimation = root.AddComponent<Animation>();
            // Prevent culling from pausing animation in builds
            _animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        }
    }

    public IEnumerator LoadAndPlay()
    {
        // 1) 從 StreamingAssets 取文字（UnityWebRequest 可同時支援 Windows/macOS/Android/iOS）
        var path = Application.streamingAssetsPath + "/runtime/motion/mark_m06.motion3.json";
        using var req = UnityWebRequest.Get(path);
        yield return req.SendWebRequest();
        if (req.result != UnityWebRequest.Result.Success)
        {
            Debug.LogError($"讀取 motion3.json 失敗: {req.error}\n{path}");
            yield break;
        }

        // 2) 解析成 CubismMotion3Json 然後轉成 AnimationClip
        var jsonText = req.downloadHandler.text;
        var motion3 = CubismMotion3Json.LoadFrom(jsonText);            // 正確的載入方式
        var clip    = motion3.ToAnimationClip();                       // 產生 AnimationClip（Unity 工作流）
        clip.name   = Path.GetFileNameWithoutExtension(path);

        // 3) 在 Build 中動態產生的 Clip 會是 Legacy，Animator/Playable 播不動 -> 用 Animation 播放
        //    （這點是官方論壇的已知限制/建議解法）
        clip.legacy = true;
        if (_legacyAnimation.GetClip(clip.name) == null)
            _legacyAnimation.AddClip(clip, clip.name);

        _legacyAnimation.Play(clip.name);
    }

    /// <summary>
    /// Load asset.
    /// </summary>
    /// <param name="assetType">Asset type.</param>
    /// <param name="absolutePath">Path to asset.</param>
    /// <returns>The asset on succes; <see langword="null"> otherwise.</returns>
    public static object BuiltinLoadAssetAtPath(Type assetType, string absolutePath)
    {
        if (assetType == typeof(byte[]))
        {
            return File.ReadAllBytes(absolutePath);
        }
        else if (assetType == typeof(string))
        {
            return File.ReadAllText(absolutePath);
        }
        else if (assetType == typeof(Texture2D))
        {
            var texture = new Texture2D(1, 1);
            texture.LoadImage(File.ReadAllBytes(absolutePath));

            return texture;
        }

        throw new NotSupportedException();
    }

    void Update()
    {
        //按下空白键
        if (Keyboard.current.spaceKey.wasPressedThisFrame)
        {
            //播放待机动作
            //PlayMotion("mark_m01");
            StartCoroutine(LoadAndPlay());
        }
    }
}