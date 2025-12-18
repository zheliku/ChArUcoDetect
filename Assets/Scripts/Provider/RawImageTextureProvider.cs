// ------------------------------------------------------------
// @file       RawImageTextureProvider.cs
// @brief
// @author     zheliku
// @Modified   2025-12-17 20:44:00
// @Copyright  Copyright (c) 2025, zheliku
// ------------------------------------------------------------

namespace Provider
{
    using System;
    using UnityEngine;
    using UnityEngine.UI;

    public class RawImageTextureProvider : TextureProvider
    {
        [SerializeField]
        private RawImage _rawImage;

        private void Start()
        {
            IsInitialized = true;
        }

        public override Texture GetTexture()
        {
            return _rawImage.texture;
        }
        
        public override bool IsReady()
        {
            return true;
        }
    }
}