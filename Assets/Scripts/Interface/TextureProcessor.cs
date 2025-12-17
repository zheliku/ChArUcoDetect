// ------------------------------------------------------------
// @file       ITextureProcessor.cs
// @brief
// @author     zheliku
// @Modified   2025-12-17 16:54:18
// @Copyright  Copyright (c) 2025, zheliku
// ------------------------------------------------------------


using UnityEngine;

public abstract class TextureProcessor : MonoBehaviour
{
    public abstract void Process(Texture2D input, Texture2D output);
}