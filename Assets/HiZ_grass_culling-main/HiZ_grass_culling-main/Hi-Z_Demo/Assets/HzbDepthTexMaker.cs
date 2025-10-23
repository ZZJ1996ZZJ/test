using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

//层级深度缓冲区(Hzb)纹理生成器
public class HzbDepthTexMaker : MonoBehaviour
{

    /// <summary>
    /// 生成的层级深度纹理
    /// </summary>
    public RenderTexture hzbDepth;
    /// <summary>
    /// 用于处理层级深度的着色器
    /// </summary>
    public Shader hzbShader;
    /// <summary>
    /// 基于hzbShader创建的材质，用于执行深度处理
    /// </summary>
    private Material hzbMat;

    public bool stopMpde;
    // Use this for initialization
    void Start()
    {
        hzbMat = new Material(hzbShader);
        // 为主相机启用深度纹理模式，确保能获取相机深度纹理
        Camera.main.depthTextureMode |= DepthTextureMode.Depth;

        // 创建层级深度纹理：1024x1024分辨率，0位深度缓冲，RHalf格式（单通道半精度浮点数）
        hzbDepth = new RenderTexture(1024, 1024, 0, RenderTextureFormat.RHalf);
        hzbDepth.autoGenerateMips = false;

        hzbDepth.useMipMap = true;
        hzbDepth.filterMode = FilterMode.Point;
        hzbDepth.Create();
        HzbInstance.HZB_Depth = hzbDepth;
    }
    void OnDestroy()
    {
        hzbDepth.Release();
        Destroy(hzbDepth);
    }

    int ID_DepthTexture;  // 深度纹理属性ID
    int ID_InvSize;       // 纹理尺寸倒数属性ID

#if UNITY_EDITOR
    void Update()
    {
#else

    void OnPreRender()
    {
#endif

        if (stopMpde)
        {
            return;
        }

        int w = hzbDepth.width;
        int h = hzbDepth.height;
        int level = 0;

        RenderTexture lastRt = null;
        if (ID_DepthTexture == 0)
        {
            ID_DepthTexture = Shader.PropertyToID("_DepthTexture");
            ID_InvSize = Shader.PropertyToID("_InvSize");
        }
        RenderTexture tempRT;
        while (h > 8)
        {
            hzbMat.SetVector(ID_InvSize, new Vector4(1.0f / w, 1.0f / h, 0, 0));
            // 获取一个临时渲染纹理，尺寸为当前w和h，格式与hzbDepth一致
            tempRT = RenderTexture.GetTemporary(w, h, 0, hzbDepth.format);
            tempRT.filterMode = FilterMode.Point;
            if (lastRt == null)
            {
                // 第一级处理：使用相机的深度纹理作为输入
                Graphics.Blit(Shader.GetGlobalTexture("_CameraDepthTexture"), tempRT);
            }
            else
            {
                // 后续层级：使用上一级的处理结果作为输入，通过hzbMat进行处理
                hzbMat.SetTexture(ID_DepthTexture, lastRt);
                Graphics.Blit(null, tempRT, hzbMat);
                // 释放上一级的临时纹理（已不再需要）
                RenderTexture.ReleaseTemporary(lastRt);
            }
            // 将当前临时纹理的内容复制到hzbDepth的对应Mipmap层级
            Graphics.CopyTexture(tempRT, 0, 0, hzbDepth, 0, level);
            lastRt = tempRT;

            w /= 2;
            h /= 2;
            level++;

        }
        RenderTexture.ReleaseTemporary(lastRt);
    }

}
