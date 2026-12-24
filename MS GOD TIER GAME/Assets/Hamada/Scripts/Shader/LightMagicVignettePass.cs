using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

/// <summary>
/// 光魔法発動時のうねうねした白いビネットと全画面フラッシュを画面へ直接重ねる URP RenderGraph パス。
/// 画面コピーを作らず、乗算済みアルファ＋ソフト発光で直接オーバーレイ描画する。
/// </summary>
internal sealed class LightMagicVignettePass : ScriptableRenderPass
{
    private const string k_passName = "LightMagicVignette";
    private const int k_vignettePass = 0;
    private const int k_flashPass = 1;
    private static readonly int s_paramsId = Shader.PropertyToID("_VignetteParams");

    private Material m_material;
    private bool m_drawVignette;
    private bool m_drawFlash;

    private sealed class PassData
    {
        public Material material;
        public bool drawVignette;
        public bool drawFlash;
    }

    public LightMagicVignettePass()
    {
        profilingSampler = new ProfilingSampler(k_passName);
    }

    public void Setup(Material material, bool drawVignette, bool drawFlash)
    {
        m_material = material;
        m_drawVignette = drawVignette;
        m_drawFlash = drawFlash;
    }

    public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
    {
        if (m_material == null || (!m_drawVignette && !m_drawFlash))
        {
            return;
        }

        UniversalResourceData resourceData = frameData.Get<UniversalResourceData>();
        TextureHandle target = resourceData.activeColorTexture;
        if (!target.IsValid())
        {
            return;
        }

        // 中間テクスチャ描画時はグラフィックス API によって上下が反転するため向きを揃える
        if (m_drawVignette)
        {
            float flip = (!resourceData.isActiveTargetBackBuffer && SystemInfo.graphicsUVStartsAtTop) ? -1f : 1f;
            Vector4 vignetteParams = m_material.GetVector(s_paramsId);
            vignetteParams.w = flip;
            m_material.SetVector(s_paramsId, vignetteParams);
        }

        using (IRasterRenderGraphBuilder builder = renderGraph.AddRasterRenderPass<PassData>(k_passName, out PassData passData, profilingSampler))
        {
            passData.material = m_material;
            passData.drawVignette = m_drawVignette;
            passData.drawFlash = m_drawFlash;

            builder.SetRenderAttachment(target, 0, AccessFlags.Write);
            builder.SetRenderFunc(static (PassData data, RasterGraphContext context) =>
            {
                if (data.drawVignette)
                {
                    context.cmd.DrawProcedural(Matrix4x4.identity, data.material, k_vignettePass, MeshTopology.Triangles, 3, 1);
                }

                if (data.drawFlash)
                {
                    context.cmd.DrawProcedural(Matrix4x4.identity, data.material, k_flashPass, MeshTopology.Triangles, 3, 1);
                }
            });
        }
    }
}
