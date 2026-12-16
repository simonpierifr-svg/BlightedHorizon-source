using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace BlightedHorizon
{
    /// <summary>
    /// Passe plein écran du rendu arcade : copie d'abord l'image de la caméra (on ne peut pas lire et écrire
    /// le même tampon), puis applique le matériau qui lit cette copie (_ArcadeSource) et réécrit la caméra.
    /// </summary>
    public class ArcadeCustomPass : CustomPass
    {
        public Material material;
        RTHandle copy;
        static readonly int SourceId = Shader.PropertyToID("_ArcadeSource");

        protected override void Setup(ScriptableRenderContext renderContext, CommandBuffer cmd)
        {
            copy = RTHandles.Alloc(Vector2.one, TextureXR.slices, dimension: TextureXR.dimension,
                colorFormat: GraphicsFormat.R16G16B16A16_SFloat, useDynamicScale: true, name: "Copie arcade");
        }

        protected override void Execute(CustomPassContext ctx)
        {
            if (material == null || copy == null) return;
            CustomPassUtils.Copy(ctx, ctx.cameraColorBuffer, copy);
            ctx.propertyBlock.SetTexture(SourceId, copy);
            CoreUtils.SetRenderTarget(ctx.cmd, ctx.cameraColorBuffer, ClearFlag.None);
            CoreUtils.DrawFullScreen(ctx.cmd, material, ctx.propertyBlock, 0);
        }

        protected override void Cleanup()
        {
            copy?.Release();
            copy = null;
        }
    }
}
