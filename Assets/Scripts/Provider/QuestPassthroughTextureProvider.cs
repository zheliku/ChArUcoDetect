using System.Collections;
using Meta.XR; // 假设这是 Meta SDK 的命名空间
using UnityEngine;
using UnityEngine.Rendering; // 引入 AsyncGPUReadback
using UnityEngine.Assertions;

public class QuestPassthroughTextureProvider : TextureProvider
{
    [SerializeField]
    private PassthroughCameraAccess _cameraAccess;

    // 用于给外部 (OpenCV) 使用的 CPU 纹理
    private Texture2D _latestCpuTexture;
    
    // 标记是否正在读取中，防止堆积请求
    private bool _isReading = false;
    
    // 性能优化：双缓冲避免等待
    private Texture2D _backBuffer;
    private bool _hasNewFrame = false;

    private IEnumerator Start()
    {
        // 1. 等待相机就绪
        while (_cameraAccess == null || !_cameraAccess.IsPlaying)
        {
            yield return null;
        }

        var rt = _cameraAccess.GetTexture() as RenderTexture;
        if (rt == null)
        {
            Debug.LogError("无法获取 Passthrough RenderTexture");
            yield break;
        }

        Debug.Log($"Passthrough Texture Size: {rt.width} x {rt.height}, Format: {rt.graphicsFormat}");

        // 2. 初始化双缓冲纹理 (RGBA32 通常比 RGB24 快，因为内存对齐)
        _latestCpuTexture = new Texture2D(rt.width, rt.height, TextureFormat.RGBA32, false);
        _backBuffer = new Texture2D(rt.width, rt.height, TextureFormat.RGBA32, false);
        
        IsInitialized = true;
    }

    void Update()
    {
        if (!IsInitialized || _isReading) return;

        var sourceRt = _cameraAccess.GetTexture() as RenderTexture;
        if (sourceRt == null) return;

        // 3. 发起异步回读请求
        _isReading = true;
        AsyncGPUReadback.Request(sourceRt, 0, TextureFormat.RGBA32, OnGpuReadbackComplete);
    }

    // 4. 回调：数据从 GPU 到达 CPU
    void OnGpuReadbackComplete(AsyncGPUReadbackRequest request)
    {
        _isReading = false; // 解锁

        if (request.hasError)
        {
            Debug.LogWarning("GPU Readback error.");
            return;
        }

        // 使用后台缓冲区接收数据
        _backBuffer.LoadRawTextureData(request.GetData<byte>());
        _backBuffer.Apply(false); // false = 不生成mipmap，节省时间
        
        // 交换缓冲区
        var temp = _latestCpuTexture;
        _latestCpuTexture = _backBuffer;
        _backBuffer = temp;
        
        _hasNewFrame = true;
    }

    // 外部调用此方法获取用于 OpenCV 的纹理
    public override Texture GetTexture()
    {
        // 直接返回已经在 Update 中准备好的纹理，耗时为 0
        return _latestCpuTexture;
    }
    
    public override bool IsReady()
    {
        return IsInitialized && _latestCpuTexture && _hasNewFrame;
    }
    
    private void OnDestroy()
    {
        // 释放纹理资源
        if (_latestCpuTexture != null)
        {
            Destroy(_latestCpuTexture);
        }
        if (_backBuffer != null)
        {
            Destroy(_backBuffer);
        }
    }
}