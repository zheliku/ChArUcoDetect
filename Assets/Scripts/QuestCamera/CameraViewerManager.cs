// Copyright (c) Meta Platforms, Inc. and affiliates.

using System;
using System.Collections;
using Meta.XR;
using Meta.XR.Samples;
using UnityEngine;
using UnityEngine.Assertions;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary>
/// Quest相机管理器（通用组件）
/// 功能：获取Quest相机图像 -> 通过UnityEvent发送给外部处理 -> 接收处理结果 -> 渲染到RawImage
/// </summary>
[MetaCodeSample("PassthroughCameraApiSamples-CameraViewer")]
public class CameraViewerManager : MonoBehaviour
{
#region 事件定义

    /// <summary>
    /// 相机帧数据事件
    /// 参数：原始相机纹理
    /// </summary>
    [Serializable]
    public class CameraFrameEvent : UnityEvent<Texture2D, Texture2D>
    { }

#endregion

#region 序列化字段

    [Header("Quest相机配置")]
    [SerializeField]
    [Tooltip("Quest相机访问组件")]
    private PassthroughCameraAccess _cameraAccess;

    [Header("UI组件")]
    [SerializeField]
    [Tooltip("调试信息文本")]
    private Text _debugText;

    [SerializeField]
    [Tooltip("显示处理结果的图像组件")]
    private RawImage _image;

    [Header("外部事件接口")]
    [SerializeField]
    [Tooltip("每帧发送相机原始纹理给外部处理器")]
    private CameraFrameEvent _onCameraFrameReady = new CameraFrameEvent();

    [Header("性能优化")]
    [SerializeField]
    [Tooltip("处理间隔帧数（1=每帧处理，2=每2帧处理）")]
    [Range(1, 10)]
    private int _processingFrameInterval = 1;

    [SerializeField]
    [Tooltip("是否显示性能统计")]
    private bool _showPerformanceStats = true;

    [SerializeField]
    [Tooltip("是否输出调试日志")]
    private bool _enableDebugLog = false;

#endregion

#region 私有字段

    // 相机纹理相关
    private Texture2D _cameraTexture;
    private Texture2D _outputTexture;
    private bool      _isInitialized            = false;
    private bool      _waitingForProcessedFrame = false;

    // 性能统计
    private int   _frameCount          = 0;
    private float _processingTime      = 0f;
    private float _avgProcessingTime   = 0f;
    private int   _processedFrameCount = 0;

#endregion

#region Unity生命周期

    private IEnumerator Start()
    {
        // 验证组件引用
        if (!ValidateComponents())
        {
            yield break;
        }

        // 获取支持的分辨率
        var supportedResolutions = PassthroughCameraAccess.GetSupportedResolutions(
            PassthroughCameraAccess.CameraPositionType.Left
        );
        Assert.IsNotNull(supportedResolutions, nameof(supportedResolutions));
        Debug.Log($"[CameraViewer] 支持的分辨率: {string.Join(", ", supportedResolutions)}");

        // 等待相机准备就绪
        while (!_cameraAccess.IsPlaying)
        {
            yield return null;
        }

        // 获取相机纹理
        _cameraTexture = _cameraAccess.GetTexture() as Texture2D;
        if (_cameraTexture == null)
        {
            Debug.LogError("[CameraViewer] 无法获取相机纹理");
            yield break;
        }

        Debug.Log($"[CameraViewer] 相机纹理尺寸: {_cameraTexture.width}x{_cameraTexture.height}");
        Debug.Log($"[CameraViewer] Quest相机管理器初始化完成，等待外部处理器连接");

        _outputTexture = new Texture2D(_cameraTexture.width, _cameraTexture.height);
        _image.texture = _outputTexture;

        _isInitialized = true;
    }

    private void Update()
    {
        // 更新权限状态
        UpdatePermissionStatus();

        // 处理相机帧
        if (_isInitialized && !_waitingForProcessedFrame)
        {
            // 帧率控制
            if (_frameCount % _processingFrameInterval == 0)
            {
                SendFrameToExternalProcessor();
            }
            _frameCount++;
        }
    }

    private void OnDestroy()
    {
        Cleanup();
    }

#endregion

#region 初始化方法

    /// <summary>
    /// 验证必要的组件引用
    /// </summary>
    private bool ValidateComponents()
    {
        if (_cameraAccess == null)
        {
            Debug.LogError("[CameraViewer] PassthroughCameraAccess未分配");
            return false;
        }

        if (_image == null)
        {
            Debug.LogError("[CameraViewer] RawImage未分配");
            return false;
        }

        if (_onCameraFrameReady.GetPersistentEventCount() == 0)
        {
            Debug.LogWarning("[CameraViewer] OnCameraFrameReady事件未绑定任何监听器，相机帧将不会被处理");
        }

        return true;
    }

#endregion

#region 帧处理方法

    /// <summary>
    /// 发送相机帧给外部处理器
    /// </summary>
    private void SendFrameToExternalProcessor()
    {
        if (_cameraTexture == null)
        {
            return;
        }

        // 标记正在等待处理结果
        _waitingForProcessedFrame = true;
        _processingTime           = Time.realtimeSinceStartup;

        try
        {
            // 触发事件，发送原始相机纹理给外部处理器
            _onCameraFrameReady.Invoke(_cameraTexture, _outputTexture);

            if (_enableDebugLog)
            {
                Debug.Log($"[CameraViewer] 已发送帧 #{_frameCount} 给外部处理器 (纹理尺寸: {_cameraTexture.width}x{_cameraTexture.height})");
            }
        } catch (Exception e)
        {
            Debug.LogError($"[CameraViewer] 发送帧数据时出错: {e.Message}\n{e.StackTrace}");
            _waitingForProcessedFrame = false;
        }
    }

    /// <summary>
    /// 更新权限状态显示
    /// </summary>
    private void UpdatePermissionStatus()
    {
        if (_debugText != null)
        {
            bool hasPermission = OVRPermissionsRequester.IsPermissionGranted(
                OVRPermissionsRequester.Permission.PassthroughCameraAccess
            );

            string status   = hasPermission ? "已授权" : "未授权";
            string perfInfo = "";

            if (_showPerformanceStats && _isInitialized)
            {
                perfInfo = $" | 处理: {_avgProcessingTime:F1}ms | 帧数: {_processedFrameCount}";
            }

            _debugText.text = $"相机权限: {status}{perfInfo}";
        }
    }

#endregion

#region 资源管理

    /// <summary>
    /// 清理所有资源
    /// </summary>
    private void Cleanup()
    {
        // 移除所有事件监听器
        _onCameraFrameReady.RemoveAllListeners();

        _isInitialized = false;
        Debug.Log("[CameraViewer] 资源已清理");
    }

#endregion
}