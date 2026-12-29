using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Rendering;
using UnityEngine;
using UnityEngine.Rendering;

namespace Kit.EditorTools
{
    /// <summary>
    /// Leaves out shader variants the kit never switches on. URP's own stripping keeps every post-processing combination because a volume may be made at run time: 1,200 variants of one shader, minutes per build.
    /// Need one of these? Put its keyword in "keepKeywords" in kit.json.
    /// </summary>
    class StripShaders : IPreprocessShaders
    {
        static readonly string[] Never =
        {
            "_DISTORTION", "_BLOOM_LQ_DIRT", "_BLOOM_HQ_DIRT", "_TONEMAP_NEUTRAL", "_TONEMAP_AGX", "_ENABLE_ALPHA_OUTPUT", "HDR_COLORSPACE_CONVERSION", "HDR_ENCODING", "HDR_COLORSPACE_CONVERSION_AND_ENCODING", "HDR_INPUT", "_EASU_RCAS_AND_HDR_INPUT", "_RCAS", "_POINT_SAMPLING",   // lens distortion, lens dirt, other tone curves, HDR screens, FSR
            "DEBUG_DISPLAY", "LOD_FADE_CROSSFADE", "_DBUFFER_MRT1", "_DBUFFER_MRT2", "_DBUFFER_MRT3", "_WRITE_RENDERING_LAYERS", "_LIGHT_LAYERS", "_FOVEATED_RENDERING_NON_UNIFORM_RASTER", "APPLICATION_SPACE_WARP_MOTION_TRANSPARENT", "DOTS_INSTANCING_ON",
        };
        readonly HashSet<string> drop;
        public StripShaders() { var c = KitConfig.Load(); drop = new HashSet<string>(Never.Except(c.keepKeywords ?? new string[0])); }
        public int callbackOrder => 50;
        public void OnProcessShader(Shader shader, ShaderSnippetData snippet, IList<ShaderCompilerData> data)
        {
            for (int i = data.Count - 1; i >= 0; i--) foreach (var k in data[i].shaderKeywordSet.GetShaderKeywords()) if (drop.Contains(k.name)) { data.RemoveAt(i); break; }
        }
    }
}
