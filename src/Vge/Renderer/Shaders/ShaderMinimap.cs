using System.Collections.Generic;
using Vge.Util;
using WinGL.OpenGL;

namespace Vge.Renderer.Shaders
{
    public class ShaderMinimap : ShaderProgram
    {
        public ShaderMinimap(GL gl)
        {
            this.gl = gl;
            string vsh = FileAssets.ReadStringToShader("Minimap.vsh");
            string fsh = FileAssets.ReadStringToShader("Minimap.fsh");

            Create("Minimap", vsh, fsh,
                new Dictionary<uint, string> { });
        }
    }
}
