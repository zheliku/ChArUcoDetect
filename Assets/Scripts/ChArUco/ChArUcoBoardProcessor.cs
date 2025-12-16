using System;
using System.Collections.Generic;
using OpenCVForUnity.CoreModule;
using OpenCVForUnity.Calib3dModule;
using OpenCVForUnity.ImgprocModule;
using OpenCVForUnity.ObjdetectModule;
using UnityEngine;

/// <summary>
/// ChArUco标定板检测处理器
/// 功能：检测ChArUco标定板、估计位姿、绘制检测结果
/// 可作为独立功能组件供其他项目使用
/// </summary>
public class ChArUcoBoardProcessor : MonoBehaviour
{
#region 配置参数数据类

    /// <summary>
    /// ChArUco标定板配置参数
    /// 包含标定板的物理尺寸和ArUco字典类型
    /// </summary>
    [Serializable]
    public class BoardConfig
    {
        /// <summary>
        /// 标定板尺寸（列数, 行数）
        /// 例如：(4, 6) 表示4列6行的棋盘格
        /// </summary>
        [Tooltip("标定板尺寸（列数, 行数）")]
        public Vector2Int BoardSize = new(4, 6);

        /// <summary>
        /// 棋盘格方块的边长（米）
        /// 这是实际物理尺寸，用于位姿估计
        /// </summary>
        [Tooltip("棋盘格方块边长（米）")]
        public float SquareLength = 0.017f;

        /// <summary>
        /// ArUco标记的边长（米）
        /// 必须小于棋盘格边长
        /// </summary>
        [Tooltip("ArUco标记边长（米）")]
        public float MarkerLength = 0.0125f;

        /// <summary>
        /// 使用的ArUco字典类型
        /// 不同字典包含不同数量的标记
        /// </summary>
        [Tooltip("ArUco字典类型")]
        public ArUcoDictionary Dictionary = ArUcoDictionary.DICT_4X4_50;
    }

    /// <summary>
    /// CharucoDetector参数配置
    /// 用于配置ChArUco角点检测相关参数
    /// </summary>
    [Serializable]
    public class CharucoParams
    {
        /// <summary>
        /// 相机内参矩阵（3x3）
        /// 格式：[fx, 0, cx], [0, fy, cy], [0, 0, 1]
        /// fx/fy: 焦距, cx/cy: 主点坐标
        /// </summary>
        [Tooltip("相机内参矩阵")]
        public List<Vector3> CameraMatrix = new()
        {
            new(914.18157959f, 0, 643.12854004f),
            new(0, 912.53094482f, 363.66064453f),
            new(0, 0, 1)
        };

        /// <summary>
        /// 相机畸变系数 (k1, k2, p1, p2, k3)
        /// 用于校正镜头畸变
        /// </summary>
        [Tooltip("相机畸变系数")]
        public List<double> DistortionCoefficients = new()
        {
            0, 0, 0, 0, 0
        };

        /// <summary>
        /// 检测所需的最小标记数量
        /// 数量越多，检测越稳定
        /// </summary>
        [Tooltip("最小标记数量")]
        public int MinMarkers = 2;

        /// <summary>
        /// 是否启用标记精化
        /// 可以提高检测精度
        /// </summary>
        [Tooltip("是否启用标记精化")]
        public bool TryRefineMarkers = true;
    }

    /// <summary>
    /// ArUco检测器参数配置
    /// 用于精细控制标记检测的各项参数
    /// </summary>
    [Serializable]
    public class DetectorParams
    {
        /// <summary>
        /// 边界最小距离（像素）
        /// 标记距离图像边界的最小距离
        /// </summary>
        [Tooltip("边界最小距离（像素）")]
        public int MinDistanceToBorder = 3;

        /// <summary>
        /// 是否使用ArUco3检测算法
        /// 新版本算法，检测精度更高
        /// </summary>
        [Tooltip("是否使用ArUco3检测算法")]
        public bool UseAruco3Detection = true;

        /// <summary>
        /// 角点精化方法
        /// 0=NONE, 1=SUBPIX, 2=CONTOUR
        /// </summary>
        [Tooltip("角点精化方法 (0=NONE, 1=SUBPIX, 2=CONTOUR)")]
        public int CornerRefinementMethod = Objdetect.CORNER_REFINE_SUBPIX;

        /// <summary>
        /// 最小边长（标准化图像）
        /// 用于过滤过小的标记
        /// </summary>
        [Tooltip("最小边长（标准化图像）")]
        public int MinSideLengthCanonicalImg = 16;

        /// <summary>
        /// 错误校正率 (0.0 - 1.0)
        /// 允许的最大错误率，值越大容错性越高
        /// </summary>
        [Tooltip("错误校正率 (0.0 - 1.0)")]
        [Range(0f, 1f)]
        public double ErrorCorrectionRate = 0.8;
    }

    /// <summary>
    /// 标记精化参数配置
    /// 用于二次精化已检测的标记位置
    /// </summary>
    [Serializable]
    public class RefineParams
    {
        /// <summary>
        /// 最小标记周长率
        /// 相对于图像对角线的比例
        /// </summary>
        [Tooltip("最小标记周长率")]
        public float MinRepDistance = 10f;

        /// <summary>
        /// 错误校正率
        /// 精化过程中的容错率
        /// </summary>
        [Tooltip("错误校正率")]
        public float ErrorCorrectionRate = 3f;

        /// <summary>
        /// 是否检查所有方向
        /// 提高精化精度但增加计算量
        /// </summary>
        [Tooltip("是否检查所有方向")]
        public bool CheckAllOrders = true;
    }

#endregion

#region 配置参数

    /// <summary>
    /// 标定板配置
    /// </summary>
    [Header("标定板配置")]
    [Tooltip("ChArUco标定板的物理参数")]
    public BoardConfig charucoBoard = new();

    /// <summary>
    /// CharucoDetector参数
    /// </summary>
    [Header("CharucoDetector参数")]
    [Tooltip("ChArUco检测器的配置参数")]
    public CharucoParams charucoParameters = new();

    /// <summary>
    /// ArUco检测器参数
    /// </summary>
    [Header("ArUco检测器参数")]
    [Tooltip("ArUco标记检测的详细参数")]
    public DetectorParams detectorParams = new();

    /// <summary>
    /// 标记精化参数
    /// </summary>
    [Header("标记精化参数")]
    [Tooltip("标记二次精化的配置参数")]
    public RefineParams refineParameters = new();

    /// <summary>
    /// 是否对输入图像进行畸变校正
    /// 建议使用已校正的图像以提高精度
    /// </summary>
    [Header("处理选项")]
    [Tooltip("是否对输入图像进行畸变校正")]
    public bool UndistortInput = false;

#endregion

#region 私有字段

    // OpenCV核心对象
    private CharucoBoard    _charucoBoard;    // ChArUco标定板对象
    private CharucoDetector _charucoDetector; // ChArUco检测器
    private Dictionary      _dictionary;      // ArUco字典
    private Mat             _cameraMatrix;    // 相机内参矩阵
    private MatOfDouble     _distCoeffs;      // 畸变系数

    // 初始化标记
    [SerializeField]
    private bool _initialized = false;

#endregion

#region Unity生命周期

    /// <summary>
    /// Unity启动时自动初始化
    /// </summary>
    private void Start()
    {
        Initialize();
    }

    /// <summary>
    /// 销毁时释放资源
    /// </summary>
    private void OnDestroy()
    {
        Dispose();
    }

#endregion

#region 公共方法

    /// <summary>
    /// 初始化ChArUco检测器
    /// 创建所有必需的OpenCV对象
    /// </summary>
    public void Initialize()
    {
        // 避免重复初始化
        if (_initialized)
        {
            return;
        }

        // 释放可能存在的旧资源
        Dispose();

        // 1. 创建ArUco字典
        _dictionary = Objdetect.getPredefinedDictionary((int) charucoBoard.Dictionary);

        // 2. 创建ChArUco标定板对象
        // ChArUco是棋盘格（Chessboard）和ArUco标记的组合
        _charucoBoard = new CharucoBoard(
            new Size(charucoBoard.BoardSize.x, charucoBoard.BoardSize.y), // 棋盘格尺寸
            charucoBoard.SquareLength,                                    // 方块边长
            charucoBoard.MarkerLength,                                    // 标记边长
            _dictionary                                                   // ArUco字典
        );

        // 3. 创建相机内参矩阵（3x3矩阵）
        _cameraMatrix = new Mat(3, 3, CvType.CV_64FC1);
        _cameraMatrix.put(0, 0, new double[]
        {
            charucoParameters.CameraMatrix[0].x, charucoParameters.CameraMatrix[0].y, charucoParameters.CameraMatrix[0].z,
            charucoParameters.CameraMatrix[1].x, charucoParameters.CameraMatrix[1].y, charucoParameters.CameraMatrix[1].z,
            charucoParameters.CameraMatrix[2].x, charucoParameters.CameraMatrix[2].y, charucoParameters.CameraMatrix[2].z
        });

        // 4. 创建畸变系数向量
        _distCoeffs = new MatOfDouble();
        _distCoeffs.fromArray(charucoParameters.DistortionCoefficients.ToArray());

        // 5. 配置ChArUco检测参数
        CharucoParameters charucoParams = new CharucoParameters();
        charucoParams.set_cameraMatrix(_cameraMatrix);                          // 相机内参
        charucoParams.set_distCoeffs(_distCoeffs);                              // 畸变系数
        charucoParams.set_minMarkers(charucoParameters.MinMarkers);             // 最小标记数
        charucoParams.set_tryRefineMarkers(charucoParameters.TryRefineMarkers); // 启用标记精化

        // 6. 配置ArUco检测参数（提高检测精度）
        DetectorParameters detectorParameters = new DetectorParameters();
        detectorParameters.set_minDistanceToBorder(detectorParams.MinDistanceToBorder);             // 边界最小距离
        detectorParameters.set_useAruco3Detection(detectorParams.UseAruco3Detection);               // 使用ArUco3检测算法
        detectorParameters.set_cornerRefinementMethod(detectorParams.CornerRefinementMethod);       // 亚像素角点精化
        detectorParameters.set_minSideLengthCanonicalImg(detectorParams.MinSideLengthCanonicalImg); // 最小边长
        detectorParameters.set_errorCorrectionRate(detectorParams.ErrorCorrectionRate);             // 错误校正率

        // 7. 配置标记精化参数
        RefineParameters refineParams = new RefineParameters(
            refineParameters.MinRepDistance,
            refineParameters.ErrorCorrectionRate,
            refineParameters.CheckAllOrders
        );

        // 8. 创建CharucoDetector（整合所有参数）
        _charucoDetector = new CharucoDetector(_charucoBoard, charucoParams, detectorParameters, refineParams);

        _initialized = true;
    }

    /// <summary>
    /// 检测ChArUco标定板
    /// 从灰度图像中检测ChArUco角点和ArUco标记
    /// </summary>
    /// <param name="grayImage">输入的灰度图像</param>
    /// <param name="charucoCorners">输出：检测到的ChArUco角点坐标</param>
    /// <param name="charucoIds">输出：ChArUco角点的ID</param>
    /// <param name="markerCorners">输出：ArUco标记的四个角点</param>
    /// <param name="markerIds">输出：ArUco标记的ID</param>
    public void DetectBoard(Mat grayImage, Mat charucoCorners, Mat charucoIds, List<Mat> markerCorners, Mat markerIds)
    {
        // 检查是否已初始化
        if (_charucoDetector == null)
        {
            Debug.LogError("CharucoDetector未初始化，请先调用Initialize()");
            return;
        }

        // 可选：对输入图像进行畸变校正
        if (UndistortInput)
        {
            Calib3d.undistort(grayImage, grayImage, _cameraMatrix, _distCoeffs);
        }

        // 执行检测
        _charucoDetector.detectBoard(grayImage, charucoCorners, charucoIds, markerCorners, markerIds);
    }

    /// <summary>
    /// 估计ChArUco标定板的位姿（旋转和平移）
    /// 使用PnP算法计算相机相对于标定板的位置和姿态
    /// </summary>
    /// <param name="charucoCorners">检测到的ChArUco角点坐标</param>
    /// <param name="charucoIds">ChArUco角点ID</param>
    /// <param name="rvec">输出：旋转向量（3x1）</param>
    /// <param name="tvec">输出：平移向量（3x1）</param>
    /// <returns>是否成功估计位姿</returns>
    public bool EstimatePose(Mat charucoCorners, Mat charucoIds, Mat rvec, Mat tvec)
    {
        // 至少需要6个角点才能进行位姿估计
        if (charucoIds == null || charucoIds.total() < 6)
        {
            return false;
        }

        // 角点数量必须匹配
        if (charucoCorners.total() != charucoIds.total())
        {
            return false;
        }

        using(Mat objectPoints = new Mat())
        using(Mat imagePoints = new Mat())
        {
            // 将检测到的角点转换为列表格式
            List<Mat> charucoCornersList = new List<Mat>();
            for (int i = 0; i < charucoCorners.rows(); i++)
            {
                charucoCornersList.Add(charucoCorners.row(i));
            }

            // 匹配图像点和对应的3D物体点
            // objectPoints: 标定板上的3D坐标
            // imagePoints: 图像上的2D坐标
            _charucoBoard.matchImagePoints(charucoCornersList, charucoIds, objectPoints, imagePoints);

            // 再次检查点数是否足够
            if (objectPoints.rows() < 6 || imagePoints.rows() < 6)
            {
                return false;
            }

            // 使用PnP（Perspective-n-Point）算法估计位姿
            // 根据3D-2D点对应关系计算相机的旋转和平移
            using(var objectPoints3f = new MatOfPoint3f(objectPoints))
            using(var imagePoints2f = new MatOfPoint2f(imagePoints))
            {
                bool success = Calib3d.solvePnP(objectPoints3f, imagePoints2f, _cameraMatrix, _distCoeffs, rvec, tvec);
                return success;
            }
        }
    }

    /// <summary>
    /// 在图像上绘制检测结果
    /// 可视化检测到的ChArUco角点和ArUco标记
    /// </summary>
    /// <param name="image">要绘制的图像（会被修改）</param>
    /// <param name="charucoCorners">ChArUco角点坐标</param>
    /// <param name="charucoIds">ChArUco角点ID</param>
    /// <param name="markerCorners">ArUco标记的四个角点</param>
    /// <param name="markerIds">ArUco标记ID</param>
    public void DrawDetectionResults(Mat image, Mat charucoCorners, Mat charucoIds, List<Mat> markerCorners, Mat markerIds)
    {
        // 绘制ChArUco角点（红色圆圈）
        if (charucoIds != null && !charucoIds.empty())
        {
            Objdetect.drawDetectedCornersCharuco(image, charucoCorners, charucoIds, new Scalar(0, 0, 255));
        }

        // 绘制ArUco标记（绿色边框和ID）
        if (markerIds != null && !markerIds.empty())
        {
            Objdetect.drawDetectedMarkers(image, markerCorners, markerIds, new Scalar(0, 255, 0));
        }
    }

    /// <summary>
    /// 在图像上绘制3D坐标轴
    /// 显示标定板的姿态方向
    /// </summary>
    /// <param name="image">要绘制的图像（会被修改）</param>
    /// <param name="rvec">旋转向量</param>
    /// <param name="tvec">平移向量</param>
    public void DrawPose(Mat image, Mat rvec, Mat tvec)
    {
        // 检查输入有效性
        if (rvec == null || tvec == null || rvec.empty() || tvec.empty())
        {
            return;
        }

        // 绘制3D坐标轴
        // 红色 = X轴, 绿色 = Y轴, 蓝色 = Z轴
        float axisLength = charucoBoard.SquareLength * 3; // 坐标轴长度为方块边长的3倍
        Calib3d.drawFrameAxes(image, _cameraMatrix, _distCoeffs, rvec, tvec, axisLength, 3);
    }

    /// <summary>
    /// 在图像上绘制位姿信息文本
    /// 显示距离、角点数量、旋转和平移向量
    /// </summary>
    /// <param name="image">要绘制的图像（会被修改）</param>
    /// <param name="tvec">平移向量</param>
    /// <param name="rvec">旋转向量</param>
    /// <param name="charucoIds">ChArUco角点ID</param>
    public void DrawInfoText(Mat image, Mat tvec, Mat rvec, Mat charucoIds)
    {
        if (tvec == null || tvec.empty())
        {
            return;
        }

        // 提取平移向量数据并计算相机到标定板的距离
        double[] tvecData = new double[3];
        tvec.get(0, 0, tvecData);
        double distance = System.Math.Sqrt(
            tvecData[0] * tvecData[0] +
            tvecData[1] * tvecData[1] +
            tvecData[2] * tvecData[2]
        );

        // 提取旋转向量数据
        double[] rvecData = new double[3];
        if (rvec != null && !rvec.empty())
        {
            rvec.get(0, 0, rvecData);
        }

        // 构建信息文本数组
        int cornerCount = charucoIds != null ? (int) charucoIds.total() : 0;
        string[] infoTexts = new string[]
        {
            $"Distance: {distance:F3}m",                                     // 距离（米）
            $"Corners: {cornerCount}",                                       // 检测到的角点数
            $"tvec: [{tvecData[0]:F4}, {tvecData[1]:F4}, {tvecData[2]:F4}]", // 平移向量
            $"rvec: [{rvecData[0]:F4}, {rvecData[1]:F4}, {rvecData[2]:F4}]",
        };


        // 绘制信息文本到图像上
        int lineHeight = 30; // 行高
        int startY     = 30; // 起始Y坐标

        for (int i = 0; i < infoTexts.Length; i++)
        {
            // 在图像左上角绘制文本
            // 参数：图像、文本内容、位置、字体、字体大小、颜色、线宽
            Imgproc.putText(
                image,
                infoTexts[i],
                new Point(10, startY + i * lineHeight),
                Imgproc.FONT_HERSHEY_SIMPLEX,
                0.6,
                new Scalar(0, 255, 0), // 绿色文本
                2
            );
        }
    }

    /// <summary>
    /// 释放所有OpenCV资源
    /// 防止内存泄漏，使用完毕后必须调用
    /// </summary>
    public void Dispose()
    {
        // 释放标定板对象
        _charucoBoard?.Dispose();
        _charucoBoard = null;

        // 释放检测器对象
        _charucoDetector?.Dispose();
        _charucoDetector = null;

        // 释放字典对象
        _dictionary?.Dispose();
        _dictionary = null;

        // 释放相机内参矩阵
        _cameraMatrix?.Dispose();
        _cameraMatrix = null;

        // 释放畸变系数
        _distCoeffs?.Dispose();
        _distCoeffs = null;

        // 重置初始化标记，避免使用已释放的资源
        _initialized = false;
    }

#endregion

#region 枚举定义

    /// <summary>
    /// ArUco字典类型枚举
    /// 不同字典包含不同数量和大小的标记
    /// 例如：DICT_4X4_50 表示4x4大小的标记，共50个
    /// </summary>
    public enum ArUcoDictionary
    {
        DICT_4X4_50         = Objdetect.DICT_4X4_50,         // 4x4位，50个标记
        DICT_4X4_100        = Objdetect.DICT_4X4_100,        // 4x4位，100个标记
        DICT_4X4_250        = Objdetect.DICT_4X4_250,        // 4x4位，250个标记
        DICT_4X4_1000       = Objdetect.DICT_4X4_1000,       // 4x4位，1000个标记
        DICT_5X5_50         = Objdetect.DICT_5X5_50,         // 5x5位，50个标记
        DICT_5X5_100        = Objdetect.DICT_5X5_100,        // 5x5位，100个标记
        DICT_5X5_250        = Objdetect.DICT_5X5_250,        // 5x5位，250个标记
        DICT_5X5_1000       = Objdetect.DICT_5X5_1000,       // 5x5位，1000个标记
        DICT_6X6_50         = Objdetect.DICT_6X6_50,         // 6x6位，50个标记
        DICT_6X6_100        = Objdetect.DICT_6X6_100,        // 6x6位，100个标记
        DICT_6X6_250        = Objdetect.DICT_6X6_250,        // 6x6位，250个标记
        DICT_6X6_1000       = Objdetect.DICT_6X6_1000,       // 6x6位，1000个标记
        DICT_7X7_50         = Objdetect.DICT_7X7_50,         // 7x7位，50个标记
        DICT_7X7_100        = Objdetect.DICT_7X7_100,        // 7x7位，100个标记
        DICT_7X7_250        = Objdetect.DICT_7X7_250,        // 7x7位，250个标记
        DICT_7X7_1000       = Objdetect.DICT_7X7_1000,       // 7x7位，1000个标记
        DICT_ARUCO_ORIGINAL = Objdetect.DICT_ARUCO_ORIGINAL, // 原始ArUco字典
    }

#endregion
}