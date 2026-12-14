using WinGL.OpenGL;

namespace Vge.Renderer.Mesh
{
    /// <summary>
    /// Объект сетки для 2д gui с цветом
    /// </summary>
    public class MeshGuiColor : MeshBase
    {
        public MeshGuiColor(GL gl, uint typeDraw = GL.GL_STATIC_DRAW) : base(gl) 
            => _typeDraw = typeDraw;

        protected override void _InitAtributs()
            => _InitAtributs(new int[] { 2, 2, 4 });

        /// <summary>
        /// Перезаписать полигоны, не создавая и не меняя длинну одной точки
        /// </summary>
        public void Reload(float[] vertices, int count)
        {
            _countVertices = count / _vertexSize;
            _gl.BindVertexArray(_vao);
            _gl.BindBuffer(GL.GL_ARRAY_BUFFER, _vbo);
            _gl.BufferData(GL.GL_ARRAY_BUFFER, count, vertices, _typeDraw);
            _gl.BindBuffer(GL.GL_ELEMENT_ARRAY_BUFFER, _ebo);
            _gl.BufferData(GL.GL_ELEMENT_ARRAY_BUFFER, _QuadIndices(), _typeDraw);
        }
    }
}
