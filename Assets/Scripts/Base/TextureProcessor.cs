// ------------------------------------------------------------
// @file       ITextureProcessor.cs
// @brief
// @author     zheliku
// @Modified   2025-12-17 16:54:18
// @Copyright  Copyright (c) 2025, zheliku
// ------------------------------------------------------------


using System.Collections;
using UnityEngine;

public abstract class TextureProcessor : MonoBehaviour
{
    [field: SerializeField]
    public bool IsInitialized { get; protected set; } = false;

    public abstract void Process(Texture inputTexture, Texture outputTexture);
}