// ------------------------------------------------------------
// @file       ITextureProvider.cs
// @brief
// @author     zheliku
// @Modified   2025-12-17 17:02:20
// @Copyright  Copyright (c) 2025, zheliku
// ------------------------------------------------------------


using System.Collections;
using UnityEngine;

public abstract class TextureProvider : MonoBehaviour
{
    public bool IsInitialized { get; protected set; } = false;

    public abstract Texture GetTexture();

    public abstract bool IsReady();
}