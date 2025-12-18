// Copyright (c) Meta Platforms, Inc. and affiliates.

using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class TextureViewerManager : MonoBehaviour
{
    [Header("纹理输入")]
    [SerializeField]
    private TextureProvider _textureProvider;

    [Header("处理器")]
    [SerializeField]
    private TextureProcessor _processor;

    [Header("UI组件")]
    [SerializeField]
    [Tooltip("调试信息文本")]
    private Text _debugText;

    [SerializeField]
    [Tooltip("显示处理结果的图像组件")]
    private RawImage _rawImage;

    [Header("性能优化")]
    [SerializeField]
    [Tooltip("处理间隔帧数（1=每帧处理，2=每2帧处理）")]
    [Range(1, 10)]
    private int _processingFrameInterval = 1;

    [SerializeField]
    [Range(0, 10)]
    [Tooltip("纹理源更新间隔（0=不更新源，1=每帧更新源，2=每2帧）")]
    private int _sourceUpdateInterval = 1; // 修改为1，每帧更新源纹理
    
    [SerializeField]
    [Tooltip("是否显示FPS统计信息")]
    private bool _showDebugInfo = true;

    // 相机纹理相关
    private Texture _sourceTexture;
    private Texture _outputTexture;

    // 性能统计
    private int   _frameCount          = 0;
    private float _lastFpsUpdateTime   = 0f;
    private int   _fpsFrameCount       = 0;
    private float _currentFps          = 0f;
    private float _avgProcessingTime   = 0f;
    private int   _processedFrameCount = 0;
    private const float FPS_UPDATE_INTERVAL = 0.5f; // 每0.5秒更新一次FPS

    public TextureProcessor Processor
    {
        get => _processor;
    }

    public TextureProvider TextureProvider
    {
        get => _textureProvider;
    }

    public RawImage RawImage
    {
        get => _rawImage;
    }

    private IEnumerator Start()
    {
        yield return new WaitUntil(() => _textureProvider.IsInitialized);

        yield return new WaitUntil(() => _processor.IsInitialized);

        print("typeof Texture in Quest3: " + _textureProvider.GetTexture().GetType());

        // 等待相机准备就绪
        // while (!_textureProvider.IsReady())
        // {
        //     yield return null;
        // }
        //
        // // 获取相机纹理
        _sourceTexture = _textureProvider.GetTexture();
        if (_sourceTexture == null)
        {
            Debug.LogError("[TextureViewer] 无法获取纹理");
        }

        Debug.Log($"[TextureViewer] 纹理尺寸: {_sourceTexture.width}x{_sourceTexture.height}");
        
        // 统一设置为 Texture2D
        _outputTexture = new Texture2D(_sourceTexture.width, _sourceTexture.height, TextureFormat.RGBA32, false);
        _rawImage.texture = _outputTexture;
    }

    private void Update()
    {
        // 更新源纹理
        if (_sourceUpdateInterval > 0 && _frameCount % _sourceUpdateInterval == 0)
        {
            _sourceTexture = TextureProvider.GetTexture();
        }

        // 处理相机帧（帧率控制）
        if (_frameCount % _processingFrameInterval == 0)
        {
            float startTime = Time.realtimeSinceStartup;

            // 处理纹理
            if (_processor)
            {
                _processor.Process(_sourceTexture, _outputTexture);
            }

            // 计算性能统计
            float elapsed = (Time.realtimeSinceStartup - startTime) * 1000f;
            _avgProcessingTime = (_avgProcessingTime * _processedFrameCount + elapsed) / (_processedFrameCount + 1);
            _processedFrameCount++;
        }

        _frameCount++;
        
        // 更新FPS统计
        if (_showDebugInfo)
        {
            _fpsFrameCount++;
            if (Time.realtimeSinceStartup - _lastFpsUpdateTime >= FPS_UPDATE_INTERVAL)
            {
                _currentFps = _fpsFrameCount / (Time.realtimeSinceStartup - _lastFpsUpdateTime);
                _fpsFrameCount = 0;
                _lastFpsUpdateTime = Time.realtimeSinceStartup;
                
                // 更新调试信息
                if (_debugText != null)
                {
                    _debugText.text = $"Texture: {_outputTexture.width}x{_outputTexture.height} | Process: {_avgProcessingTime:F1}ms | FPS: {_currentFps:F1}";
                }
            }
        }
    }
}