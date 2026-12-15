using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Vge.Renderer.Font;
using Vge.Renderer.Shaders;
using Vge.Renderer.World;
using Vge.Util;
using WinGL.OpenGL;

namespace Vge.Renderer
{
    /// <summary>
    /// Основной класс рендера, он же клиентский основной объект
    /// Есть возможность мода
    /// </summary>
    public class RenderMain : Warp
    {
        /// <summary>
        /// Основной шрифт
        /// </summary>
        public FontBase FontMain { get; private set; }
        /// <summary>
        /// Текстурная карта освещения
        /// </summary>
        public TextureLightMap LightMap { get; protected set; }

        /// <summary>
        /// Объект текстур
        /// </summary>
        public readonly TextureMap Texture;
        /// <summary>
        /// Переменные индексов текстур GUI
        /// </summary>
        protected TextureIndex _textureIndex;

        /// <summary>
        /// Шейдоры для GUI цветных текстур без смещения
        /// </summary>
        public readonly ShaderGuiColor ShGuiColor;
        /// <summary>
        /// Шейдоры для GUI линий с альфа цветом
        /// </summary>
        public readonly ShaderGuiLine ShGuiLine;
        /// <summary>
        /// Шейдоры для 3d линий с альфа цветом
        /// </summary>
        public readonly ShaderLine ShLine;
        /// <summary>
        /// Шейдора для сущностей
        /// </summary>
        public readonly ShadersEntity ShsEntity;
        /// <summary>
        /// Шейдора для блоков
        /// </summary>
        public readonly ShadersBlocks ShsBlocks;
        /// <summary>
        /// Шейдоры для пост обработки
        /// </summary>
        public readonly ShaderPostProcess ShPost;
        /// <summary>
        /// Шейдоры для миникарты
        /// </summary>
        public readonly ShaderMinimap ShMinimap;

        /// <summary>
        /// Время выполнения кадра
        /// </summary>
        private float _speedFrameAll;
        /// <summary>
        /// Время выполнения такта
        /// </summary>
        private float _speedTickAll;
        /// <summary>
        /// Максимальное время выполнения такта
        /// </summary>
        private float _speedTickMax;
        /// <summary>
        /// Счётчик времени кратно секундам в мс
        /// </summary>
        private long _timeSecond;
        /// <summary>
        /// Количество фпс
        /// </summary>
        private int _fps;
        /// <summary>
        /// Количество тпс
        /// </summary>
        private int _tps;
        /// <summary>
        /// Время перед начало прорисовки кадра
        /// </summary>
        private long _timeBegin;

        public RenderMain(WindowMain window) : base(window)
        {
            Texture = new TextureMap(gl);
            ShGuiColor = new ShaderGuiColor(gl, "GuiColor");
            ShGuiLine = new ShaderGuiLine(gl);
            ShLine = new ShaderLine(gl);
            ShPost = new ShaderPostProcess(gl);
            ShMinimap = new ShaderMinimap(gl);
            ShsBlocks = new ShadersBlocks(gl, "BlocksLow", "BlocksHigh", "BlocksDepthMap");
            ShsEntity = new ShadersEntity(gl, "EntityGui", "EntityLow", "EntityHigh",
                "EntityItemLow", "EntityItemHigh", "EntityDepthMap");

            _Initialize();
        }

        /// <summary>
        /// Стартовая инициализация до загрузчика
        /// </summary>
        public void InitializeFirst()
        {
            _SetTextureSplash(Options.PathTextures + "Splash.png");
        }

        /// <summary>
        /// Инициализация различных библиотек
        /// </summary>
        protected virtual void _Initialize()
        {
            _textureIndex = new TextureIndex();
            LightMap = new TextureLightMap(gl);
        }

        public void Init()
        {
            ShsEntity.Init();
            ShsBlocks.Init();

            ShPost.Bind();
            ShPost.SetUniform1("u_color", Gi.ActiveTexturePostColor);
            ShPost.SetUniform1("u_depth", Gi.ActiveTexturePostDepth);
            ShPost.SetUniform2("u_near_far", Gi.Near, Gi.Far);
        }

        public override void Dispose()
        {
            ShGuiColor.Delete();
            ShGuiLine.Delete();
            ShLine.Delete();
            ShPost.Delete();
            ShMinimap.Delete();
            ShsBlocks.Dispose();
            ShsEntity.Dispose();
        }

        #region ShaderBind

        /// <summary>
        /// Получить массив матрицы для проецирования двумерных координат на экран
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float[] GetOrtho2D() => window.Ortho2D;

        /// <summary>
        /// Связать шейдер GuiLine
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void ShaderBindGuiLine()
        {
            ShGuiLine.Bind();
            ShGuiLine.SetUniformMatrix4("projview", window.Ortho2D);
        }

        /// <summary>
        /// Связать шейдер GuiLine
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void ShaderBindGuiLine(float posX, float posY)
        {
            ShGuiLine.Bind();
            ShGuiLine.SetUniformMatrix4("projview", window.Ortho2D);
            ShGuiLine.SetUniform2("pos", posX, posY);
        }

        /// <summary>
        /// Связать шейдер GuiColor
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void ShaderBindGuiColor()
        {
            ShGuiColor.Bind();
            ShGuiColor.SetUniformMatrix4("projview", window.Ortho2D);
        }

        /// <summary>
        /// Связать шейдер GuiColor
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void ShaderBindGuiColor(float posX, float posY)
        {
            ShGuiColor.Bind();
            ShGuiColor.SetUniformMatrix4("projview", window.Ortho2D);
            ShGuiColor.SetUniform2("pos", posX, posY);
        }

        /// <summary>
        /// Связать шейдер Line
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void ShaderBindLine(float[] view, float posX, float posY, float posZ, float alpha)
        {
            ShLine.Bind();
            ShLine.SetUniformMatrix4("view", view);
            ShLine.SetUniform3("pos", posX, posY, posZ);
            ShLine.SetUniform1("alpha", alpha);
        }

        /// <summary>
        /// Запуск шейдора для пост обработки
        /// </summary>
        /// <param name="time"></param>
        /// <param name="isEyeInWater">Находяться ли глаза в воде</param>
        public void ShaderBindPost(float time, bool isEyeInWater, float damageFlash)
        {
            ShPost.Bind();
            ShPost.SetUniform1("u_time", time);
            ShPost.SetUniform1("u_underwater", isEyeInWater ? 1 : 0);
            ShPost.SetUniform3("u_underwater_color", .1f, .3f, .55f);
            ShPost.SetUniform1("u_vignette", /*.35f +*/ damageFlash * 1.2f);
            ShPost.SetUniform3("u_vignette_color", .6f, 0f, 0f);
        }

        #endregion

        #region TextureSplash

        /// <summary>
        /// Запустить текстуру заставки
        /// </summary>
        public void BindTextureSplash()
        {
            if (_textureIndex.Splash != 0)
            {
                Texture.BindTexture(_textureIndex.Splash);
            }
        }
        /// <summary>
        /// Удалить текстуру заставки
        /// </summary>
        public void DeleteTextureSplash()
        {
            Texture.DeleteTexture(_textureIndex.Splash);
            _textureIndex.Splash = 0;
        }

        /// <summary>
        /// Задать текстуру заставки
        /// </summary>
        private void _SetTextureSplash(string fileName)
            => _textureIndex.Splash = Texture.SetTexture(BufferedFileImage.FileToBufferedImage(fileName));

        #endregion

        #region Texture

        /// <summary>
        /// Запустить текстуру основного виджета
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void BindTextureWidgets() => Texture.BindTexture(_textureIndex.Widgets);

        /// <summary>
        /// Запустить текстуру частичек
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void BindTextureParticles() => Texture.BindTexture(_textureIndex.Particles);

        /// <summary>
        /// Создать текстуру основного шрифта
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void CreateTextureFontMain(BufferedImage buffered) => FontMain = new FontBase(buffered, 1, this);

        #endregion

        /// <summary>
        /// На финише загрузка в основном потоке
        /// </summary>
        /// <param name="buffereds">буфер всех текстур для биндинга</param>
        public virtual void AtFinishLoading(Dictionary<string, BufferedImage> buffereds)
        {
            if (buffereds.ContainsKey(EnumTexture.FontMain.ToString()))
            {
                FontMain.CreateMesh(gl, Texture.SetTexture(buffereds[EnumTexture.FontMain.ToString()]));
            }
            if (buffereds.ContainsKey(EnumTexture.Widgets.ToString()))
            {
                _textureIndex.Widgets = Texture.SetTexture(buffereds[EnumTexture.Widgets.ToString()]);
            }
            if (buffereds.ContainsKey(EnumTexture.Particles.ToString()))
            {
                _textureIndex.Particles = Texture.SetTexture(buffereds[EnumTexture.Particles.ToString()]);
            }
        }

        /// <summary>
        /// Отключаем запись в буфер глубины и контроль глубины, для Gui
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void DepthOff()
        {
            gl.Disable(GL.GL_DEPTH_TEST);
            gl.DepthMask(0); // GL_FALSE
        }

        /// <summary>
        /// Включаем запись в буфер глубины и контроль глубины, после Gui
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void DepthOn()
        {
            gl.Enable(GL.GL_DEPTH_TEST);
            gl.DepthMask(1); // GL_TRUE
        }

        #region Draw

        public virtual void DrawBegin()
        {
            _fps++;
            Debug.MeshCount = 0;
            _timeBegin = window.TimeTicks();
        }

        /// <summary>
        /// После прорисовки каждого кадра OpenGL
        /// </summary>
        public virtual void DrawEnd()
        {
            // Перерасчёт кадров раз в секунду, и среднее время прорисовки кадра
            if (Ce.IsDebugDraw)
            {
                if (window.Time() >= _timeSecond)
                {
                    int countChunk = Debug.CountUpdateChunck;
                    Debug.CountUpdateChunck = 0;
                    int countChunkAlpha = Debug.CountUpdateChunckAlpha;
                    Debug.CountUpdateChunckAlpha = 0;
                    float speedTick = 0;
                    if (_tps > 0) speedTick = _speedTickAll / _tps;
                    window.debug.SetTpsFps(_fps, _speedFrameAll / _fps, _tps, speedTick, _speedTickMax,
                        countChunk, countChunkAlpha);

                    _speedTickMax = 0;
                    _timeSecond += 1000;
                    _speedFrameAll = 0;
                    _speedTickAll = 0;
                    _fps = 0;
                    _tps = 0;
                }
                float timeFrame = (float)(window.TimeTicks() - _timeBegin) / Ticker.TimerFrequency;
                _speedFrameAll += timeFrame;
                Debug.FrizFps += timeFrame < 4 ? "." : timeFrame < 8 ? "," : timeFrame < 17 ? ":" : "|";
                if (Debug.FrizFps.Length > 240) Debug.FrizFps = Debug.FrizFps.Substring(1);
                //System.Console.Write(" MX:");
                //if (timeFrame > 8)
                //{
                //    System.Console.WriteLine(timeFrame);
                //}

                //_speedFrameAll += (float)(window.TimeTicks() - _timeBegin) / Ticker.TimerFrequency;
            }
        }

        /// <summary>
        /// Время выполнения такта в мс
        /// </summary>
        public void SetExecutionTime(float time)
        {
            _speedTickAll += time;
            if (time > _speedTickMax) _speedTickMax = time;
            _tps++;
        }

        #endregion
    }
}
