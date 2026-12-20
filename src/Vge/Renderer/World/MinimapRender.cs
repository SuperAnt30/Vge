using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Vge.Entity.Player;
using Vge.Renderer.Shaders;
using Vge.Util;
using WinGL.OpenGL;
using WinGL.Util;

namespace Vge.Renderer.World
{
    /// <summary>
    /// Мини-карта: мировая текстура 256×256 блоков, которая «прокручивается» (GL_REPEAT).
    /// По 14 чанков на стороне (224 пиксела на сторону + бордюр).
    /// При ходьбе в видеокарту уходят только новые и изменённые тайлы
    /// </summary>
    public class MinimapRender : IDisposable
    {
        /// <summary>
        /// Ячеек под чанки по одной оси и маска для индекса
        /// </summary>
        private const int _slots = 16;
        private const int _slotMask = _slots - 1;

        /// <summary>
        /// Какой чанк лежит в ячейке текстуры, и в каком виде: 0 — ничего, 1 — пусто, 2 — тайл
        /// </summary>
        private readonly ulong[] _slotChunk = new ulong[_slots * _slots];
        private readonly byte[] _slotState = new byte[_slots * _slots];

        /// <summary>
        /// Максимум точек (игроки, мобы) на карте
        /// </summary>
        public const int MaxPoints = 8;

        private readonly GL gl;
        private readonly uint _texture;
        private readonly uint _textureNotConnect;
        private readonly uint _vaoEmpty;

        /// <summary>
        /// Тайл для незагруженного чанка
        /// </summary>
        private readonly uint[] _tileEmpty = new uint[256];

        /// <summary>
        /// Точки на карте: x, y в координатах карты (-1..1), z — тип (индекс цвета)
        /// </summary>
        private readonly float[] _points = new float[MaxPoints * 3];
        private int _pointCount;

        private readonly PlayerClientOwner _player;

        private readonly uint _textureMinimap;

        public MinimapRender(GL gl, PlayerClientOwner player, uint textureMinimap)
        {
            this.gl = gl;
            _player = player;
            _textureMinimap = textureMinimap;

            Rand rand = new Rand(13);
            // Цвет не загруженного чанка
            for (int i = 0; i < 256; i++) 
            {
                uint c = (uint)(rand.NextFloat() * rand.NextFloat() * 128 + 64);
                if (rand.NextFloat() < .1f) c = 0;
                else if (c > 255) c = 128;
                _tileEmpty[i] = 0xFF000000 | (c << 16) | (c << 8) | c;
            }

            _texture = _InitTexture(false);
            _textureNotConnect = _InitTexture(true);

            uint[] id = new uint[1];
            gl.GenVertexArrays(1, id);
            _vaoEmpty = id[0];
        }


        private uint _InitTexture(bool not)
        {
            uint[] id = new uint[1];
            gl.GenTextures(1, id);
            uint texture = id[0];
            gl.BindTexture(GL.GL_TEXTURE_2D, texture);
            gl.TexImage2D(GL.GL_TEXTURE_2D, 0, GL.GL_RGBA8, 256, 256, 0,
                GL.GL_RGBA, GL.GL_UNSIGNED_BYTE, IntPtr.Zero);
            // Чёткие пиксели блоков и бесшовная прокрутка
            gl.TexParameter(GL.GL_TEXTURE_2D, GL.GL_TEXTURE_MIN_FILTER, GL.GL_NEAREST);
            gl.TexParameter(GL.GL_TEXTURE_2D, GL.GL_TEXTURE_MAG_FILTER, GL.GL_NEAREST);
            gl.TexParameter(GL.GL_TEXTURE_2D, GL.GL_TEXTURE_WRAP_S, GL.GL_REPEAT);
            gl.TexParameter(GL.GL_TEXTURE_2D, GL.GL_TEXTURE_WRAP_T, GL.GL_REPEAT);

            if (not)
            {
                for (int cx = -7; cx <= 8; cx++)
                {
                    for (int cz = -7; cz <= 8; cz++)
                    {
                        _Upload(cx, cz, _tileEmpty);
                    }
                }
            }

            gl.BindTexture(GL.GL_TEXTURE_2D, 0);

            return texture;
        }

        /// <summary>
        /// Обновить тайлы вокруг игрока. Вызывать раз в кадр или в такт, в основном потоке
        /// </summary>
        public void Update()
        {
            int bx = (int)Math.Floor(_player.PosX);
            int bz = (int)Math.Floor(_player.PosZ);
            int r = 113;// (int)Math.Ceiling(Radius) + 1;
            int cx0 = (bx - r) >> 4, cx1 = (bx + r) >> 4;
            int cz0 = (bz - r) >> 4, cz1 = (bz + r) >> 4;

            int countCircles = Ce.OverviewCirclesMinimap.Length; // должно быть 341 радиус 10

            // Биндинг текстур если требуется
            gl.BindTexture(GL.GL_TEXTURE_2D, _texture);

            int i, cx, cz;
            int countChunk = _player.OverviewCircles.Count;
            if (countChunk > countCircles) countChunk = countCircles; // Круг 10 чанков, чтоб зацепить углы квадрата
            ChunkRender chunkRender;
            for (i = 0; i < countChunk; i++)
            {
                chunkRender = _player.OverviewCircles[i];
                if (chunkRender != null && chunkRender.IsChunkPresent)
                {
                    cx = chunkRender.X;
                    cz = chunkRender.Y;
                    if (cx >= cx0 && cx <= cx1
                        && cz >= cz0 && cz <= cz1)
                    {
                        int slot = (cx & _slotMask) | ((cz & _slotMask) * _slots);

                        bool slotOk = _slotChunk[slot] == chunkRender.KeyCash && _slotState[slot] == 2;
                        bool needBuild = !chunkRender.HasMap || chunkRender.IsMapModified;
                        if (slotOk && !needBuild) continue;

                        if (chunkRender.HasMap)
                        {
                            _Upload(cx, cz, chunkRender.MapColors);
                            _slotChunk[slot] = chunkRender.KeyCash;
                            _slotState[slot] = 2;
                        }
                        else
                        {
                            _Upload(cx, cz, _tileEmpty);
                            _slotChunk[slot] = chunkRender.KeyCash;
                            _slotState[slot] = 1;
                        }
                    }
                }
            }

            if (countChunk < countCircles)
            {
                // Надо пройтись и затемнить те чанки которые не в обзоре
                Vector3i vec;
                int cxp = bx >> 4;
                int czp = bz >> 4;
                for (i = countChunk; i < countCircles; i++)
                {
                    vec = Ce.OverviewCirclesMinimap[i];
                    cx = vec.X + cxp;
                    cz = vec.Y + czp;
                    if (cx >= cx0 && cx <= cx1
                       && cz >= cz0 && cz <= cz1)
                    {
                        int slot = (cx & _slotMask) | ((cz & _slotMask) * _slots);
                        ulong key = Conv.ChunkXyToIndex(cx, cz);
                        if (_slotChunk[slot] == key) continue;

                        _Upload(cx, cz, _tileEmpty);
                        _slotChunk[slot] = key;
                        _slotState[slot] = 1;
                    }
                }
            }

            gl.BindTexture(GL.GL_TEXTURE_2D, 0);
        }

        /// <summary>
        /// Начать список точек на кадр
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void ClearPoints() => _pointCount = 0;

        /// <summary>
        /// Количество точек
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int GetPointCount() => _pointCount;

        /// <summary>
        /// Получить точку по интексу
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vector3 GetPount(int index)
        {
            int i = index * 3;
            return new Vector3(_points[i], _points[i + 1], _points[i + 2]);
        }

        /// <summary>
        /// Добавить точку (игрок, моб) по смещению от игрока в блоках.
        /// Точки за пределами карты прижимаются к краю — видно направление
        /// </summary>
        /// <param name="type">Индекс цвета точки в шейдере (0..3)</param>
        public void AddPoint(float dx, float dz, int type)
        {
            if (_pointCount >= MaxPoints) return;
            Vector2 vec = GetPoint(dx, dz);
            int i = _pointCount * 3;
            _points[i] = vec.X;
            _points[i + 1] = vec.Y;
            _points[i + 2] = type;
            _pointCount++;
        }

        /// <summary>
        /// Добавить точку (игрок, моб) по смещению от игрока в блоках.
        /// Точки за пределами карты прижимаются к краю — видно направление
        /// </summary>
        public Vector2 GetPoint(float dx, float dz)
            => GetPoint(dx, dz, _player.PosFrameX, _player.PosFrameZ);

        /// <summary>
        /// Добавить точку (игрок, моб) по смещению от игрока в блоках.
        /// Точки за пределами карты прижимаются к краю — видно направление
        /// </summary>
        public static Vector2 GetPoint(float dx, float dz, float posX, float posZ)
        {
            dx -= posX;
            dz -= posZ;
            float x = dx / 112f;
            float z = dz / -112f;
            float m = Mth.Max(Mth.Abs(x), Mth.Abs(z));
            if (m > .94f)
            {
                x = x / m * .94f;
                z = z / m * .94f;
            }
            return new Vector2(x, z);
        }

        /// <summary>
        /// Нарисовать карту 
        /// </summary>
        public void Draw(ShaderMinimap shader, TextureMap texture)
        {
            shader.Bind();
            shader.SetUniform1("u_map", 0);
            shader.SetUniform1("u_frame", 1);

            shader.SetUniform1("u_noPower", _player.Navigator.NoPower ? 1 : 0);
            shader.SetUniform1("u_noConnect", _player.Navigator.NoConnect ? 1 : 0);

            float size = 256 * Gi.Si; // 224
            shader.SetUniform4("u_rect", Gi.Width - size, 0, size, size);
            shader.SetUniform2("u_screen", Gi.Width, Gi.Height);

            if (!_player.Navigator.NoConnect && !_player.Navigator.NoPower)
            {
                shader.SetUniform2("u_center", _player.PosFrameX, _player.PosFrameZ);
                shader.SetUniform1("u_yaw", _player.RotationFrameYaw);
                shader.SetUniform1("u_pointCount", _pointCount);
                shader.SetUniform3v("u_points", _points, 8);
            }

            texture.BindTexture(_textureMinimap, 1);
            BindTexture();
            gl.BindVertexArray(_vaoEmpty);
            gl.DrawArrays(GL.GL_TRIANGLE_STRIP, 0, 4);
            
            gl.BindVertexArray(0);
        }

        /// <summary>
        /// Запустить текстуру карты
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void BindTexture()
        {
            gl.ActiveTexture(GL.GL_TEXTURE0);
            gl.BindTexture(GL.GL_TEXTURE_2D, _player.Navigator.NoConnect ? _textureNotConnect : _texture);
        }

        /// <summary>
        /// Загрузить тайл 16×16 в его ячейку текстуры
        /// </summary>
        private void _Upload(int cx, int cz, uint[] colors)
        {
            GCHandle handle = GCHandle.Alloc(colors, GCHandleType.Pinned);
            try
            {
                gl.TexSubImage2D(GL.GL_TEXTURE_2D, 0, (cx & _slotMask) << 4, (cz & _slotMask) << 4, 16, 16,
                    GL.GL_RGBA, GL.GL_UNSIGNED_BYTE, handle.AddrOfPinnedObject());
            }
            finally
            {
                handle.Free();
            }
        }

        public void Dispose()
        {
            gl.DeleteTextures(2, new uint[] { _texture, _textureNotConnect });
            gl.DeleteVertexArrays(1, new uint[] { _vaoEmpty });
        }
    }
}
