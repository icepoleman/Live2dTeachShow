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
using Live2D.Cubism.Framework.LookAt;
using Unity.VisualScripting;
using Live2D.Cubism.Framework;

/// <summary>
/// Initialize model.
/// </summary>
public class InitModel : MonoBehaviour
{
    public UnityEngine.Object lookAtObject;
    private string modelPath = Application.streamingAssetsPath + "/miku/runtime/miku.model3.json";
    private string idleMotion = Application.streamingAssetsPath + "/miku/runtime/motions/miku_idle.motion3.json";
    private string[] motions = {
        Application.streamingAssetsPath + "/miku/runtime/motions/miku_01.motion3.json",
        Application.streamingAssetsPath + "/miku/runtime/motions/miku_02.motion3.json",
        Application.streamingAssetsPath + "/miku/runtime/motions/miku_03.motion3.json",
        Application.streamingAssetsPath + "/miku/runtime/motions/miku_04.motion3.json",
        Application.streamingAssetsPath + "/miku/runtime/motions/miku_05.motion3.json",
        Application.streamingAssetsPath + "/miku/runtime/motions/miku_06.motion3.json",
        Application.streamingAssetsPath + "/miku/runtime/motions/miku_07.motion3.json",
    };

    // Keep references so we can play motions later
    private CubismModel _model;

    private Animation _legacyAnimation;

    void Start()
    {
        // Load model (example path). Adjust as needed or expose a field.
        var model3Json = CubismModel3Json.LoadAtPath(modelPath, BuiltinLoadAssetAtPath);

        _model = model3Json.ToModel();

        if (_model != null)
            _legacyAnimation = _model.gameObject.AddComponent<Animation>();
        else
            Debug.LogError("Failed to load model.");

        InitLookAtData();
    }
    //live2D 眼球追蹤 
    private void InitLookAtData()
    {
        if (_model == null) return;

        CubismLookController cubismLookCtr = _model.AddComponent<CubismLookController>();
        cubismLookCtr.Target = lookAtObject;
        cubismLookCtr.Damping = 0.15f;
        cubismLookCtr.BlendMode = CubismParameterBlendMode.Override;

        // 需要支援 LookAt 的參數 ID
        string[] lookIds = { "PARAM_ANGLE_X", "PARAM_ANGLE_Y", "PARAM_EYE_BALL_X", "PARAM_EYE_BALL_Y" };

        foreach (var id in lookIds)
        {
            var parameter = _model.Parameters.FindById(id);
            if (parameter != null)
            {
                CubismLookParameter lookdata = parameter.gameObject.AddComponent<CubismLookParameter>();
                switch (id)
                {
                    case "PARAM_ANGLE_X":
                        lookdata.Axis = CubismLookAxis.X;
                        lookdata.Factor = 30.0f;
                        break;
                    case "PARAM_ANGLE_Y":
                        lookdata.Axis = CubismLookAxis.Y;
                        lookdata.Factor = 30.0f;
                        break;
                    case "PARAM_EYE_BALL_X":
                        lookdata.Axis = CubismLookAxis.X;
                        lookdata.Factor = 1.0f;
                        break;
                    case "PARAM_EYE_BALL_Y":
                        lookdata.Axis = CubismLookAxis.Y;
                        lookdata.Factor = 1.0f;
                        break;

                }
            }
            else
            {
                Debug.LogWarning($"找不到參數: {id}");
            }
        }
    }
    //載入動畫並撥放
    private IEnumerator LoadAndPlay(string relativePath, bool loop)
    {
        Debug.Log("Loading motion: " + relativePath);
        string path = Path.Combine(Application.streamingAssetsPath, relativePath);
        using var req = UnityWebRequest.Get(path);
        yield return req.SendWebRequest();
        if (req.result != UnityWebRequest.Result.Success)
        {
            Debug.LogError("讀取失敗: " + req.error);
            yield break;
        }

        var motion3 = CubismMotion3Json.LoadFrom(req.downloadHandler.text);
        var clip = motion3.ToAnimationClip();
        clip.legacy = true; // Build 一定要 legacy
        clip.name = Path.GetFileNameWithoutExtension(relativePath);

        if (_legacyAnimation.GetClip(clip.name) == null)
            _legacyAnimation.AddClip(clip, clip.name);

        _legacyAnimation.wrapMode = loop ? WrapMode.Loop : WrapMode.Once;
        _legacyAnimation.Play(clip.name);
    }

    //載入live2d模型轉換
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

    public void PlayMotion(string relativePath, bool loop = false)
    {
        StartCoroutine(PlayAndReturnIdle(relativePath, loop));
    }

    private IEnumerator PlayAndReturnIdle(string relativePath, bool loop)
    {
        // 播動作
        yield return LoadAndPlay(relativePath, loop);

        // 等到 Clip 播放結束
        var clipName = Path.GetFileNameWithoutExtension(relativePath);
        var state = _legacyAnimation[clipName];
        while (state != null && state.enabled && state.time < state.length)
        {
            yield return null;
        }

        // 回到 idle
        yield return LoadAndPlay(idleMotion, true);
    }
    int testLoopNum = 0;
    void Update()
    {
        //按下空白键
        if (Keyboard.current.spaceKey.wasPressedThisFrame)
        {
            //播放待机动作
            //PlayMotion("mark_m01");
            PlayMotion(motions[testLoopNum], false);
            testLoopNum++;
            if (testLoopNum >= motions.Length)
                testLoopNum = 0;
        }
    }
}