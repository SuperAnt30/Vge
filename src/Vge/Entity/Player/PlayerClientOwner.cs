using System;
using System.Runtime.CompilerServices;
using Vge.Entity.Physics;
using Vge.Event;
using Vge.Games;
using Vge.Item;
using Vge.Navigator;
using Vge.Network.Packets.Client;
using Vge.Network.Packets.Server;
using Vge.Realms;
using Vge.Renderer;
using Vge.Renderer.World;
using Vge.Util;
using Vge.World;
using Vge.World.Block;
using Vge.World.Chunk;
using WinGL.Util;

namespace Vge.Entity.Player
{
    /// <summary>
    /// Объект игрока владельца, на клиенте
    /// </summary>
    public class PlayerClientOwner : PlayerClient
    {
        /// <summary>
        /// Для Pitch предел Пи 1.55, аналог 89гр
        /// </summary>
        public const float Pi89 = 1.55334303f;

        /// <summary>
        /// Объект кэш чата
        /// </summary>
        public readonly ChatList Chat;

        /// <summary>
        /// Массив всех видимых чанков 
        /// </summary>
        public readonly ListFast<ChunkRender> FrustumCulling = new ListFast<ChunkRender>();
        /// <summary>
        /// Массив всех чанков в дистанции
        /// </summary>
        public readonly ListFast<ChunkRender> OverviewCircles = new ListFast<ChunkRender>();

        /// <summary>
        /// Смещения вращение по оси Y в радианах, мышью до такта
        /// </summary>
        public float RotationYawBiasInput;
        /// <summary>
        /// Смещения вращение вверх вниз в радианах, мышью до такта
        /// </summary>
        public float RotationPitchBiasInput;

        /// <summary>
        /// Выбранный объект
        /// </summary>
        public readonly MovingObjectPosition MovingObject = new MovingObjectPosition();

        /// <summary>
        /// Плавное перемещение угла обзора
        /// </summary>
        public readonly SmoothFrame Fov;
        /// <summary>
        /// Плавное перемещение глаз, сел/встал
        /// </summary>
        public readonly SmoothFrame Eye;
        
        /// <summary>
        /// Позиция камеры в блоке для альфа, в зависимости от вида (с глаз, с зади, спереди)
        /// </summary>
        public Vector3i PositionAlphaBlock { get; private set; }

        /// <summary>
        /// Вид камеры
        /// </summary>
        public EnumViewCamera ViewCamera { get; private set; }

        /// <summary>
        /// Обект перемещений
        /// </summary>
        public MovementInput Movement => Physics.Movement;

        /// <summary>
        /// Текст причины смерти или окончании игры
        /// </summary>
        public string TextDeathOrFinish { get; private set; } = "";
        /// <summary>
        /// Находяться ли глаза в воде
        /// </summary>
        public bool InEyeWater { get; private set; }

        public readonly ViewBobbing Bobbing = new ViewBobbing();

        /// <summary>
        /// Навигатор
        /// </summary>
        public NavigatorManager Navigator { get; protected set; }

        /// <summary>
        /// Позиция камеры в чанке для альфа, в зависимости от вида (с глаз, с зади, спереди)
        /// </summary>
        private Vector3i _positionAlphaChunk;
        /// <summary>
        /// Позиция когда был запрос рендера для альфа блоков для малого смещения, в чанке
        /// </summary>
        private Vector3i _positionAlphaBlockPrev;
        /// <summary>
        /// Позиция когда был запрос рендера для альфа блоков для большого смещения, за пределами чанка
        /// </summary>
        private Vector3i _positionAlphaChunkPrev;

        /// <summary>
        /// Время запуска партии кусков
        /// </summary>
        private long _timeStartBatchChunks;
        /// <summary>
        /// Время мс на загрузку чанков
        /// </summary>
        private int _batchChunksTime;
        /// <summary>
        /// Количество на загрузку чанков
        /// </summary>
        private byte _batchChunksQuantity;
        /// <summary>
        /// Объект расчёта FrustumCulling
        /// </summary>
        private readonly Frustum _frustumCulling = new Frustum();
        /// <summary>
        /// Количество чанков в видимости камеры, незадействованных
        /// </summary>
        private int _countUnusedFrustumCulling;
        /// <summary>
        /// Количество тиков после последнего формирования FrustumCulling
        /// </summary>
        private int _countTickLastFrustumCulling;
        /// <summary>
        /// Высота для FrustumCulling
        /// </summary>
        private int _heightChinkFrustumCulling;
        /// <summary>
        /// Вектор луча
        /// </summary>
        private Vector3 _rayLook;
        /// <summary>
        /// Высота глаз с учётом итерполяции кадра
        /// </summary>
        private float _eyeFrame;

        /// <summary>
        /// Выбранная ячейка
        /// </summary>
        private byte _currentPlayerItem = 0;
        /// <summary>
        /// Обновить матрицы камеры
        /// </summary>
        private bool _updateCamera = true;
        /// <summary>
        /// Последнее время в мс запуска проигрывания семпла не удачной установки
        /// </summary>
        private long _lastTimePlaySampleNotCanPlacement;

        /// <summary>
        /// Запускать ли экран Вы умерли
        /// </summary>
        private bool _flagYouDiedScreen;

        /// <summary>
        /// Менеджер действий рук игрока 
        /// </summary>
        protected HandManager _handManager;

        public PlayerClientOwner(GameBase game) : base(game) // IndexEntity ещё не определён
        {
            Login = game.ToLoginPlayer();
            Token = game.ToTokenPlayer();
            Chat = new ChatList(Ce.ChatLineTimeLife, _game.Render.FontMain);
            Fov = new SmoothFrame(Options.FovFloat);
            _eyeFrame = SizeLiving.GetEye();
            Eye = new SmoothFrame(_eyeFrame);
            //_handAction = new HandActionQueue(this);
            //_handActionSecond = new HandActionQueue(this);
            _SetViewCamera(EnumViewCamera.Eye);

            _UpdateMatrixCamera(0);
        }

        /// <summary>
        /// Запуск мира
        /// </summary>
        public virtual void WorldStarting()
        {
            // Нельзя в конструкторе, так-как ещё сервер не подал таблицы id типов сущностей
            _InitIndexPlayer();

            // Нельзя в конструкторе, так-как мир ещё не создан
            //Physics = new PhysicsFly(_game.World.Collision, this);

            Physics = new PhysicsPlayer(_game.World.Collision, this);

            // Создание объекта рендера не в конструкторе, так-как там ещё не создан рендер мир
            InitRender(IndexEntity, _game.WorldRender.Entities);
        }

        #region Методы от Entity

        /// <summary>
        /// Высота глаз
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public override float GetEyeHeight() => _eyeFrame;

        /// <summary>
        /// Получить время в милисекундах
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        protected override long _Time() => _game.Time();

        #endregion

        #region Control (Mouse Key)

        /// <summary>
        /// Нажат или отпущен контрол
        /// </summary>
        /// <param name="index">Номер контрола</param>
        /// <param name="down">true - нажат, false - отпущен</param>
        public void Control(int index, bool down)
        {
            if (Options.ControlForward == index)
            {
                if (down) Movement.SetForward(Attributes.GetAgilityForward()); // Ловкость
                else Movement.SetForward(down);

                Physics.AwakenPhysics();
            }
            else if (Options.ControlBack == index)
            {
                Movement.SetBack(down);
                Physics.AwakenPhysics();
            }
            else if (Options.ControlStrafeLeft == index)
            {
                Movement.SetStrafeLeft(down);
                Physics.AwakenPhysics();
            }
            else if (Options.ControlStrafeRight == index)
            {
                Movement.SetStrafeRight(down);
                Physics.AwakenPhysics();
            }
            else if (Options.ControlJump == index)
            {
                Movement.SetJump(down);
                Physics.AwakenPhysics();
            }
            else if (Options.ControlSneak == index)
            {
                Movement.SetSneak(down);
                Physics.AwakenPhysics();
            }
            else if (Options.ControlSprinting == index)
            {
                Movement.SetSprinting(down);
                Physics.AwakenPhysics();
            }
            else if (Options.ControlHandAction == index)
            {
                _handManager.SetAction(down);
            }
            else if (Options.ControlHandSecond == index)
            {
                _handManager.SetSecond(down);
            }
        }
        
        /// <summary>
        /// Двойной клик пробела
        /// </summary>
        public void KeyDoubleClickSpace()
        {
            if (!NoClip && AllowFlying)
            {
                if (Physics is PhysicsPlayer)
                {
                    Physics = new PhysicsFly(_game.World.Collision, this);
                }
                else
                {
                    Physics = new PhysicsPlayer(_game.World.Collision, this);
                }
            }
        }

        /// <summary>
        /// Нажата ли клавиша шифт
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool IsKeyShift() => _game.Key.KeyShift;

        /// <summary>
        /// Изменение мыши
        /// </summary>
        /// <param name="centerBiasX">растояние по X от центра</param>
        /// <param name="centerBiasY">растояние по Y от центра</param>
        public void MouseMove(int centerBiasX, int centerBiasY)
        {
            if (centerBiasX != 0 || centerBiasY != 0)
            {
                // Чувствительность мыши
                float speedMouse = Options.MouseSensitivityFloat;
                // Определяем углы смещения
                RotationPitchBiasInput -= centerBiasY / (float)Gi.Height * speedMouse;
                RotationYawBiasInput += centerBiasX / (float)Gi.Width * speedMouse;
                // Пробуждать физику не надо! Cмещение Hitbox-а не было
            }
        }

        /// <summary>
        /// Остановить все инпуты
        /// </summary>
        public void ActionStop()
        {
            Movement.SetStop();
            _handManager.SetStop();

            Physics.AwakenPhysics();
            if (!_game.IsRunNet())
            {
                PosFrameX = PosPrevX = PosX;
                PosFrameY = PosPrevY = PosY;
                PosFrameZ = PosPrevZ = PosZ;
                RotationFrameYaw = RotationPrevYaw = RotationYaw;
                RotationFramePitch = RotationPrevPitch = RotationPitch;
                RotationYawBiasInput = RotationPitchBiasInput = 0;
            }

            // Задать анимацию
            Render.SetMovingFlags(Movement.Flags);
        }

        #endregion

        #region FrustumCulling Camera

        /// <summary>
        /// Клик изменения отладочной ортоганальной камеры
        /// </summary>
        public void DebugOrtoNext()
        {
            Gi.DebugOrtoNext();
            _SetViewCamera(Gi.IsDrawOrto ? EnumViewCamera.Back : EnumViewCamera.Eye);
            
        }

        /// <summary>
        /// Следующий вид камеры
        /// </summary>
        public void ViewCameraNext()
        {
            int count = Enum.GetValues(typeof(EnumViewCamera)).Length - 1;
            int value = (int)ViewCamera;
            value++;
            if (value > count) value = 0;
            _SetViewCamera((EnumViewCamera)value);
        }

        /// <summary>
        /// Задать вид камеры игрока
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private void _SetViewCamera(EnumViewCamera enumView)
        {
            ViewCamera = enumView;
            SolidHeadWithBody = ViewCamera == EnumViewCamera.Eye;
            _updateCamera = true;
        }

        /// <summary>
        /// Камера была изменена
        /// </summary>
        private void  _CameraHasBeenChanged(float timeIndex)
        {
            _UpdateMatrixCamera(timeIndex);
            _InitFrustumCulling();
        }

        /// <summary>
        /// Обновить матрицу камеры
        /// </summary>
        private void _UpdateMatrixCamera(float timeIndex)
        {
            Vector3 front = Glm.Ray(RotationFrameYaw, RotationFramePitch);
            //Vector3 up = new Vector3(0, 1, 0);
            Vector3 pos = new Vector3(0, _eyeFrame, 0);
            _rayLook = front;

            if (ViewCamera == EnumViewCamera.Back)
            {
                // вид сзади
                pos = _GetPositionCamera(pos, front * -1f, 8); // 8
                
            }
            else if (ViewCamera == EnumViewCamera.Front)
            {
                // вид спереди
                pos = _GetPositionCamera(pos, front, 8); // 8
                front *= -1f;
            }

            Vector3 up = new Vector3(0, 1, 0);
            Bobbing.Enabled = ViewCamera == EnumViewCamera.Eye;
            Bobbing.Apply(ref front, ref up, timeIndex);

            //if (!ViewCameraEye)
            //{
            //    pos -= front * 4; // 5
            //    //Vector3 front2 = Glm.Ray(RotationFrameYaw, 0);
            //    //Vector3 right = Glm.Cross(front2, up);
            //    //pos += right * 2;
            //}
            //else
            //{
            //    Vector3 front2 = Glm.Ray(RotationFrameYaw, 0);
            //    pos += front2 * .2f;
            //    pos -= up * .1f;
            //}
            // Матрица Projection
            Mat4 matrix;
            if (Gi.IsDrawOrto)
            {
                int ort = Gi.ZoomDrawOrto * Gi.ZoomDrawOrto;
                int width = Gi.Width / ort;
                int height = Gi.Height / ort;
                matrix = Glm.Ortho(-width, width, -height, height, -500, 500);
            }
            else
            {
                matrix = Glm.PerspectiveFov(Fov.ValueFrame, Gi.Width, Gi.Height,
                   Gi.Near, Gi.Far);
            }
            // Матрица Look
            matrix.Multiply(Glm.LookAt(pos, pos + front, up));
            matrix.ConvArray(Gi.MatrixView);

            if (GetWorld() is WorldBase world)
            {
                BlockPos blockPos = new BlockPos(PosX + pos.X, PosY + pos.Y, PosZ + pos.Z);
                BlockState blockState = world.GetBlockState(blockPos);
                BlockBase block = blockState.GetBlock();

                InEyeWater = block.IsLiquidEye(blockState, PosY + pos.Y, blockPos, world);
            }

            // Матрица солнца, для тени
            //PosLight = new Vector3(32, 50, 0);
            //matrix = Glm.PerspectiveFov(Fov.ValueFrame, 1024, 1024, 0.01f, OverviewChunk * 22f);
            //matrix.Multiply(Glm.LookAt(PosLight, new Vector3(0, 0, 0), new Vector3(-1, 0, 0)));
        }

       

        /// <summary>
        /// Определить положение камеры, при виде сзади и спереди, проверка RayCast
        /// </summary>
        /// <param name="pos">позиция глаз</param>
        /// <param name="vec">направляющий вектор к расположению камеры</param>
        private Vector3 _GetPositionCamera(Vector3 pos, Vector3 vec, float dis)
        {
            if (!IsSpectator())
            {
                _game.World.Collision.RayCastBlock(PosX, PosY + GetEyeHeight(), PosZ, vec, dis, true);
                if (_game.World.Collision.MovingObject.IsBlock())
                {
                    return pos + vec * Glm.Distance(pos, _game.World.Collision.MovingObject.RayHit
                        + new Vector3(_game.World.Collision.MovingObject.Norm) * .5f
                        - new Vector3(PosX, PosY, PosZ));
                }
            }
            return pos + vec * dis;
        }

        /// <summary>
        /// Перерасчёт FrustumCulling
        /// </summary>
        private void _InitFrustumCulling()
        {
            _frustumCulling.Init(Gi.MatrixView);

            int chunkPosX = ChunkPositionX;
            int chunkPosZ = ChunkPositionZ;

            int i, xc, zc, xb, zb, x1, y1, z1, x2, y2, z2;
            ChunkRender chunk;
            Vector3i vec;
            ListFast<Vector2i> debug = Ce.IsDebugDrawChunks ? new ListFast<Vector2i>() : null;
            FrustumCulling.Clear();
            OverviewCircles.Clear();
            int countOC = Ce.OverviewCircles.Length;
            _countUnusedFrustumCulling = 0;
            _countTickLastFrustumCulling = 0;

            for (i = 0; i < countOC; i++)
            {
                vec = Ce.OverviewCircles[i];
                xc = vec.X;
                zc = vec.Y;
               
                xb = xc << 4;
                zb = zc << 4;

                x1 = xb - 15;
                y1 = -Mth.Floor(PosY);
                z1 = zb - 15;
                x2 = xb + 15;
                y2 = _heightChinkFrustumCulling + y1;
                z2 = zb + 15;

                if ((Options.Shadow && i < ShadowMapping.CountChunkShadowMap) 
                    || _frustumCulling.IsBoxInFrustum(x1, y1, z1, x2, y2, z2))
                {
                    chunk = _game.World.ChunkPrClient.GetChunkRender(xc + chunkPosX, zc + chunkPosZ);
                    if (chunk != null)
                    {
                        chunk.Distance = vec.Z;
                        FrustumCulling.Add(chunk);
                        OverviewCircles.Add(chunk);
                    }
                    else
                    {
                        _countUnusedFrustumCulling++;
                    }
                    if (Ce.IsDebugDrawChunks)
                    {
                        debug.Add(new Vector2i(xc + chunkPosX, zc + chunkPosZ));
                    }
                }
                else
                {
                    chunk = _game.World.ChunkPrClient.GetChunkRender(xc + chunkPosX, zc + chunkPosZ);
                    if (chunk != null)
                    {
                        chunk.Distance = vec.Z;
                        OverviewCircles.Add(chunk);
                    }
                }
            }
            if (Ce.IsDebugDrawChunks)
            {
                OnTagDebug(Debug.Key.FrustumCulling.ToString(), debug.ToArray());
            }
            Debug.CountMeshFC = FrustumCulling.Count;
        }

        /// <summary>
        /// Возвращает true, если прямоугольник находится внутри всех 6 плоскостей отсечения,
        /// в противном случае возвращает false.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool IsBoxInFrustum(EntityBase entity)
        {
            float w = entity.Size.GetWidth();
            float h = entity.Size.GetHeight();

            float x = entity.PosX - PosX;
            float y = entity.PosY - PosY;
            float z = entity.PosZ - PosZ;

            return _frustumCulling.IsBoxInFrustum(x - w, y, z - w, x + w, y + h, x + z);
        }

        /// <summary>
        /// Возвращает true, если точка находится внутри всех 6 плоскостей отсечения,
        /// в противном случае возвращает false.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool IsPointInFrustum(float x, float y, float z) 
            => _frustumCulling.IsPointInFrustum(x - PosX, y - PosY, z - PosZ);

        /// <summary>
        /// Помечаем на перерендер всех чанков в округ игрока
        /// </summary>
        public void RerenderAllChunks()
        {
            int countOC = Ce.OverviewCircles.Length;

            int chunkPosX = ChunkPositionX;
            int chunkPosZ = ChunkPositionZ;

            int i, xc, zc, y1, y2;
            y2 = _game.World.ChunkPr.Settings.NumberSections;
            ChunkRender chunk;
            Vector3i vec;

            for (i = 0; i < countOC; i++)
            {
                vec = Ce.OverviewCircles[i];
                xc = vec.X;
                zc = vec.Y;
                chunk = _game.World.ChunkPrClient.GetChunkRender(xc + chunkPosX, zc + chunkPosZ);
                if (chunk != null)
                {
                    for (y1 = 0; y1 < y2; y1++)
                    {
                        chunk.ModifiedToRender(y1);
                    }
                }
            }
        }

        #endregion

        #region Update

        /// <summary>
        /// Обновление в кадре
        /// </summary>
        /// <param name="timeIndex">коэффициент времени от прошлого TPS клиента в диапазоне 0 .. 1</param>
        public void UpdateFrame(float timeIndex)
        {
            // Меняем положения глаз, смена позы
            if (Eye.UpdateFrame(timeIndex))
            {
                _eyeFrame = Eye.ValueFrame;
                _updateCamera = true;
            }
            // Меняем угол обзора, как правило при изменении скорости
            if (Fov.UpdateFrame(timeIndex))
            {
                _updateCamera = true;
            }

            if (PosX != PosFrameX || PosY != PosFrameY || PosZ != PosFrameZ
                    || RotationYaw != RotationFrameYaw || RotationPitch != RotationFramePitch)
            {
                // Если было перемещение и или вращение
                if (timeIndex >= 1f)
                {
                    if (PosX != PosPrevX) PosFrameX = PosX;
                    if (PosY != PosPrevY) PosFrameY = PosY;
                    if (PosZ != PosPrevZ) PosFrameZ = PosZ;
                    if (RotationYaw != RotationPrevYaw) RotationFrameYaw = RotationYaw;
                    if (RotationPitch != RotationPrevPitch) RotationFramePitch = RotationPitch;
                }
                else
                {
                    PosFrameX = PosPrevX + (PosX - PosPrevX) * timeIndex;
                    PosFrameY = PosPrevY + (PosY - PosPrevY) * timeIndex;
                    PosFrameZ = PosPrevZ + (PosZ - PosPrevZ) * timeIndex;
                    float biasYaw = RotationYaw - RotationPrevYaw;
                    if (biasYaw > Glm.Pi)
                    {
                        RotationFrameYaw = RotationPrevYaw + (RotationYaw - Glm.Pi360 - RotationPrevYaw) * timeIndex;
                    }
                    else if (biasYaw < -Glm.Pi)
                    {
                        RotationFrameYaw = RotationPrevYaw + (RotationYaw + Glm.Pi360 - RotationPrevYaw) * timeIndex;
                    }
                    else
                    {
                        RotationFrameYaw = RotationPrevYaw + biasYaw * timeIndex;
                    }
                    RotationFramePitch = RotationPrevPitch + (RotationPitch - RotationPrevPitch) * timeIndex;
                }
                _updateCamera = true;
            }

            if (_updateCamera)
            {
                // Обновить камеру
                _CameraHasBeenChanged(timeIndex);
                _updateCamera = false;
            }
        }

        /// <summary>
        /// Игровой такт на клиенте
        /// </summary>
        /// <param name="deltaTime">Дельта последнего тика в mc</param>
        public override void UpdateClient(WorldClient world, float deltaTime)
        {
            // Такты изминения глаз при присидании, и угол обзора при ускорении.
            // Должны быть до base.Update()
            Eye.Update();
            Fov.Update();

            // Обновление урона
            Damage?.Update();

            // Обновить активное действие рук
            _handManager.Update();

            if (IsPositionChange())
            {
                PosPrevX = PosX;
                PosPrevY = PosY;
                PosPrevZ = PosZ;
            }

            // Подготовка анимационных триггеров
            if (Movement.Changed)
            {
                // Не может встать
                bool cantGetUp = !Movement.Sneak && IsSneaking();

                if (cantGetUp) Movement.SetSneak(true);

                // Отправить анимацию, данный тригер Flags должен быть до PacketC04PlayerPosition
                _game.TrancivePacket(new PacketC0APlayerAnimation(Movement.Flags));
                // Задать анимацию
                Render.SetMovingFlags(Movement.Flags);

                // Console.WriteLine("Flags: " + Movement.Flags);

                // Зачистить
                Movement.UpdateAfter();
                if (cantGetUp) Movement.SetSneak(false);
            }

            if (!Physics.IsPhysicSleep())
            {
                // Расчитать перемещение в объекте физика
                Physics.LivingUpdate();
                // Обновить наличие блоков в каких находится игрок
                UpdatePresenceBlocks(world);
                // Если зафиксированно падение то применяем
                Physics.Fall();

                if (Physics.IsPoseChange)
                {
                    Eye.Set(SizeLiving.GetEye(), 6);
                    Fov.Set(IsSprinting() ? Options.FovFloat * 1.2f : Options.FovFloat, 10);
                }

                // Для отправки
                if (IsRotationChange() || RotationYawBiasInput != 0 || RotationPitchBiasInput != 0)
                {
                    _RotationUpdate();

                    if (Physics.IsMotionChange)
                    {
                        // И перемещение и вращение
                        _game.TrancivePacket(new PacketC04PlayerPosition(PosX, PosY, PosZ, 
                            RotationYaw, RotationPitch, IsSneaking(), IsSprinting(), OnGround));
                    }
                    else
                    {
                        // Только вращение
                        _game.TrancivePacket(new PacketC04PlayerPosition(RotationYaw, RotationPitch, 
                            IsSneaking(), IsSprinting(), OnGround));
                    }
                    Physics.ResetPose();
                    Debug.Player = GetChunkPosition();
                }
                else if (Physics.IsMotionChange)
                {
                    // Только перемещение
                    _game.TrancivePacket(new PacketC04PlayerPosition(PosX, PosY, PosZ, 
                        IsSneaking(), IsSprinting(), OnGround));
                    Physics.ResetPose();
                    Debug.Player = GetChunkPosition();
                }
                else if (Physics.IsPoseChange)
                {
                    // Смена позы
                    _game.TrancivePacket(new PacketC04PlayerPosition(IsSneaking(), IsSprinting(), OnGround));
                    Physics.ResetPose();
                }
            }
            else
            {
                // Если физика спит, проверяем вращение, из-за вращения физику не пробуждаем. Так-как положение hitboxa не меняется
                if (IsRotationChange() || RotationYawBiasInput != 0 || RotationPitchBiasInput != 0)
                {
                    _RotationUpdate();
                    // Только вращение
                    _game.TrancivePacket(new PacketC04PlayerPosition(RotationYaw, RotationPitch,
                        IsSneaking(), IsSprinting(), OnGround));
                }
            }

            // Поворот тела от поворота головы или движения
            _RotationBody();

            if (_countUnusedFrustumCulling > 0
                && ++_countTickLastFrustumCulling > Ce.CheckTickInitFrustumCulling)
            {
                _InitFrustumCulling();
            }

            // Обновление курсора, не зависимо от действия игрока, так-как рядом может быть изминение
            _UpCursor();

            // Проверка на обновление чанков альфа блоков, в такте после перемещения
            _UpdateChunkRenderAlphe();

            // синхронизация выброного слота
            _SyncCurrentPlayItem();

            Render.UpdateClient(world, deltaTime);

            // Обновить звуки шагов
            if (!IsSpectator()) _UpdateSoundSteps(world);

            _UpdateFire(world);

            Bobbing.Update(PosPrevX - PosX, PosPrevZ - PosZ, OnGround, IsDead);
        }

        /// <summary>
        /// Изминения вращения
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private void _RotationUpdate()
        {
            RotationPrevYaw = RotationYaw;
            RotationPrevPitch = RotationPitch;

            RotationPitch += RotationPitchBiasInput;
            if (RotationPitch < -Pi89) RotationPitch = -Pi89;
            else if (RotationPitch > Pi89) RotationPitch = Pi89;

            RotationYaw += RotationYawBiasInput;
            if (RotationYaw > Glm.Pi) RotationYaw -= Glm.Pi360;
            else if (RotationYaw < -Glm.Pi) RotationYaw += Glm.Pi360;

            // Обнуляем смещение вращения
            RotationYawBiasInput = RotationPitchBiasInput = 0;
        }

        /// <summary>
        /// Проверка на обновление чанков альфа блоков, в такте после перемещения
        /// </summary>
        private void _UpdateChunkRenderAlphe()
        {
            PositionAlphaBlock = new Vector3i(PosX, PosY + _eyeFrame, PosZ);
            _positionAlphaChunk = new Vector3i(PositionAlphaBlock.X >> 4, 
                PositionAlphaBlock.Y >> 4, PositionAlphaBlock.Z >> 4);

            if (!_positionAlphaChunk.Equals(_positionAlphaChunkPrev))
            {
                // Если смещение чанком
                _positionAlphaChunkPrev = _positionAlphaChunk;
                _positionAlphaBlockPrev = PositionAlphaBlock;

                int chX = ChunkPositionX;
                int chY = ChunkPositionY;
                int chZ = ChunkPositionZ;
                Vector3i pos;
                ChunkRender chunk = null;
                int count = Ce.OverviewAlphaSphere.Length;
                int x, z, xOld, zOld;
                xOld = zOld = 0;
                bool body = false;

                for (int i = 0; i < count; i++)
                {
                    pos = Ce.OverviewAlphaSphere[i];
                    x = pos.X + chX;
                    z = pos.Y + chZ;

                    if (body && x == xOld && z == zOld)
                    {
                        chunk.ModifiedToRenderAlpha(pos.Y + chY);
                    }
                    chunk = _game.World.ChunkPrClient.GetChunkRender(x, z);
                    if (chunk != null)
                    {
                        chunk.ModifiedToRenderAlpha(pos.Y + chY);
                        xOld = x;
                        zOld = z;
                        body = true;
                    }
                    else
                    {
                        body = false;
                    }
                }
            }
            else if (!PositionAlphaBlock.Equals(_positionAlphaBlockPrev))
            {
                // Если смещение блока
                _positionAlphaBlockPrev = PositionAlphaBlock;
                _game.World.ChunkPrClient.ModifiedToRenderAlpha(
                    ChunkPositionX, ChunkPositionY, ChunkPositionZ);
            }
        }

        /// <summary>
        /// Обновляем курсор
        /// </summary>
        private void _UpCursor()
        {
            if (IsSpectator())
            {
                // Если наблюдатель, то не может выбирать объекты
                if (MovingObject.IsCollision())
                {
                    // Если был объект убираем его
                    MovingObject.Clear();
                }
                Debug.BlockFocus = "";
            }
            else
            {
                _UpRayCast();

                if (MovingObject.IsBlock())
                {
                    ChunkBase chunk = _game.World.GetChunk(MovingObject.BlockPosition.GetPositionChunk());
                    Vector3i pos = MovingObject.BlockPosition.GetPositionInChunk();
                    string s1 = _ToBlockInfo(chunk, pos);
                    string strUp = "";
                    if (MovingObject.BlockPosition.Y < chunk.Settings.NumberBlocks)
                    {
                        BlockPos blockPosUp = MovingObject.BlockPosition.OffsetUp();
                        strUp = string.Format(
                            "\r\nBlkUp:{0} {1} L:{2}",
                            blockPosUp,
                            _game.World.GetBlockState(blockPosUp).ToInfo(),
                            _ToBlockInfo(chunk, blockPosUp.GetPositionInChunk())
                        );
                        // Третий блок сверху
                        //if (MovingObject.BlockPosition.Y + 1 < chunk.Settings.NumberBlocks)
                        //{
                        //    blockPosUp = blockPosUp.OffsetUp();
                        //    strUp += string.Format(
                        //        "\r\nBlkUp2:{0} {1} L:{2}",
                        //        blockPosUp,
                        //        _game.World.GetBlockState(blockPosUp).ToInfo(),
                        //        _ToBlockInfo(chunk, blockPosUp.GetPositionInChunk())
                        //    );
                        //}
                    }
                    Debug.BlockFocus = string.Format(
                        "Block:{5} {0} {1}{4} L:{2}{3}\r\n",
                        MovingObject.BlockPosition,
                        MovingObject.Block.ToInfo(),
                        s1,
                        strUp,
                        MovingObject.IsLiquid ? string.Format(" {0} {1}", Ce.Blocks.BlockAlias[MovingObject.IdBlockLiquid], MovingObject.BlockLiquidPosition) : "",
                        MovingObject.Side.ToString()
                    //chunk.Light.GetHeight(pos.X, pos.z),
                    //chunk.GetDebugAllSegment(),

                    );
                }
                else if (MovingObject.IsLiquid)
                {
                    Debug.BlockFocus = string.Format("Liquid:{0} {1}\r\n", Ce.Blocks.BlockAlias[MovingObject.IdBlockLiquid], MovingObject.BlockLiquidPosition);
                }
                else if (MovingObject.IsEntity())
                {
                    Debug.BlockFocus =
                        MovingObject.Entity.GetType()
                        //"Entity[" + MovingObject.Entity.GetType() + "]:" 
                        + MovingObject.Entity.GetName() + " " 
                        + MovingObject.RayHit.Y + " ";
                    
                    if (MovingObject.Entity is EntityLiving entityLiving)
                    {
                        Debug.BlockFocus += "[" + entityLiving.Condition.GetHealth() + "] ";
                    }
                    Debug.BlockFocus += MovingObject.Entity.GetPositionVec().ToString() + "\r\n";
                }
                else
                {
                    Debug.BlockFocus = "";
                }
            }
        }

        /// <summary>
        /// Проверить изменение слота если изменён, отправить на сервер
        /// </summary>
        private void _SyncCurrentPlayItem()
        {
            byte currentItem = Inventory.GetCurrentIndex();
            if (currentItem != _currentPlayerItem)
            {
                _currentPlayerItem = currentItem;
                _game.TrancivePacket(new PacketC09HeldItemChange(_currentPlayerItem));
                // Отмена разрушения блока если было смена предмета в руке
                // ClientMain.TrancivePacket(new PacketC07PlayerDigging(itemInWorldManager.BlockPosDestroy, PacketC07PlayerDigging.EnumDigging.About));
                // ItemInWorldManagerDestroyAbout();
            }
        }

        #endregion

        #region Physic

        /// <summary>
        /// Задать импульс сущности с ID
        /// </summary>
        protected override void _SetEntityPhysicsImpulse(int id, float x, float y, float z)
            => _game.TrancivePacket(new PacketC03UseEntity(id, x, y, z));

        /// <summary>
        /// Пробудить сущность с ID
        /// </summary>
        protected override void _AwakenPhysicSleep(int id)
            => _game.TrancivePacket(new PacketC03UseEntity(id, PacketC03UseEntity.EnumAction.Awaken));

        /// <summary>
        /// Имеются ли ограничения по скорости, в воде и на блоках
        /// </summary>
        public override bool IsSpeed​​Limit() => Physics is PhysicsPlayer;

        /// <summary>
        /// Финалный этап падения, соприкосновение с землёй вызывается в Fall
        /// </summary>
        /// <param name="rate">Скорость падения, отрицательное значение</param>
        /// <param name="distance">Расстояние падения в блоках</param>
        /// <param name="softness">Мягкость под ногами</param>
        protected override void _FallDamage(float rate, float distance, float softness)
        {
            // 4 блока = -1,033896
            // 5 блока = -1,170018
            // 6 блока = -1,303418
            // 7-8 блока = -1,434149
            // 9 блока = -1,562266
            // 10-11 блока = -1,687821
            // 12-13 блока = -1,810864
            // 14-15 блока = -1,931447
            // 16 блока = -2,049618

            _game.TrancivePacket(new PacketC0CPlayerFall(rate, distance, softness));

            //_game.Player.Damage.OnAttack
            //ClientWorld.ClientMain.TrancivePacket(new PacketC0CPlayerAction(PacketC0CPlayerAction.EnumAction.Fall, fallDistanceResult));
            _game.World.ParticleDiggingBlock(_game.World.GetBlockState(
                new BlockPos(PosX, PosY - .125f, PosZ)).GetBlock(),
                new Vector3(PosX, PosY + .25f, PosZ), (int)(distance * 4), false);
        }

        #endregion

        #region Packet

        /// <summary>
        /// Пакет Возраждение в мире
        /// </summary>
        public void PacketRespawnInWorld(PacketS07RespawnInWorld packet)
        {
            IdWorld = packet.IdWorld;
            _game.World.PacketRespawnInWorld(packet);
            _game.WorldRender.RespawnInWorld();
            _heightChinkFrustumCulling = _game.World.ChunkPrClient.Settings.NumberBlocks;
        }

        /// <summary>
        /// Пакет атрибут игрока
        /// </summary>
        public virtual void PacketPlayerAttributes(PacketS0APlayerAttributes packet)
        {
            if (packet.Action == PacketS0APlayerAttributes.EnumAction.AttributAll
                || packet.Action == PacketS0APlayerAttributes.EnumAction.AttributOne)
            {
                Attributes.ReceivedPacket(packet);
            }
            else
            {
                Condition.ReceivedPacket(packet);
            }
        }

        /// <summary>
        /// Пакет статуса игрока, умирает или конец игры
        /// </summary>
        public void PacketDeathOrFinish(PacketS19DeathOrFinish packet)
        {
            TextDeathOrFinish = packet.Text;

            if (packet.Die)
            {
                Condition.SetHealth(0);
                _flagYouDiedScreen = true;
            }
        }

        /// <summary>
        /// Замер скорости закачки чанков
        /// </summary>
        public void PacketChunckSend(PacketS20ChunkSend packet)
        {
            if (packet.Start)
            {
                // Начало замера
                _timeStartBatchChunks = _Time();
            }
            else
            {
                // Закончили замер
                _batchChunksTime = (int)(_Time() - _timeStartBatchChunks);
                _batchChunksQuantity = packet.Quantity;
                _game.TrancivePacket(new PacketC20AcknowledgeChunks(_batchChunksTime, _batchChunksQuantity, true));
            }
        }

        /// <summary>
        ///  Пакет менеджера навигации
        /// </summary>
        public virtual void PacketNavigatorManager(PacketS2CNavigatorManager packet)
            => Navigator.ReceivedPacket(packet);

        /// <summary>
        /// Пакет управления передвежением и изменением слота
        /// </summary>
        public virtual void PacketSetSlot(PacketS2FSetSlot packet) { }

        /// <summary>
        /// Пакет получения сообщения с сервера
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void PacketMessage(PacketS3AMessage packet)
        {
            Chat.AddMessage(packet.Message, Gi.WindowsChatWidthMessage,  Gi.Si);
        }

        /// <summary>
        /// Задать атрибуты игроку
        /// </summary>
        public void PacketPlayerAbilities(PacketS39PlayerAbilities packet)
        {
            CreativeMode = packet.CreativeMode;
            NoClip = packet.NoClip;
            /*IsFlying =*/
            AllowFlying = packet.AllowFlying;
            DisableDamage = packet.DisableDamage;

            if (packet.Spectator && Physics is PhysicsPlayer)
            {
                // Только полёт
                Physics = new PhysicsFly(_game.World.Collision, this);
            }
            else if (!packet.AllowFlying && Physics is PhysicsFly)
            {
                // Только по земле
                Physics = new PhysicsPlayer(_game.World.Collision, this);
            }
        }

        /// <summary>
        /// Запускать ли экран конца игры
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool IsYouDiedScreen()
        {
            if (_flagYouDiedScreen)
            {
                _flagYouDiedScreen = false;
                return true;
            }
            return false;
        }

        /// <summary>
        /// Респавна игрока
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Respawn() => _game.TrancivePacket(new PacketC16Respawn());

        #endregion

        #region Для рендера

        /// <summary>
        /// Для эффекта урона плавности уменьшения
        /// </summary>
        protected float _damageFlashFx;
        /// <summary>
        /// Для эффекта урона, счётчик
        /// </summary>
        protected int _damageFlashTickFx;
        /// <summary>
        /// Масска урона
        /// </summary>
        protected int _damageParts;

        /// <summary>
        /// Запустить анимацию урона
        /// </summary>
        public void DamageStarting(int parts)
        {
            _damageFlashFx = 1f;
            _damageFlashTickFx = 0;
            _damageParts = parts;
        }

        /// <summary>
        /// Эффект урона и или мало хп
        /// </summary>
        public virtual float DamageFlash(float timeIndex)
        {
            if (_damageFlashFx > 0)
            {
                _damageFlashFx -= .05f;
                _damageFlashTickFx++;
                return Mth.Abs(Glm.Cos((timeIndex + _damageFlashTickFx) * .1f)) * _damageFlashFx;
            }
            else if (Condition.GetHealth() < 2)
            {
                return Mth.Abs(Glm.Cos((timeIndex + _game.World.GetTickCounter()) * .1f));
            }
            return 0;
        }

        /// <summary>
        /// Получить маску урона куда попал, для рендера. После сбросит маску в ноль
        /// </summary>
        public int GetDamageParts()
        {
            if (_damageParts == 0) return 0;
            int parts = _damageParts;
            _damageParts = 0;
            return parts;
        }

        #endregion

        /// <summary>
        /// Обновить луч игрока MovingObject
        /// </summary>
        private void _UpRayCast()//bool collidable = false, bool isLiquid = false)
        {
            //_game.World.Collision.RayCast(PosX, PosY + _eyeFrame, PosZ, _rayLook, 8, false, Id, true);
            _game.World.Collision.RayCast(PosX, PosY + _eyeFrame, PosZ, _rayLook, 8, 
                false, Id, true);
            MovingObject.Copy(_game.World.Collision.MovingObject);

            // максимальная дистанция луча
            // return World.RayCast(pos, RayLook, MvkGlobal.RAY_CAST_DISTANCE, collidable, Id, isLiquid);
        }

        /// <summary>
        /// Получить объект мира
        /// </summary>
        public override WorldBase GetWorld() => _game.World;

        

        /// <summary>
        /// Для определения параметров блока чанк и локальные координаты блока
        /// </summary>
        protected virtual string _ToBlockInfo(ChunkBase chunk, Vector3i pos) => "";

        /// <summary>
        /// Задать обзор чанков у клиента
        /// </summary>
        public void SetOverviewChunk(byte overviewChunk, bool isSaveOptions)
        {
            if (OverviewChunk != overviewChunk)
            {
                SetOverviewChunk(overviewChunk);
                Ce.OverviewCircles = Sundry.GenOverviewCircles(overviewChunk);
                Ce.OverviewAlphaSphere = Sundry.GenOverviewSphere(overviewChunk < Gi.UpdateAlphaChunk
                    ? overviewChunk : Gi.UpdateAlphaChunk);
                // Корректируем FrustumCulling
                _CameraHasBeenChanged(0);
                // Меняем в рендере мира
                _game.WorldRender.ModifyOverviewChunk();
                // Отправим обзор 
                _game.TrancivePacket(new PacketC15PlayerSetting(OverviewChunk));
                if (isSaveOptions)
                {
                    Options.OverviewChunk = OverviewChunk;
                    _game.OptionsSave();
                }
            }
        }

        /// <summary>
        /// Проиграть семпл, не может установить предмет
        /// </summary>
        public void PlaySampleNotCanPlacement()
        {
            if (_lastTimePlaySampleNotCanPlacement + 200 < _Time())
            {
                _lastTimePlaySampleNotCanPlacement = _Time();
                GetWorld().PlaySoundDistance(0, GetPositionCenterVec(), .2f, 2.4f);
            }
        }

        /// <summary>
        /// Наносим урон предмету (инструменту) в правой или левой руке.
        /// И отправляем изменение на сервер
        /// </summary>
        /// <param name="damage">Сила урона</param>
        /// <param name="isAction">Проверяем активное действие</param>
        /// <param name="isLeft">Левая ли рука</param>
        public void DamageItemTool(int damage, bool isAction, bool isLeft = false)
        {
            if (!CreativeMode)
            {
                ItemStack stack = isLeft ? Inventory.GetCurrentLeftItem()
                    : Inventory.GetCurrentItem();

                if (stack != null
                    && (!isAction || (isAction && stack.Item.IsDamageAction)))
                {
                    damage = stack.DamageItemTool(this, damage, isLeft);
                    if (damage > 0)
                    {
                        _game.TrancivePacket(new PacketC06DamageItem((byte)damage, isLeft));
                    }
                }
            }
        }

        /// <summary>
        /// Обновить наличие блоков в каких находится сущность
        /// Вода, огонь, лава, и прочее
        /// </summary>
        public override void UpdatePresenceBlocks(WorldBase world)
        {
            PresenceBlocks.Update(world);
            if (!CreativeMode && PresenceBlocks.IsOnFire
                && !Damage.IsImmuneToFire() && Damage.CheckAttackInFire())
            {
                // В огне, ищем блок огня, для отскока
                int count = world.Group.ListBlock.Count;
                BlockLocation location;
                for (int i = 0; i < count; i++)
                {
                    location = world.Group.ListBlock[i];
                    if (location.State.GetBlock().Material.FireHazard)
                    {
                        // Атака
                        // В огне,
                        Vector2 vec = Damage.GetImpulseFire(this, location.Pos);
                        Physics.ImpulseX += vec.X;
                        Physics.ImpulseZ += vec.Y;
                        break;
                    }
                }
            }
        }

        public override string ToString()
        {
            if (Physics == null) return "null";
            string motion = string.Format("{0:0.00} | {1:0.00} м/с {2} {3}", 
                Physics.MotionHorizon * Cp.DebugKoef,
                Physics.MotionVertical * Cp.DebugKoef,
                new Vector3(Physics.MotionX, Physics.MotionY, Physics.MotionZ),
                Physics.ToDebugString()
                );
            
            string render = Render.ToString();

            string chunkStorage = "";
            ChunkBase chunk = _game.World.GetChunk(ChunkPositionX, ChunkPositionZ);
            if (chunk != null && ChunkPositionY >= 0 && ChunkPositionY < chunk.Settings.NumberSections)
            {
                chunkStorage = "\r\n" + chunk.StorageArrays[ChunkPositionY].ToStringCount();
            }

            return Login + " " + ToStringPositionRotation() + " O:" + OverviewChunk
                + (OnGround ? " OnGround" : "")
                + " batch:" + _batchChunksQuantity + "|" + _batchChunksTime + "mc "
                + Movement + PresenceBlocks + "\r\n"
                + "IsSpectator: " + IsSpectator() + " Health:" + Condition.GetHealth() + " Air:" + Condition.GetAir() + (IsDying() ? " Dying" : "") + "\r\n"
                + "Render: " + render + "\r\n"
                + motion  
                + chunkStorage;
        }

        #region Events

        /// <summary>
        /// Событие любого объекта с сервера для отладки
        /// </summary>
        public event StringEventHandler TagDebug;
        public void OnTagDebug(string title, object tag)
            => TagDebug?.Invoke(this, new StringEventArgs(title, tag));

        #endregion
    }
}
