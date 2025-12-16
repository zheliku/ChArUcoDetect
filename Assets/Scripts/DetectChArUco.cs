using System;
using System.Collections.Generic;
using OpenCVForUnity.CoreModule;
using OpenCVForUnity.UnityIntegration;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// ChArUco检测测试脚本
/// 功能：从输入图像检测ChArUco标定板，并将结果显示在输出图像上
/// 用于测试ChArUcoBoardProcessor的完整功能流程
/// </summary>
public class DetectChArUco : MonoBehaviour
{
#region 序列化字段

    /// <summary>
    /// ChArUco标定板处理器组件
    /// 负责检测和位姿估计
    /// </summary>
    [Header("核心组件")]
    [Tooltip("ChArUco处理器组件")]
    public ChArUcoBoardProcessor Processor;

    /// <summary>
    /// 输入图像UI组件
    /// 用于显示原始图像
    /// </summary>
    [Header("UI组件")]
    [Tooltip("输入图像UI")]
    public RawImage InputImage;

    /// <summary>
    /// 输出图像UI组件
    /// 用于显示检测结果
    /// </summary>
    [Tooltip("输出图像UI")]
    public RawImage OutputImage;

    /// <summary>
    /// 是否输出调试信息
    /// 开启后会在控制台打印检测详情
    /// </summary>
    [Header("调试选项")]
    [Tooltip("是否输出调试信息")]
    public bool EnableDebugLog = true;

#endregion

#region 私有字段

    // 持久化的Mat对象（避免每帧重新创建）
    private Mat _charucoCorners; // ChArUco角点坐标
    private Mat _charucoIds;     // ChArUco角点ID
    private Mat _rvec;           // 旋转向量
    private Mat _tvec;           // 平移向量

    // 图像处理相关
    private Mat       _processingImage; // 处理中的图像
    private Texture2D _outputTexture;   // 输出纹理

#endregion

#region Unity生命周期

    /// <summary>
    /// Unity启动时执行
    /// 初始化并处理图像
    /// </summary>
    private void Start()
    {
        // 验证必要的组件引用
        if (!ValidateComponents())
        {
            return;
        }

        // 初始化处理器
        Processor.Initialize();

        // 创建持久化的Mat对象（避免每帧分配）
        InitializeMats();

        // 加载并处理输入图像
        if (!LoadInputImage())
        {
            return;
        }

        // 执行ChArUco检测流程
        ProcessAndDetect();
    }

    /// <summary>
    /// 销毁时释放资源
    /// </summary>
    private void OnDestroy()
    {
        Dispose();
    }

#endregion

#region 初始化方法

    /// <summary>
    /// 验证必要的组件是否已分配
    /// </summary>
    /// <returns>所有组件是否有效</returns>
    private bool ValidateComponents()
    {
        if (!Processor)
        {
            Debug.LogError("[ChArUco测试] Processor未分配，请在Inspector中指定ChArUcoBoardProcessor组件");
            return false;
        }

        if (!InputImage)
        {
            Debug.LogError("[ChArUco测试] InputImage未分配，请在Inspector中指定输入图像RawImage组件");
            return false;
        }

        if (!OutputImage)
        {
            Debug.LogError("[ChArUco测试] OutputImage未分配，请在Inspector中指定输出图像RawImage组件");
            return false;
        }

        return true;
    }

    /// <summary>
    /// 初始化持久化的Mat对象
    /// </summary>
    private void InitializeMats()
    {
        _charucoCorners = new Mat();
        _charucoIds     = new Mat();
        _rvec           = new Mat();
        _tvec           = new Mat();
    }

    /// <summary>
    /// 从InputImage加载输入图像
    /// </summary>
    /// <returns>是否成功加载</returns>
    private bool LoadInputImage()
    {
        // 从输入纹理创建Mat对象
        _processingImage = new Mat(InputImage.mainTexture.height, InputImage.mainTexture.width, CvType.CV_8UC3);
        var processingTexture = InputImage.texture as Texture2D;
        
        // 检查纹理是否可读
        if (processingTexture == null)
        {
            Debug.LogError("[ChArUco测试] InputImage纹理为null或非Texture2D类型");
            return false;
        }

        // 转换纹理到Mat
        OpenCVMatUtils.Texture2DToMat(processingTexture, _processingImage);

        // 检查图像是否有效
        if (_processingImage.empty())
        {
            Debug.LogWarning("[ChArUco测试] 处理图像为空，请确保纹理已启用Read/Write选项并已加载。");
            return false;
        }

        if (EnableDebugLog)
        {
            Debug.Log($"[ChArUco测试] 成功加载图像：{_processingImage.cols()}x{_processingImage.rows()}");
        }

        return true;
    }

#endregion

#region 检测处理方法

    /// <summary>
    /// 执行完整的检测和绘制流程
    /// </summary>
    private void ProcessAndDetect()
    {
        // 步骤1：创建临时对象用于存储ArUco标记检测结果
        var markerIds     = new Mat();
        var markerCorners = new List<Mat>();

        // 步骤2：执行ChArUco标定板检测（输入->检测）
        Processor.DetectBoard(_processingImage, _charucoCorners, _charucoIds, markerCorners, markerIds);

        // 打印检测统计信息
        int charucoCornerCount = _charucoIds != null ? _charucoIds.rows() : 0;
        int markerCornerCount  = markerCorners != null ? markerCorners.Count : 0;
        
        if (EnableDebugLog)
        {
            Debug.Log($"[ChArUco测试] 检测到ChArUco角点数量: {charucoCornerCount}");
            Debug.Log($"[ChArUco测试] 检测到ArUco标记数量: {markerCornerCount}");
        }

        // 步骤3：在图像上绘制检测结果（检测->绘制）
        Processor.DrawDetectionResults(_processingImage, _charucoCorners, _charucoIds, markerCorners, markerIds);

        // 步骤4：位姿估计（需要至少6个角点）
        bool success = Processor.EstimatePose(_charucoCorners, _charucoIds, _rvec, _tvec);

        if (success)
        {
            // 提取位姿数据并计算距离
            double[] tvecData = new double[3];
            double[] rvecData = new double[3];
            _tvec.get(0, 0, tvecData);
            _rvec.get(0, 0, rvecData);

            double distance = Math.Sqrt(
                tvecData[0] * tvecData[0] +
                tvecData[1] * tvecData[1] +
                tvecData[2] * tvecData[2]
            );

            if (EnableDebugLog)
            {
                Debug.Log($"[ChArUco测试] 位姿估计成功");
                Debug.Log($"[ChArUco测试] 旋转向量 (rvec): [{rvecData[0]:F4}, {rvecData[1]:F4}, {rvecData[2]:F4}]");
                Debug.Log($"[ChArUco测试] 平移向量 (tvec): [{tvecData[0]:F4}, {tvecData[1]:F4}, {tvecData[2]:F4}]");
                Debug.Log($"[ChArUco测试] 距离相机: {distance:F3} 米");
            }

            // 步骤5：绘制3D坐标轴和位姿信息文本（绘制）
            Processor.DrawPose(_processingImage, _rvec, _tvec);
            Processor.DrawInfoText(_processingImage, _tvec, _rvec, _charucoIds);
        }
        else
        {
            if (EnableDebugLog)
            {
                Debug.Log($"[ChArUco测试] 位姿估计失败：角点数量不足（需要至少6个，当前: {charucoCornerCount}）");
            }
        }

        // 步骤6：将结果转换为Unity纹理并显示
        DisplayResult();

        // 清理临时Mat对象（防止内存泄漏）
        markerIds.Dispose();
        foreach (var corner in markerCorners)
        {
            corner.Dispose();
        }
        markerCorners.Clear();
    }

    /// <summary>
    /// 将绘制结果显示到OutputImage
    /// </summary>
    private void DisplayResult()
    {
        _outputTexture = new Texture2D(_processingImage.cols(), _processingImage.rows(), TextureFormat.RGBA32, false);
        OpenCVMatUtils.MatToTexture2D(_processingImage, _outputTexture);
        OutputImage.texture = _outputTexture;

        if (EnableDebugLog)
        {
            Debug.Log($"[ChArUco测试] 结果已显示到OutputImage");
        }
    }

#endregion

#region 资源管理

    /// <summary>
    /// 释放所有资源
    /// 防止内存泄漏
    /// </summary>
    public void Dispose()
    {
        // 释放处理器资源
        Processor?.Dispose();

        // 释放持久化的Mat对象
        _charucoCorners?.Dispose();
        _charucoIds?.Dispose();
        _rvec?.Dispose();
        _tvec?.Dispose();
        _processingImage?.Dispose();
    }

#endregion
}