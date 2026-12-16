#version 330 core

in vec2 a_uv;                // -1..1 по всему виджету, x вправо, y вверх
out vec4 f_color;

uniform sampler2D u_map;     // мировая текстура карты, GL_REPEAT, GL_NEAREST
uniform sampler2D u_frame;   // атлас 256×128: слева рамка 128×128, справа значки 4×4 по 32×32

uniform vec2 u_center;       // позиция игрока в блоках (x, z)
uniform float u_yaw;      // направление взгляда в координатах карты

uniform int u_pointCount;
uniform vec4 u_points[16];   // xy — позиция на карте (-1..1), z — тип метки


// Значок i из правой половины атласа.
// local -1..1 внутри значка, y вверх; за пределами — прозрачно
vec4 icon(int i, vec2 local)
{
    if (abs(local.x) > 1.0 || abs(local.y) > 1.0) return vec4(0.0);
    vec2 cell = vec2(float(i & 15), float(i >> 3));
    // В картинке строки идут сверху вниз; min — чтобы на краю не взять пиксель соседа
    vec2 inCell = vec2(local.x * 0.5 + 0.5, 0.5 - local.y * 0.5);
    // 16 / 256 = 0.0625 по ширине, 16 / 128 = 0.125 по высоте
    vec2 uv = vec2(0.5 + (cell.x + inCell.x) * 0.03125, (cell.y + inCell.y) * 0.0625);
    return texture(u_frame, uv);
}

void main()
{
    vec4 color = vec4(0.0);

    // Координаты внутри окна карты (без рамки), -1..1
    vec2 m = a_uv / (1.0 - 2.0 * 0.0625);
    if (abs(m.x) <= 1.0 && abs(m.y) <= 1.0)
    {
        // Карта
        vec2 block = vec2(u_center.x + m.x * 112.0, u_center.y + m.y * -112.0);
        color = vec4(texture(u_map, block / 256.0).rgb, 1.0);

        // Метки: тип 0 -> значок 1, тип 1 -> значок 2 и так далее (значок 0 — стрелка)
        for (int i = 0; i < u_pointCount; i++)
        {
            vec4 ic = icon(int(u_points[i].z) + 1, (m - u_points[i].xy) / 0.07142857); // 16 / 224  u_iconSize);
            color.rgb = mix(color.rgb, ic.rgb, ic.a);
        }

        // Стрелка игрока в центре, повёрнута по взгляду
        vec2 f = normalize(vec2(sin(u_yaw), cos(u_yaw)));
        vec2 r = vec2(f.y, -f.x);
        vec4 ic = icon(0, vec2(dot(m, r), dot(m, f)) / 0.07142857); // 32 / 224 u_arrowSize);
        color.rgb = mix(color.rgb, ic.rgb, ic.a);
    }

    // Рамка поверх всего: левая половина атласа на весь виджет
    vec2 w = vec2(a_uv.x * 0.5 + 0.5, 0.5 - a_uv.y * 0.5);
    vec4 fr = texture(u_frame, vec2(w.x * 0.5, w.y));
    color.rgb = mix(color.rgb, fr.rgb, fr.a);
    color.a = max(color.a, fr.a);

    if (color.a < 0.01) discard;
    f_color = color;
}
