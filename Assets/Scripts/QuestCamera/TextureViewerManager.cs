// Copyright (c) Meta Platforms, Inc. and affiliates.

using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class TextureViewerManager : MonoBehaviour
{
    [Header("纹理输入")]
    [SerializeField]
    private TextureSource _textureSource;

    [Header("处理器")]
    [SerializeField]
    private TextureProcessor _processor;
    
    [Header("UI组件")]
    [SerializeField]
    [Tooltip("调试信息文本")]
    private Text _debugText;

    [SerializeField]
    [Tooltip("显示处理结果的图像组件")]
    private RawImage _image;

    [Header("性能优化")]
    [SerializeField]
    [Tooltip("处理间隔帧数（1=每帧处理，2=每2帧处理）")]
    [Range(1, 10)]
    private int _processingFrameInterval = 1;

    [SerializeField]
    [Range(0, 10)]
    [Tooltip("纹理源更新间隔（0=不更新源，1=每帧更新源，2=每2帧）")]
    private int _sourceUpdateInterval = 0;

    [SerializeField]
    [Tooltip("是否显示性能统计")]
    private bool _showPerformanceStats = true;

    [SerializeField]
    [Tooltip("是否输出调试日志")]
    private bool _enableDebugLog = false;

    // 相机纹理相关
    private Texture2D _sourceTexture;
    private Texture2D _outputTexture;
    private bool      _waitingForProcessedFrame = false;

    // 性能统计
    private int   _frameCount          = 0;
    private float _processingTime      = 0f;
    private float _avgProcessingTime   = 0f;
    private int   _processedFrameCount = 0;

    private IEnumerator Start()
    {
        // 等待相机准备就绪
        while (!_textureSource.IsReady())
        {
            yield return null;
        }

        // 获取相机纹理
        _sourceTexture = _textureSource.GetTexture() as Texture2D;
        if (_sourceTexture == null)
        {
            Debug.LogError("[TextureViewer] 无法获取纹理");
            yield break;
        }

        Debug.Log($"[TextureViewer] 纹理尺寸: {_sourceTexture.width}x{_sourceTexture.height}");

        _outputTexture = new Texture2D(_sourceTexture.width, _sourceTexture.height);
        _image.texture = _outputTexture;

    }

    private void Update()
    {
        if (_sourceUpdateInterval > 0 && _frameCount % _sourceUpdateInterval == 0)
        {
            _sourceTexture = _textureSource.GetTexture() as Texture2D;
        }
        
        // 处理相机帧（帧率控制）
        if (_frameCount % _processingFrameInterval == 0)
        {
            _processingTime = Time.realtimeSinceStartup;
            
            // 处理纹理
            if (_processor)
            {
                _processor.Process(_sourceTexture, _outputTexture);
            }
            else
            {
                // 直接复制纹理（无处理器时）
                _outputTexture.SetPixels(_sourceTexture.GetPixels());
                _outputTexture.Apply();
            }
            
            // 计算性能统计
            float elapsed = (Time.realtimeSinceStartup - _processingTime) * 1000f;
            _avgProcessingTime = (_avgProcessingTime * _processedFrameCount + elapsed) / (_processedFrameCount + 1);
            _processedFrameCount++;
            
            if (_enableDebugLog && _frameCount % 60 == 0)
            {
                Debug.Log($"[TextureViewer] 处理帧 #{_frameCount}, 耗时: {elapsed:F2}ms, 平均: {_avgProcessingTime:F2}ms");
            }
        }
        
        _frameCount++;
        
        // 更新调试信息
        UpdateDebugText();
    }

    private void OnDestroy()
    {
        
    }

    /// <summary>
    /// 更新调试文本信息
    /// </summary>
    private void UpdateDebugText()
    {
        if (_debugText != null && _showPerformanceStats)
        {
            _debugText.text = $"FPS: {1f / Time.deltaTime:F1} | 处理: {_avgProcessingTime:F1}ms | 帧: {_processedFrameCount}";
        }
    }
}