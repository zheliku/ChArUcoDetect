using OpenCVForUnity.CoreModule;
using OpenCVForUnity.ImgprocModule;
using OpenCVForUnity.UnityIntegration;
using OpenCVForUnity.VideoioModule;
using UnityEngine;

public class CameraTextureProvider : TextureProvider
{
    // Enums
    /// <summary>
    /// Device ID preset enum
    /// </summary>
    public enum DeviceIdPreset : byte
    {
        _0 = 0,
        _1,
        _2,
        _3,
        _4,
    }

    [Header("摄像头配置")]
    [SerializeField]
    private DeviceIdPreset _deviceIdPreset = DeviceIdPreset._0;
    
    [SerializeField]
    private Vector2Int _requestedResolution = new(1920, 1080);
    
    [SerializeField]
    private int _requestedFPS = 60;

    [SerializeField]
    private bool _bgr2rgb = true;

    private VideoCapture   _capture;
    private Texture2D      _texture;
    private Mat            _frame;
    private DeviceIdPreset _lastId;

    void Start()
    {
        _capture ??= new VideoCapture();

        Initialize();
    }

    void Update()
    {
        if (!IsReady())
        {
            return;
        }

        int grabFrameCount = 0;
        while (!(_capture.grab() && _capture.retrieve(_frame)))
        {
            if (grabFrameCount > 30)
            {
                Debug.LogError("The grab() and retrieve(() method is not work.");

                _capture.release();

                break;
            }
            grabFrameCount++;
        }

        if (_frame.empty())
        {
            return;
        }
        
        if (_bgr2rgb)
        {
            Imgproc.cvtColor(_frame, _frame, Imgproc.COLOR_BGR2RGB);
        }

        OpenCVMatUtils.MatToTexture2D(_frame, _texture);
    }

    void OnDestroy()
    {
        _capture.release();
        _frame.Dispose();
    }

    private void Initialize()
    {
        _capture.release();

        _capture.open((int) _deviceIdPreset);

        _capture.set(Videoio.CAP_PROP_FRAME_WIDTH, _requestedResolution.x);
        _capture.set(Videoio.CAP_PROP_FRAME_HEIGHT, _requestedResolution.y);
        _capture.set(Videoio.CAP_PROP_FPS, _requestedFPS);

        var width  = (int) _capture.get(Videoio.CAP_PROP_FRAME_WIDTH);
        var height = (int) _capture.get(Videoio.CAP_PROP_FRAME_HEIGHT);

        if (width <= 0 || height <= 0)
        {
            Debug.LogError("The camera is not work.");

            _capture.release();

            return;
        }

        _frame   = new Mat(height, width, CvType.CV_8UC4);
        _texture = new Texture2D(width, height, TextureFormat.BGRA32, false);

        _lastId = _deviceIdPreset;

        IsInitialized = true;
    }
    
    public override Texture GetTexture()
    {
        if ((int) _lastId != (int) _deviceIdPreset)
        {
            Initialize();
        }

        return _texture;
    }
    public override bool IsReady()
    {
        return _capture.isOpened();
    }
}