// ------------------------------------------------------------
// @file       TextureViewerController.cs
// @brief
// @author     zheliku
// @Modified   2025-12-18 12:02:16
// @Copyright  Copyright (c) 2025, zheliku
// ------------------------------------------------------------

namespace DefaultNamespace
{
    using System;
    using System.IO;
    using UnityEngine;
    using UnityEngine.InputSystem;

    public class TextureViewerController : MonoBehaviour
    {
        [SerializeField]
        private TextureViewerManager _leftViewer;
        [SerializeField]
        private TextureViewerManager _rightViewer;

        [SerializeField]
        private float _maxDistance = 20f;
        [SerializeField]
        private float _minDistance = 5f;

        [SerializeField]
        private float _moveSpeed = 1f;

        private void Update()
        {
            UpdateViewerPos();

            SaveResult();
        }

        private void UpdateViewerPos()
        {
            // 获取右手柄摇杆的Y轴输入（前推为正值，后拉为负值）
            var moveAction      = InputSystem.actions.FindActionMap("XR").FindAction("Move");
            var rightThumbstick = moveAction.ReadValue<Vector2>();
            var moveInput       = new Vector3(rightThumbstick.x, 0, rightThumbstick.y);

            // 根据摇杆输入计算移动距离
            var deltaMove = moveInput * _moveSpeed * Time.deltaTime;

            // 更新左右viewer的Z位置
            if (_leftViewer != null)
            {
                Vector3 leftPos = _leftViewer.transform.localPosition;
                leftPos.z                           = Mathf.Clamp(leftPos.z + deltaMove.z, _minDistance, _maxDistance);
                leftPos.x                           = Mathf.Clamp(leftPos.x + deltaMove.x, -_maxDistance, _maxDistance);
                _leftViewer.transform.localPosition = leftPos;
            }

            if (_rightViewer != null)
            {
                Vector3 rightPos = _rightViewer.transform.localPosition;
                rightPos.z                           = Mathf.Clamp(rightPos.z + deltaMove.z, _minDistance, _maxDistance);
                rightPos.x                           = Mathf.Clamp(rightPos.x + deltaMove.x, -_maxDistance, _maxDistance);
                _rightViewer.transform.localPosition = rightPos;
            }
        }

        private void SaveResult()
        {
            var saveAction = InputSystem.actions.FindActionMap("XR").FindAction("Save");
            var pressed    = saveAction.WasPressedThisFrame();

            if (!pressed)
            {
                return;
            }

            var leftResult = ((ChArUcoBoardProcessor) _leftViewer.Processor).Result;
            var rightResult = ((ChArUcoBoardProcessor) _rightViewer.Processor).Result;

            // 将 Result 结果以 json 格式保存到 Quest 本地文件中
            // 使用Unity的JsonUtility将Result序列化为JSON字符串
            var leftJsonString = JsonUtility.ToJson(leftResult, true); // true表示格式化输出
            var rightJsonString = JsonUtility.ToJson(rightResult, true);
            
            // 时间戳命名文件
            var leftFileName  = Path.Combine(Application.persistentDataPath, $"Left_result_{DateTime.Now:yyyy-MM-dd-HH-mm-ss}");
            var rightFileName  = Path.Combine(Application.persistentDataPath, $"Right_result_{DateTime.Now:yyyy-MM-dd-HH-mm-ss}");

            // Quest设备的持久化数据路径
            // Application.persistentDataPath 在Quest上指向 /sdcard/Android/data/包名/files/

            // 写入JSON文件
            File.WriteAllText(leftFileName + ".json", leftJsonString);
            File.WriteAllText(rightFileName + ".json", rightJsonString);

            var leftTexture = _leftViewer.RawImage.texture as Texture2D;
            var rightTexture = _rightViewer.RawImage.texture as Texture2D;
            
            // 保存图片
            File.WriteAllBytes(leftFileName + ".png", leftTexture.EncodeToPNG());
            File.WriteAllBytes(rightFileName + ".png", rightTexture.EncodeToPNG());
        }
    }
}