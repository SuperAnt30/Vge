#version 330 core

// Квадрат карты без вершинного буфера: 4 вершины из gl_VertexID, GL_TRIANGLE_STRIP

uniform vec4 u_rect;    // x, y, ширина, высота в пикселях, от левого верхнего угла экрана
uniform vec2 u_screen;  // размер экрана в пикселях

out vec2 a_uv;          // -1..1, x вправо, y вверх

void main()
{
    vec2 c = vec2(gl_VertexID & 1, 1 - (gl_VertexID >> 1));
    vec2 px = u_rect.xy + c * u_rect.zw;
    gl_Position = vec4(px.x / u_screen.x * 2.0 - 1.0, 1.0 - px.y / u_screen.y * 2.0, 0.0, 1.0);
    a_uv = vec2(c.x * 2.0 - 1.0, 1.0 - c.y * 2.0);
}
