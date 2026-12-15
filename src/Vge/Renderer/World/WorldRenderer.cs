using System;
using System.Diagnostics;
using System.Threading;
using Vge.Games;
using Vge.Realms;
using Vge.Renderer.World.Entity;
using Vge.Util;
using Vge.World.Block;
using Vge.World.Environment;
using WinGL.OpenGL;
using WinGL.Util;

namespace Vge.Renderer.World
{
    /// <summary>
    /// Объект рендера мира, блоки, сущности
    /// </summary>
    public class WorldRenderer : WarpRenderer
    {
        /// <summary>
        /// Объект рендера всех сущностей
        /// </summary>
        public readonly EntitiesRenderer Entities;
        /// <summary>
        /// Объект рендера всех частичек
        /// </summary>
        public ParticlesRenderer Particles { get; private set; }
        /// <summary>
        /// Объект отвечает за всенаправленных карт теней
        /// </summary>
        public readonly ShadowMapping Shadow;

        /// <summary>
        /// Объект OpenGL для элемента управления
        /// </summary>
        private readonly GL gl;

        /// <summary>
        /// Флаг потока рендера чанков
        /// </summary>
        private volatile bool _flagRenderLoopRunning = false;
        /// <summary>
        /// Массив очередей чанков для рендера
        /// </summary>
        private readonly DoubleList<ChunkRender> _renderQueues = new DoubleList<ChunkRender>();
        /// <summary>
        /// Массив очередей чанков для рендера альфа
        /// </summary>
        private readonly DoubleList<ChunkRender> _renderAlphaQueues = new DoubleList<ChunkRender>();
        /// <summary>
        /// Массив чанков для прорисовки
        /// </summary>
        private readonly ArrayFast<ChunkRender> _arrayChunkRender;
        /// <summary>
        /// Объект-событие
        /// </summary>
        private readonly AutoResetEvent _waitHandler = new AutoResetEvent(true);
        /// <summary>
        /// Рендер курсоров
        /// </summary>
        private readonly CursorRender _cursorRender;
        /// <summary>
        /// Рендер неба
        /// </summary>
        private SkyRender _skyRender;

        /// <summary>
        /// Желаемый размер партии рендера чанков
        /// </summary>
        private byte _desiredBatchSize = Ce.MinDesiredBatchSize;
        /// <summary>
        /// Время мс на рендера чанков
        /// </summary>
        private int _batchChunksTime;
        /// <summary>
        /// Обзор в блоках
        /// </summary>
        public int OverviewBlock = 32;

        /// <summary>
        /// Цвет неба
        /// </summary>
        public Vector3 ColorSky = new Vector3(0);
        /// <summary>
        /// Цвет тумана
        /// </summary>
        public Vector3 ColorFog = new Vector3(0);

        /// <summary>
        /// Запущен ли мир для прорисовки
        /// </summary>
        private bool _isWorldDrawRun;
        /// <summary>
        /// Остановка мира
        /// </summary>
        private bool _isWorldDrawStopping;
        /// <summary>
        /// Объект отвечает за постобработку
        /// </summary>
        private readonly PostProcess _post;

        public WorldRenderer(GameBase game) : base(game)
        {
            gl = GetOpenGL();
            _arrayChunkRender = new ArrayFast<ChunkRender>(Ce.OverviewCircles.Length);
            _cursorRender = new CursorRender(game.Player, this);
            Entities = new EntitiesRenderer(game, _arrayChunkRender);
            Particles = new ParticlesRenderer(game);
            Shadow = new ShadowMapping(gl);
            _post = new PostProcess(gl);
            _post.Resize(Gi.Width, Gi.Height);

#if DEBUG
            Console.WriteLine("_construct WorldRenderer");
#endif
        }

        /// <summary>
        /// Игра запущена, всё загружено из библиотек
        /// </summary>
        public void GameStarting()
        {
            Entities.GameStarting();

            Shadow.Init();
            Render.Init();

            // Для отладки карта теней
            Shadow.InitDebug();

#if DEBUG
            Console.WriteLine("_function WorldRenderer.GameStarting");
#endif
        }

        /// <summary>
        /// Изменён обзор чанков
        /// </summary>
        public void ModifyOverviewChunk()
        { 
            _arrayChunkRender.Resize(Ce.OverviewCircles.Length);
            OverviewBlock = _game.Player.OverviewChunk * 16;
            _skyRender?.ModifyOverviewChunk(OverviewBlock);
        }

        /// <summary>
        /// Изменено качество графики, тень
        /// </summary>
        public void ModifyShadow()
        {
            Shadow.ReloadInit();
            Render.ShsEntity.UpdateOptions();
            Render.ShsBlocks.UpdateOptions();
        }

        /// <summary>
        /// Изменено количество частичек
        /// </summary>
        public void ModifyParticles()
        {
            Particles.Dispose();
            Particles = new ParticlesRenderer(_game);
        }

        /// <summary>
        /// Перезапуск мира
        /// </summary>
        public void RespawnInWorld()
        {
            Particles.Clear();
            _cursorRender.SetHeightChunks(_game.World.ChunkPr.Settings.NumberBlocks);
        }

        /// <summary>
        /// Смена видимости курсора чанка
        /// </summary>
        public void ChunkCursorHiddenShow() => _cursorRender.ChunkCursorHiddenShow();

        /// <summary>
        /// Смена видимости хитбокса сущностей
        /// </summary>
        public void HitboxEntitiesHiddenShow() => Entities.IsHitBox = !Entities.IsHitBox;

        #region Поток рендера

        /// <summary>
        /// Поток рендера чанков
        /// </summary>
        private void _RenderLoop()
        {
            Stopwatch stopwatch = new Stopwatch();
            stopwatch.Start();
            long timeBegin;
            int quantity;
            while (_flagRenderLoopRunning)
            {
                // Alpha
                if (_renderAlphaQueues.CountForward > 0)
                {
                    _RenderQueues(false, _renderAlphaQueues);
                }

                timeBegin = stopwatch.ElapsedMilliseconds;

                if (_renderQueues.CountForward > 0)
                {
                    quantity = _RenderQueues(true, _renderQueues);

                    //"WR dbs:" + _desiredBatchSize + "|" + _batchChunksTime + "mc";
                    _batchChunksTime = (int)(stopwatch.ElapsedMilliseconds - timeBegin);
                    _desiredBatchSize = Sundry.RecommendedQuantityBatch(_batchChunksTime,
                        quantity, _desiredBatchSize, Ce.MaxDesiredBatchSize, Ce.TickTime * 2);
                }
                // Ожидаем сигнала
                _waitHandler.WaitOne();
            }
        }

        /// <summary>
        /// Запуск рендера чанка из очередей в отдельном потоке
        /// </summary>
        /// <param name="isDense">Флаг сплошных блоков</param>
        /// <param name="list">Список очередей</param>
        private int _RenderQueues(bool isDense, DoubleList<ChunkRender> list)
        {
            int count, i;
            ChunkRender chunkRender;
            list.Step();
            count = list.CountBackward;
            for (i = 0; i < count; i++)
            {
                chunkRender = list.GetNext();
                if (isDense)
                {
                    chunkRender.Render();
                }
                else
                {
                    chunkRender.RenderAlpha();
                }
                chunkRender.ClearBufferChunks();
                if (!_flagRenderLoopRunning) break;
            }
            list.ClearBackward();

            return count;
        }

        #endregion

        /// <summary>
        /// Запускается мир, возможно смена миров
        /// </summary>
        public void Starting()
        {
            // Запускаем отдельный поток для рендера
            _flagRenderLoopRunning = true;
            Thread myThread = new Thread(_RenderLoop) { 
                Name = "WorldRender",
                IsBackground = true
            };
            myThread.Start();
        }

        /// <summary>
        /// Останавливаем мир, НЕ смена миров
        /// </summary>
        public void Stopping() 
        {
            _flagRenderLoopRunning = false;
            // Сигнализируем, что waitHandler в сигнальном состоянии
            _waitHandler.Set();
#if DEBUG
            Console.WriteLine("_function WorldRender.Stopping");
#endif
        }

        /// <summary>
        /// Изменён размер окна
        /// </summary>
        public void OnResized(int width, int height)
        {
            _post.Resize(width, height);
        }

        /// <summary>
        /// Игровой такт
        /// </summary>
        /// <param name="deltaTime">Дельта последнего тика в mc</param>
        public override void OnTick(float deltaTime)
        {
            //Render.LightMap.Update(_game.World.Settings.HasNoSky, Glm.Cos(_game.TickCounter * .01f), .24f );
            //0.5f, .1f); // sunLight, MvkStatic.LightMoonPhase[World.GetIndexMoonPhase()]);
            if (_game.World.Settings != null)
            {
                Render.LightMap.Update(_game.World.Settings);
            }

            // Физика частичек, и их жизнь
            Particles.OnTick(deltaTime);

            // Считаем вектор, матрицы и прочее из календаря
            _GenVectorLightCalendar();

            _skyRender?.Update();
            // Debug.Text = Gi.ViewLightDir.ToString();
        }

#if DEBUG
        private bool _flagDrawDebug;
#endif
        /// <summary>
        /// Метод для прорисовки кадра
        /// </summary>
        /// <param name="timeIndex">коэффициент времени от прошлого TPS клиента в диапазоне 0 .. 1</param>
        public override void Draw(float timeIndex)
        {
            if (_isWorldDrawRun)
            {
                bool post = Options.PostProcess;
                if (post && !_post.IsReady) post = false;

#if DEBUG
                if (!_flagDrawDebug)
                {
                    Console.WriteLine("_function WorldRenderer.Draw");
                    _flagDrawDebug = true;
                }
#endif
                if (_game.World.Settings != null) // Если в Draw то нужна проверка на отсутствие налл
                {
                    _game.World.Settings.Environment.UpdateFrame(timeIndex);
                }

                // Обновить кадр основного игрока, камера и прочее
                _game.Player.UpdateFrame(timeIndex);

                // Биндим чанки вокселей и готовим массив чанков
                // В игровом такте нельзя, так-как кадр чаще, при резком вращении, видны фантомы не загруженных чанков 18.11.2025
                _BindChunkVoxel();

                Entities.UpdateMatrix(timeIndex);

                // Буфер есть работаем дальше
                if (Shadow.RenderSceneBegin())
                {
                    // --- Начало сцены ТЕНЕЙ

                    // Рисуем воксели сплошных и уникальных блоков
                    // gl.Enable(GL.GL_CULL_FACE);
                    //gl.Disable(GL.GL_CULL_FACE);
                    // gl.CullFace(GL.GL_BACK);
                    _DrawVoxelDenseDepthMap(timeIndex);
                    // gl.CullFace(GL.GL_BACK);
                    // Сущности
                    Entities.DrawDepthMap(timeIndex);
                    // Частички, нужны ли в тени ?
                    //Particles.DrawDepthMap(timeIndex);

                    // Облака
                    _skyRender.DrawCloudsDepthMap(timeIndex);

                    // --- Конец сцены ТЕНЕЙ

                    // Меняем буфер экрана
                    if (!post)
                    {
                        gl.BindFramebuffer(GL.GL_FRAMEBUFFER, 0);
                        gl.Viewport(0, 0, Gi.Width, Gi.Height);
                    }
                }

                // Вместо экрана — во внеэкранный буфер
                if (post) _post.BeginScene();

                // --- Начало сцены
                gl.ClearColor(ColorFog.X, ColorFog.Y, ColorFog.Z, 1f);
                gl.Clear(GL.GL_COLOR_BUFFER_BIT | GL.GL_DEPTH_BUFFER_BIT);

                // Небо
                _skyRender.DrawSky(timeIndex);

                // Рисуем воксели сплошных и уникальных блоков
                _DrawVoxelDense(timeIndex);
                // Сущности
                Entities.Draw(timeIndex);
                // Рендер и прорисовка курсора если это необходимо
                _cursorRender.RenderDraw();
                // Прорисовка вид не с руки, а видим себя
                Entities.DrawOwner(timeIndex);
                // Частички
                Particles.Draw(timeIndex);
                
                // Облака и дождь
                _skyRender.DrawCloudsRain(timeIndex);

                // Рисуем воксели альфа
                _DrawVoxelAlpha();

                // Прорисовка руки
                Entities.DrawOwnerEye(timeIndex);

                // --- Конец сцены

                if (post)
                {
                    // Вывод на экран с эффектами
                    _post.EndScene();

                    Render.ShaderBindPost(
                        _game.World.GetTickCounter() + timeIndex,
                        _game.Player.InEyeWater,
                        _game.Player.DamageFlash(timeIndex)
                    );
                    _post.DrawScreen();
                }

                // Отладка на экране карта глубины для теней
                //Shadow.DrawQuadDebug(Render.GetOrtho2D());

                if (_isWorldDrawStopping)
                {
                    _WorldStoped();
                }
            }
        }

        /// <summary>
        /// Считаем вектор, матрицы и прочее из календаря
        /// </summary>
        private void _GenVectorLightCalendar()
        {
            if (_game.World.Settings != null) // Если в Draw то нужна проверка на отсутствие налл
            {
                IEnvironment environment = _game.World.Settings.Environment;
                Gi.ViewLightDir = environment.GetVectorLight();
                ColorSky = environment.GetColorSky();
                ColorFog = environment.GetColorFog();

                if (Options.Shadow)
                {
                    // Плавно исчезает тень для перехода день/ночь
                    float vdir = Mth.Abs(Gi.ViewLightDir.X);
                    if (vdir < .95f)
                    {
                        Gi.EntityBrightness = Gi.EntityBrightnessDefault;
                        Gi.BlockBrightness = Gi.BlockBrightnessDefault;
                    }
                    else
                    {
                        vdir = (1 - vdir) / .05f;
                        Gi.EntityBrightness = Gi.EntityBrightnessDefault * vdir;
                        Gi.BlockBrightness = Gi.BlockBrightnessDefault * vdir;
                    }

                    Vector3 vr = Glm.Cross(new Vector3(0, 1, 0), Gi.ViewLightDir);
                    Vector3 vu = Glm.Cross(Gi.ViewLightDir, vr);
                    int sosm = ShadowMapping.SizeOrthShadowMap;
                    Mat4 matrix = Glm.Ortho(-sosm, sosm, -sosm, sosm, -sosm * 4, sosm);
                    matrix.Multiply(Glm.LookAt(Gi.ViewLightDir, new Vector3(0, 0, 0), vu));
                    matrix.ConvArray(Gi.MatrixViewDepthMap);
                }
            }
        }

        /// <summary>
        /// Связывание чанки вокселей и готовим массив чанков
        /// </summary>
        private void _BindChunkVoxel()
        {
            _arrayChunkRender.Clear();
            int count = _game.Player.FrustumCulling.Count;
            ChunkRender chunkRender;
            int batchCount = 0;
            int batchCountAlpha = 0;
            for (int i = 0; i < count; i++)
            {
                chunkRender = _game.Player.FrustumCulling[i];
                if (chunkRender != null && chunkRender.IsChunkPresent)
                {
                    // Инициализация GL если это необходимо
                    chunkRender.InitGL();
                    // Можем ли мы в этом тике пополнять партию
                    if (batchCount < _desiredBatchSize)
                    {
                        // Проверяем надо ли рендер для чанка, и проверка загрузки рендера
                        if (chunkRender.IsModifiedRender && _renderQueues.CountBackward < 3)
                        {
                            // Проверяем занят ли чанк уже рендером
                            if (chunkRender.IsMeshDenseWait && chunkRender.IsMeshAlphaWait)
                            {
                                // Обновление рендера псевдочанка
                                Debug.CountUpdateChunck++;
                                batchCount++;
                                chunkRender.StartRendering();
                                chunkRender.UpBufferChunks();
                                _renderQueues.Add(chunkRender);
                            }
                        }
                        // Проверяем надо ли рендер для псевдо чанка, и проверка загрузки рендера
                        else if (chunkRender.IsModifiedRenderAlpha && _renderAlphaQueues.CountBackward < 4)
                        {
                            // Проверяем занят ли чанк уже рендером
                            if (chunkRender.IsMeshDenseWait && chunkRender.IsMeshAlphaWait)
                            {
                                // Обновление рендера псевдочанка
                                Debug.CountUpdateChunckAlpha++;
                                batchCountAlpha++;
                                chunkRender.StartRenderingAlpha();
                                chunkRender.UpBufferChunks();
                                _renderAlphaQueues.Add(chunkRender);
                            }
                        }
                    }

                    // Занести буфер сплошных блоков псевдо чанка если это требуется
                    if (chunkRender.IsMeshDenseBinding)
                    {
                        chunkRender.BindBufferDense();
                        chunkRender.MapModified();
                    }
                    // Занести буфер альфа блоков псевдо чанка если это требуется
                    if (chunkRender.IsMeshAlphaBinding) chunkRender.BindBufferAlpha();

                    _arrayChunkRender.Add(chunkRender);
                }
            }
            if (batchCount > 0 || batchCountAlpha > 0)
            {
                // Сигнализируем, что waitHandler в сигнальном состоянии
                _waitHandler.Set();
            }
        }
       
        /// <summary>
        /// Рисуем воксели сплошных и уникальных блоков для карты глубины
        /// </summary>
        private void _DrawVoxelDenseDepthMap(float timeIndex)
        {
            // Биндим шейдор для вокселей
            Render.ShsBlocks.BindUniformBeginDepthMap(
                _game.Player.PosFrameX, _game.Player.PosFrameY, _game.Player.PosFrameZ,
                (int)_game.World.GetTickCounter(), _game.World.Settings.Environment.GetWind());

            int count = _arrayChunkRender.Count;
            if (count > ShadowMapping.CountChunkShadowMap) count = ShadowMapping.CountChunkShadowMap;
            ChunkRender chunkRender;
            for (int i = 0; i < count; i++)
            {
                chunkRender = _arrayChunkRender[i];
                // Прорисовка сплошных блоков чанка
                if (chunkRender.NotNullMeshDense)
                {
                    Render.ShsBlocks.UniformDataChunk(chunkRender.CurrentChunkX << 4, chunkRender.CurrentChunkY << 4);
                    chunkRender.DrawDense();
                }
            }
        }

        /// <summary>
        /// Рисуем воксели сплошных и уникальных блоков
        /// </summary>
        private void _DrawVoxelDense(float timeIndex)
        {
            // Биндим шейдор для вокселей
            Render.ShsBlocks.BindUniformBegin(
                _game.Player.PosFrameX, _game.Player.PosFrameY, _game.Player.PosFrameZ,
                (int)_game.World.GetTickCounter(), _game.World.Settings.Environment.GetWind(), 
                OverviewBlock, ColorFog, 5);

            if (Debug.IsDrawVoxelLine)
            {
                gl.PolygonMode(GL.GL_FRONT_AND_BACK, GL.GL_LINE);
                gl.Disable(GL.GL_CULL_FACE);
            }
            else
            {
                gl.Enable(GL.GL_CULL_FACE);
                gl.PolygonMode(GL.GL_FRONT_AND_BACK, GL.GL_FILL);
            }

            int count = _arrayChunkRender.Count;
            ChunkRender chunkRender;
            for (int i = 0; i < count; i++)
            {
                chunkRender = _arrayChunkRender[i];
                // Прорисовка сплошных блоков чанка
                if (chunkRender.NotNullMeshDense)
                {
                    Render.ShsBlocks.UniformDataChunk(chunkRender.CurrentChunkX << 4, chunkRender.CurrentChunkY << 4);
                    chunkRender.DrawDense();
                }
            }

            if (Debug.IsDrawVoxelLine)
            {
                // Дебаг должен прорисовать текстуру по этому сетка тут не уместна
                gl.Enable(GL.GL_CULL_FACE);
                gl.PolygonMode(GL.GL_FRONT_AND_BACK, GL.GL_FILL);
            }
        }

        /// <summary>
        /// Прорисовка вокселей альфа цвета
        /// </summary>
        private void _DrawVoxelAlpha()
        {
            //gl.DepthMask(0); // Нельзя, так-как пробивает не прозрачный блок
            //gl.Enable(GL.GL_POLYGON_OFFSET_FILL);
            //gl.PolygonOffset(0.5f, 10f);// -3f, -3f);

            Render.ShsBlocks.Bind();

            int count = _arrayChunkRender.Count - 1;
            ChunkRender chunkRender;

            bool flagAlpha = true;
            // Пробегаем по всем чанкам которые видим FrustumCulling
            for (int i = count; i >= 0; i--)
            {
                if (flagAlpha && i < 9)
                {
                    flagAlpha = false;
                    gl.Enable(GL.GL_POLYGON_OFFSET_FILL);
                    gl.PolygonOffset(0.5f, -10f);
                }
                chunkRender = _arrayChunkRender[i];
                // Прорисовка альфа блоков псевдо чанка
                if (chunkRender.NotNullMeshAlpha)
                {
                    Render.ShsBlocks.UniformDataChunk(chunkRender.CurrentChunkX << 4, chunkRender.CurrentChunkY << 4);
                    chunkRender.DrawAlpha();
                }
            }

            gl.Disable(GL.GL_POLYGON_OFFSET_FILL);
            gl.PolygonOffset(0, 0);
        }

        /// <summary>
        /// Мир запущен, старт и смена мира
        /// </summary>
        public void WorldStarted(SkyRender skyRender)
        {
            _skyRender?.Dispose();
            _skyRender = skyRender;
            _isWorldDrawRun = true;
            _isWorldDrawStopping = false;
        }

        /// <summary>
        /// Инициализация в рендере мира настроек мира
        /// </summary>
        public void WorldRenderInitSetting()
        {
            _skyRender.InitSetting();
        }

        /// <summary>
        /// Мир останавливается, стоп и смена мира
        /// </summary>
        public void WorldStopping()
        {
            _isWorldDrawStopping = true;
        }

        /// <summary>
        /// Мир остановлен, стоп и смена мира
        /// </summary>
        private void _WorldStoped()
        {
            _isWorldDrawRun = false;
            _skyRender?.Dispose();
            _skyRender = null;
#if DEBUG
            _flagDrawDebug = false;
#endif
        }

        public override void Dispose()
        {
            BlocksReg.BlockItemAtlas.DeleteTexture(Render.Texture);
            Entities.Dispose();
            _cursorRender.Dispose();
            Shadow.Dispose();
            Particles.Dispose();
            _post.Dispose();
        }

        public override string ToString() => ChatStyle.Gray + ChatStyle.Bolb + "WorldRenderer " + ChatStyle.Reset
            + "LightDir: " + Gi.ViewLightDir + " "
            + Entities.ToString() + " " + Particles.ToString()
            + " dbs:" + _desiredBatchSize + "|" + _batchChunksTime + "mc";
    }
}
