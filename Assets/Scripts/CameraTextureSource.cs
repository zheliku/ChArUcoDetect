using OpenCVForUnity.CoreModule;
using OpenCVForUnity.UnityIntegration;
using OpenCVForUnity.VideoioModule;
using UnityEngine;
using UnityEngine.UI;

public class CameraTextureSource : TextureSource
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

    private VideoCapture   _capture;
    private Texture2D      _texture;
    private Mat            _frame;
    private DeviceIdPreset _lastId;

    void Start()
    {
        _capture = new VideoCapture();

        Init();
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

        OpenCVMatUtils.MatToTexture2D(_frame, _texture);
    }

    void OnDestroy()
    {
        _capture.release();
        _frame.Dispose();
    }

    private void Init()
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

        _frame   = new Mat(height, width, CvType.CV_8UC3);
        _texture = new Texture2D(width, height, TextureFormat.RGB24, false);

        _lastId = _deviceIdPreset;
    }
    public override Texture GetTexture()
    {
        if ((int) _lastId != (int) _deviceIdPreset)
        {
            Init();
        }

        return _texture;
    }
    public override bool IsReady()
    {
        return _capture.isOpened();
    }
}