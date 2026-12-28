using System;
using System.IO;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Text;
using Vge.Entity.Attributes;
using Vge.Entity.List;
using Vge.Entity.Render;
using Vge.Games;
using Vge.Item;
using Vge.Management;
using Vge.Navigator;
using Vge.NBT;
using Vge.Network;
using Vge.Network.Packets.Client;
using Vge.Network.Packets.Server;
using Vge.Util;
using Vge.World;
using Vge.World.Block;
using Vge.World.Chunk;
using WinGL.Util;

namespace Vge.Entity.Player
{
    /// <summary>
    /// Объект игрока, как локального так и сетевого, не сущность
    /// </summary>
    public class PlayerServer : PlayerBase, IAnchor
    {
        /// <summary>
        /// Сетевой сокет
        /// </summary>
        public readonly SocketSide Socket;
        /// <summary>
        /// Флаг является ли этот игрок владельцем
        /// </summary>
        public readonly bool Owner;
        /// <summary>
        /// Указать причину удаления
        /// </summary>
        public string CauseRemove = "";
        /// <summary>
        /// Сколько мили секунд эта сущность прожила
        /// </summary>
        public double TimesExisted { get; private set; }
        /// <summary>
        /// Объект отвечает за состояние игрока для сервера
        /// </summary>
        public readonly ConditionPlayerServer ConditionServer;

        #region Anchor (якорь)

        /// <summary>
        /// Является ли якорь активным
        /// </summary>
        public bool IsActive => true;
        /// <summary>
        /// Активный радиус обзора для сервера, нужен для спавна и тиков блоков
        /// </summary>
        public byte ActiveRadius => GetWorldServer().Settings.ActiveRadius;
        /// <summary>
        /// Является ли якорь игроком
        /// </summary>
        public bool IsPlayer => true;

        /// <summary>
        /// В какой позиции X чанка было обработка видимых чанков
        /// </summary>
        public int ChunkPosManagedX { get; private set; }
        /// <summary>
        /// В какой позиции Y чанка было обработка видимых чанков
        /// </summary>
        public int ChunkPosManagedZ { get; private set; }

        /// <summary>
        /// Список координат чанков для загрузки, формируется по дистанции к игроку.
        /// Список пополняется при перемещении и уменьшается при проверке, что чанк загружен.
        /// Когда все загружены должно быть 0.
        /// </summary>
        private ListFast<ulong> _loadingChunksSort = new ListFast<ulong>();
        /// <summary>
        /// Список всех ChunkPosition которые сервер должен загрузить возле игрока,
        /// Корректируется от перемещения, используется до сортировки.
        /// После сортирует в _loadingChunksSort.
        /// Когда все загружены должно быть 0
        /// </summary>
        private readonly MapChunk _loadingChunks = new MapChunk();

        /// <summary>
        /// Список координат видимых чанков для игрока, формируется по дистанции к игроку.
        /// Список пополняется при перемещении и уменьшается при проверке, что чанк загружен.
        /// Когда все отправлены должно быть 0
        /// </summary>
        public ListFast<ulong> _clientChunksSort { get; private set; } = new ListFast<ulong>();
        /// <summary>
        /// Список всех ChunkPosition которые видит игрок, сервер отправляет через пакеты.
        /// Корректируется от перемещения, должен быть на 5 по обзору меньше _loadingChunks.
        /// После сортирует в _clientChunksSort.
        /// </summary>
        private readonly MapChunk _clientChunks = new MapChunk();

        /// <summary>
        /// Массив для перезаписи
        /// </summary>
        private ListFast<ulong> _loadedNull = new ListFast<ulong>(10);
        /// <summary>
        /// Рфзмер партии закачки чанков
        /// </summary>
        private byte _batchSizeReceive;
        /// <summary>
        /// Размер партии распаковки чанков
        /// </summary>
        private byte _batchSizeUnpack;
        /// <summary>
        /// Желаемый размер партии закачки чанков
        /// </summary>
        private byte _desiredBatchSize;

        #endregion

        /// <summary>
        /// Основной сервер
        /// </summary>
        protected readonly GameServer _server;

        /// <summary>
        /// Объект для прокачки ловкости
        /// </summary>
        protected readonly AttributeAgility _attributeAgility;

        /// <summary>
        /// Навигатор
        /// </summary>
        protected NavigatorManager _navigator;

        /// <summary>
        /// Имя пути к папке игрока
        /// </summary>
        private readonly string _pathName;
        /// <summary>
        /// Смена обзора чанков, для трекера
        /// </summary>
        private bool _flagOverviewChunkChanged;
        /// <summary>
        /// Список сущностей не игрок, которые в ближайшем тике будут удалены
        /// </summary>
        private ListMessy<int> _destroyedItemsNetCache = new ListMessy<int>();
        /// <summary>
        /// Флаг, сущность переходит в другой мир
        /// </summary>
        private bool _flagChangeWorld;
        /// <summary>
        /// ID другово мира для перехода
        /// </summary>
        private byte _idChangeWorld;
        /// <summary>
        /// Счётчик перехода мира
        /// </summary>
        private int _changeWorldCounter;
        // <summary>
        /// Тип байт данных общего перемещения FBLRSnJSp
        /// Передаётся через сетевой пакет анимации от объекта MovementInput
        /// </summary>
        private byte _movementInputFlags;

        /// <summary>
        /// Создать сетевого
        /// </summary>
        public PlayerServer(string login, string token, SocketSide socket, GameServer server)
        {
            Login = login;
            Token = GetHash(token);
            _InitIndexPlayer();
            Socket = socket;
            _server = server;
            UUID = GetHash(login);
            _pathName = server.Settings.PathPlayers + UUID + ".dat";
            Owner = socket == null;
            _batchSizeReceive = _batchSizeUnpack 
                = _desiredBatchSize = Ce.MinDesiredBatchSize;
            Id = server.LastEntityId();
            _lastTimeServer = server.Time();
            Render = new EntityRenderBase();
            Condition = ConditionServer = new ConditionPlayerServer(this);
            _InitMetaData();
            _InitSize();
            _CreateInventory(true);
            _attributeAgility = new AttributeAgility(this);
        }

        /// <summary>
        /// Создать игрока, тут первый спавн игрока
        /// </summary>
        public virtual void CreatePlayer() { }

        #region Input

        /// <summary>
        /// Имеется любой из инпутов
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool HasInput() => _movementInputFlags != 0;

        /// <summary>
        /// Имеется ли инпут прыжка
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool InputJump() => (_movementInputFlags & 1 << 5) != 0;

        #endregion

        #region Tracker

        /// <summary>
        /// Была ли смена обзора чанков, для трекера
        /// </summary>
        public override bool IsOverviewChunkChanged() => _flagOverviewChunkChanged;

        /// <summary>
        /// Сделана смена обзора чанков, для трекера
        /// </summary>
        public override void MadeOverviewChunkChanged() => _flagOverviewChunkChanged = false;

        #endregion

        #region GetSet

        /// <summary>
        /// Изменить позицию игрока на стороне сервера
        /// </summary>
        public void SetPositionServer(float x, float y, float z)
        {
            PosX = x;
            PosY = y;
            PosZ = z;
            // Местоположение игрока
            SendPacket(new PacketS08PlayerPosLook(PosX, PosY, PosZ, RotationYaw, RotationPitch));
        }

        /// <summary>
        /// Задать импульс
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public override void SetPhysicsImpulse(float x, float y, float z)
            => SendPacket(new PacketS08PlayerPosLook(x, y, z));

        /// <summary>
        /// Пробудить физику
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public override void AwakenPhysicSleep()
            => SendPacket(new PacketS08PlayerPosLook(PacketS08PlayerPosLook.EnumAction.Awaken));

        /// <summary>
        /// Задать режим игры игрока
        /// </summary>
        /// <param name="gm">0 - выживания, 1 - творческий, 2 - наблюдателя, 3 - наблюдателя конца игры</param>
        public virtual void SetGameMode(int gm)
        {
            SetSpectator(gm >= 2);
            CreativeMode = gm == 1;
            NoClip = gm == 2;
            DisableDamage = AllowFlying = gm != 0;
            SendPlayerAbilities();
            // На сервере нет физики у игрока, по этому её не переключаем
        }

        #endregion

        #region Update

        /// <summary>
        /// Игровой такт
        /// </summary>
        public override void Update()
        {
            // Добавить время к игроку
            TimesExisted += _server.DeltaTime;

            // Синхронизация времени с клиентом
            uint tick = _worldServer.Settings.Environment.TickCounter;
            if (tick % 600 == 0)
            {
                // Раз в 30 секунд обновляем тик с клиентом
                SendPacket(new PacketS04TickUpdate(tick));
            }

            // Обновление урона
            Damage?.Update();

            // Обновить наличие блоков в каких находится игрок
            UpdatePresenceBlocks(_worldServer);

            //if (PosPrevY != PosY && PosY > 0) 
            //    Console.WriteLine(PosPrevY + " => " + PosY);

            bool isPrev = false;
            // Тут надо анализ сделать было ли перемещение
            if (IsPositionChange() || IsChangeOverview())
            {
                if (HasInput())
                {
                    // Тут добавляем инфу перемещения как для статистики,
                    // но надо для прокачки ловкости и понижения выносливости
                    _attributeAgility.AddMovement(PosX - PosPrevX,
                        PosY - PosPrevY, PosZ - PosPrevZ);
                }

                //server.Filer.StartSection("Fragment" + OverviewChunk);
                _worldServer.Fragment.UpdateMountedMovingAnchor(this);
                //server.Filer.EndSection();
                isPrev = true;
            }
            if (IsRotationChange())
            {
                RotationPrevYaw = RotationYaw;
                RotationPrevPitch = RotationPitch;
            }

            // Отправляем запрос на удаление сущностей которые не видим
            if (_destroyedItemsNetCache.Count > 0)
            {
                SendPacket(new PacketS13DestroyEntities(_destroyedItemsNetCache.ToArray()));
                _destroyedItemsNetCache.Clear();
            }

            // Обновления предметов которые могут видеть игроки, что в руке, броня
            Inventory.UpdateServer(this, _worldServer);

            _UpdatePlayer();

            _UpdateCondition();

            _navigator.UpdateServer(_worldServer, this);

            if (isPrev)
            {
                PosPrevX = PosX;
                PosPrevY = PosY;
                PosPrevZ = PosZ;
            }
        }

        /// <summary>
        /// Обновить состояния игрока
        /// </summary>
        private void _UpdateCondition()
        {
            //short stamina = ConditionServer.GetStamina();

            //if (stamina > 0 && (IsSprinting() || PosPrevY < PosY))
            //{
            //    // Надо понизить
            //    ConditionServer.StaminaMinus(1);
            //}

            if (!HasInput())
            {
                ConditionServer.StaminaAdd();
            }

            if (!CreativeMode && _worldServer.TickCounter % 20 == 0)
            {
                //ConditionServer.SetEnergy
            }
            //ConditionPlayerServer condition = (ConditionPlayerServer)Condition;

            //_attributeAgility.SetFlags
            //if (condition.IsStaminaMax())
            //_attributeAgility.HasInput
        }

        /// <summary>
        /// Вызывается только на сервере у игроков для передачи перемещения
        /// </summary>
        private void _UpdatePlayer()
        {
            ulong index;
            int x, y;
            ChunkBase chunk;
            _loadedNull.Clear();
            byte quantityBatch = 0;
            
            while (_clientChunksSort.Count > 0 && quantityBatch < _desiredBatchSize)
            {
                index = _clientChunksSort.GetLast();
                _clientChunksSort.RemoveLast();
                x = Conv.IndexToChunkX(index);
                y = Conv.IndexToChunkY(index);

                chunk = GetWorldServer().GetChunk(x, y);
                // NULL по сути не должен быть!!!
                if (chunk != null && chunk.IsSendChunk)
                {
                    _clientChunks.Remove(x, y);
                    if (quantityBatch == 0)
                    {
                        // Отправляем перед партией закачки чанков
                        SendPacket(new PacketS20ChunkSend());
                    }
                    quantityBatch++;
                    // TODO::2024-12-07 подумать как (PacketS21ChunkData) создание вынести в поток мира!
                    // В основном потоке загрузка компрессия чанков, занимает примерн 1 мс за чанк
                    SendPacket(new PacketS21ChunkData(chunk, true, uint.MaxValue));
                }
                else
                {
                    _loadedNull.Add(index);
                }
            }
            if (quantityBatch > 0)
            {
                // Отправляем в конце партии закачки чанков
                SendPacket(new PacketS20ChunkSend(_clientChunksSort.Count == 0
                    ? _desiredBatchSize : quantityBatch));
            }

            int count = _loadedNull.Count;
            if (count > 0)
            {
                for (int i = 0; i < count; i++)
                {
                    _clientChunksSort.Add(_loadedNull[i]);
                }
                // Запрос на пересортировку ClientChunks
            }
        }

        /// <summary>
        /// TODO:: Пометка активности игрока
        /// </summary>
        public void MarkPlayerActive() { }// => playerLastActiveTime = ServerMain.TickCounter;

        /// <summary>
        /// Обновить наличие блоков в каких находится сущность
        /// Вода, огонь, лава, и прочее
        /// </summary>
        public override void UpdatePresenceBlocks(WorldBase world)
        {
            PresenceBlocks.Update(world);
            if (IsInLiquid() != PresenceBlocks.IsInLiquid)
            {
                 SetInLiquid(PresenceBlocks.IsInLiquid);
            }
            if (IsClimb() != PresenceBlocks.IsClimb)
            {
                SetClimb(PresenceBlocks.IsClimb);
            }

            // Доп проверки, список в каких блоках сущность.
            // Проверяем огонь, лаву и прочее
            if (!CreativeMode)
            {
                Damage.AvailabilityBlocksAfterUpdate(_worldServer.Group, this);
            }
        }

        #endregion

        #region Packet

        /// <summary>
        /// Отправить сетевой пакет этому игроку
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void SendPacket(IPacket packet)
            => _server.ResponsePacket(Socket, packet);

        /// <summary>
        /// Отправить системное сообщение конкретному игроку
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void SendMessage(string message) 
            => SendPacket(new PacketS3AMessage(message));

        /// <summary>
        /// Сущность которую надо удалить у клиента
        /// </summary>
        public void SendRemoveEntity(EntityBase entity)
        {
            if (entity is PlayerServer)
            {
                SendPacket(new PacketS13DestroyEntities(new int[] { entity.Id }));
            }
            else
            {
                _destroyedItemsNetCache.Add(entity.Id);
            }
        }

        /// <summary>
        /// Отправить атрибуты игрока клиенту
        /// </summary>
        public void SendPlayerAbilities() 
            => SendPacket(new PacketS39PlayerAbilities(this));

        /// <summary>
        /// Пакет: позиции игрока
        /// </summary>
        public void PacketPlayerPosition(PacketC04PlayerPosition packet)
        {
            if (packet.IsPosition)
            {
                PosX = packet.X;
                PosY = packet.Y;
                PosZ = packet.Z;
            }
            if (packet.IsRotate)
            {
                RotationYaw = packet.Yaw;
                RotationPitch = packet.Pitch;
            }
            if (IsSneaking() != packet.IsSneaking)
            {
                SetSneaking(packet.IsSneaking);
                if (packet.IsSneaking) Sitting(); else Standing();
            }
            if (IsSprinting() != packet.IsSprinting)
            {
                SetSprinting(packet.IsSprinting);
            }
            OnGround = packet.OnGround;
            LevelMotionChange = 1;
        }

        /// <summary>
        /// Пакет: Взаимодействие с сущностью
        /// </summary>
        public virtual void PacketUseEntity(PacketC03UseEntity packet)
        {
            EntityBase entity = GetWorldServer().LoadedEntityList.Get(packet.Index);
            if (entity != null)
            {
                if (packet.Action == PacketC03UseEntity.EnumAction.Impulse)
                {
                    entity.SetPhysicsImpulse(packet.X, packet.Y, packet.Z);
                }
                else if (packet.Action == PacketC03UseEntity.EnumAction.Awaken)
                {
                    entity.AwakenPhysicSleep();
                }
                else if (packet.Action == PacketC03UseEntity.EnumAction.Interact)
                {
                    entity.OnInteract(this);
                }
                else if (packet.Action == PacketC03UseEntity.EnumAction.Attack)
                {
                    if (entity.Damage != null)
                    {
                        ItemStack stack = Inventory.GetCurrentItem();
                        float damage = stack != null ? stack.Item.GetDamageToAttack() : 1;
                        damage *= Attributes.GetStrength();
                        if (PresenceBlocks.IsInLiquid) damage *= .75f;
                        else if (!OnGround) damage *= 1.1f;

                        Attributes.StrengthAdd(this);

                        if (entity.Damage.OnAttack(DamageSource.Player, 
                            packet.HitY, packet.HitY, damage, this))
                        {
                            // Если урон сработал добавляем импулс
                            entity.SetPhysicsImpulse(packet.X, packet.Y, packet.Z);
                        }
                    }
                }
            }
        }

        /// <summary>
        /// Пакет взаимодействие с выбранным предметом в руке без RayCast блока
        /// </summary>
        public virtual void PacketUseItem(PacketC05UseItem packet)
        {
            // Нам нужен предмет
            ItemStack itemStack = Inventory.GetCurrentItem();
            if (itemStack != null)
            {
                if (packet.IsSecond)
                {
                    // Вспомогательное взаимодействие предмета
                    itemStack.Item.OnUseSecond(itemStack, this, packet.Number);
                    
                }
                else
                {
                    // Взаимодействие предмета
                    itemStack.Item.OnUseAction(itemStack, this);
                }
            }
        }


        /// <summary>
        /// Пакет урона предмета в руке
        /// </summary>
        public virtual void PacketDamageItem(PacketC06DamageItem packet)
        {
            ItemStack stack = packet.IsLeft ? Inventory.GetCurrentLeftItem()
                   : Inventory.GetCurrentItem();
            stack?.DamageItemToolNotAttempt(this, packet.Damage, packet.IsLeft);
        }


        /// <summary>
        /// Пакет: Игрок копает / ломает
        /// </summary>
        public virtual void PacketPlayerDigging(PacketC07PlayerDigging packet)
        {
            //Console.WriteLine("Digging " + packet.Digging + " " + packet.GetBlockPos() + " Pr:" + packet.Process);
            // Временно!
            // Уничтожение блока
            WorldServer worldServer = GetWorldServer();
            BlockState blockState = worldServer.GetBlockState(packet.GetBlockPos());
            if (packet.Digging == PacketC07PlayerDigging.EnumDigging.Destroy)
            {
                Attributes.StrengthAdd(this);
                BlockBase block = blockState.GetBlock();
                if (worldServer.SetBreakBlock(packet.GetBlockPos(), this)
                    && IsDropBreakingBlock())
                {
                    block.DropBlockAsItem(worldServer, this, packet.GetBlockPos(), blockState);
                }
                //worldServer.MarkBlockForUpdate(packet.GetBlockPos().X, packet.GetBlockPos().Y, packet.GetBlockPos().Z);
                //pause = entityPlayer.PauseTimeBetweenBlockDestruction();
            }
            else if (packet.Digging == PacketC07PlayerDigging.EnumDigging.ProcessDestroy)
            {
                Attributes.StrengthAdd(this);
                worldServer.SetBlockDestroy(packet.GetBlockPos(), (byte)((packet.Process & 15) | 96));
               // worldServer.PlaySound(2, packet.GetBlockPos().ToVector3Center(), 1, 1, Id);
            }
            else
            {
                ItemStack itemStack = Inventory.GetCurrentItem();
                if (itemStack != null)
                {
                    int id = Ce.Entities.IndexItem;
                    if (id > 0)
                    {
                        // for (int i = 0; i < 10; i++)
                        {
                            EntityBase entity = Ce.Entities.CreateEntityServer((ushort)id, worldServer);
                            if (entity is EntityItem entityItem)
                            {
                                entityItem.InitRun(this, 0);
                                entityItem.SetEntityItemStack(itemStack);
                            }
                            worldServer.SpawnEntityInWorld(entity);
                        }
                    }
                }
                /*
                // TODO::2025-02-10 Временно спавн моба
                for (int i = 0; i < 1; i++)
                {
                    idBox = 2;
                    int id = _server.Worlds.GetDebugIndex(idBox);
                    if (id == -1)
                    {
                        return;
                    }
                    try
                    {
                        //TODO::2025-06-04 Спавн сущности на сервере, продумать удобным!!!
                        // Для сервера
                        idItem = Inventory.GetCurrentIndex();
                        EntityBase entity = Ce.Entities.CreateEntityServer((ushort)id, world.Collision);
                        if (entity is EntityItem entityItem)
                        {
                            entityItem.InitRun(this, i);
                            entityItem.SetEntityItemStack(new ItemStack(Ce.Items.ItemObjects[idItem], 1));
                            idItem++;
                            if (idItem > 3)
                            {
                                idItem = 0;
                                idBox++;
                            }
                        }
                        else idBox++;
                        if (idBox > 2) idBox = 0;
                        if (entity is EntityThrowable entityThrowable) entityThrowable.InitRun(this, i);
                        entity.SetEntityId(_server.LastEntityId());
                        world.SpawnEntityInWorld(entity);
                    }
                    catch (Exception ex)
                    {
                        return;
                    }
                }*/
            }
        }

        /// <summary>
        /// Пакет: Установки или взаимодействия с блоком
        /// </summary>
        public virtual void PacketPlayerBlockPlacement(PacketC08PlayerBlockPlacement packet)
        {
            if (packet.Put)
            {
                // Нам нужен предмет
                ItemStack itemStack = Inventory.GetCurrentItem();
                if (itemStack != null)
                {
                    BlockPos blockPos = packet.GetBlockPos();
                    // Установить блок который в руке
                    if (!itemStack.Item.OnItemOnBlockPlacement(false, itemStack, this, blockPos, packet.Side,
                        packet.Facing, packet.Replaceable, RotationYaw))
                    {
                        // Если ты не можешь его установить, надо отправить текущему клиенту откат блока
                        if (packet.Replaceable && !_worldServer.GetBlockState(blockPos).GetBlock().IsReplaceable)
                        {
                            blockPos = blockPos.Offset(packet.Side);
                        }
                        SendPacket(new PacketS23BlockChange(_worldServer.GetChunk(blockPos), blockPos));
                    }
                }
            }
            else
            {
                // Активация выбранного блока
                BlockPos blockPos = packet.GetBlockPos();
                _worldServer.GetBlockState(blockPos).GetBlock()
                    .OnBlockActivated(this, blockPos, packet.Side, packet.Facing);
            }
        }

        /// <summary>
        /// Пакет: выбранный слот у игрока
        /// </summary>
        public void PacketHeldItemChange(PacketC09HeldItemChange packet)
        {
            // Тут нужна проверка слота который был в руке на сервере
            Inventory.ServerHeldItemChange();
            if (Inventory.SetCurrentIndex(packet.SlotId))
            {
                MarkPlayerActive();
            }
            else
            {
                _server.Log.Server(Srl.UnacceptablePortableItem, UUID, Login);
            }
        }

        /// <summary>
        /// Пакет: анимации игрока
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void PacketPlayerAnimation(PacketC0APlayerAnimation packet)
        {
            // Пересылаем остальным игрокам кто видит его
            GetWorldServer().Tracker.SendToAllTrackingEntity(Id, new PacketS0BAnimation(Id, packet));

            // Но так же делаем пометку о инпутах на сервере
            if (packet.Action == PacketC0APlayerAnimation.EnumAction.Moving)
            {
                _movementInputFlags = packet.Moving;
            }
        }

        /// <summary>
        /// Пакет: падения игрока
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void PacketPlayerFall(PacketC0CPlayerFall packet)
            => _FallDamage(packet.Rate * Attributes.GetAgilityFall(), packet.Distance, packet.Softness);

        /// <summary>
        /// Пакет: кликов по окну и контролам
        /// </summary>
        public virtual void PacketClickWindow(PacketC0EClickWindow packet) { }

        /// <summary>
        /// Пакет: точки навигации
        /// </summary>
        public virtual void PacketPointNavigator(PacketC0FPointNavigator packet)
        {
            if (packet.IsRemove)
            {
                _navigator.Points[packet.Index].Remove();
            }
            else
            {
                _navigator.Points[packet.Index].SetPoint(packet.X, packet.Z, packet.Name);
            }
        }

        /// <summary>
        /// Пакет: Параметры игрока
        /// </summary>
        public void PacketPlayerSetting(PacketC15PlayerSetting packet)
        {
            byte overviewChunk = packet.OverviewChunk;

            if (_server.Players.PlayerOwner == null ||
                _server.Players.PlayerOwner.Id != Id) 
            {
                if (overviewChunk > Ce.OverviewChunkMaxNet)
                {
                    overviewChunk = Ce.OverviewChunkMaxNet;
                    //TODO::2026-12-01 Тут можно переслать игроку новый обзор
                }
            }
            if (overviewChunk != OverviewChunk)
            {
                SetOverviewChunk(overviewChunk);
                // Изменён обзор корректировка трекеров сущностей
                _flagOverviewChunkChanged = true;
            }
        }

        /// <summary>
        /// Пакет: Подтверждение фрагментов
        /// </summary>
        public void PacketAcknowledgeChunks(PacketC20AcknowledgeChunks packet)
        {
            //" dbs:" + _desiredBatchSize;
            if (packet.IsLoad)
            {
                // Желаемое количество при передаче по сети
                _batchSizeReceive = Sundry.RecommendedQuantityBatch(packet.Time,
                packet.Quantity, _batchSizeReceive, Ce.MaxDesiredBatchSize, Ce.MaxBatchChunksTimeUnpack);
                //server.Log.Log("bsr:" + _batchSizeReceive + " T:" + packet.Time);
            }
            else
            {
                // Желаемое количество при распаковке на клиенте
                _batchSizeUnpack = Sundry.RecommendedQuantityBatch(packet.Time,
                packet.Quantity, _batchSizeUnpack, Ce.MaxDesiredBatchSize, Ce.MaxBatchChunksTimeUnpack);
                //server.Log.Log("bsu:" + _batchSizeUnpack + " T:" + packet.Time);
            }
            // Минимальное используем
            _desiredBatchSize = Mth.Min(_batchSizeReceive, _batchSizeUnpack);
        }

        #endregion

        #region JoinLeftGame

        /// <summary>
        /// Пройдены все проверки, отправляем нужные пакеты игроку
        /// </summary>
        public void JoinGame()
        {
            // Id игрока
            SendPacket(new PacketS03JoinGame(Id, UUID));
            // Информацию о мире в каком игрок находиться
            SendPacket(new PacketS07RespawnInWorld(IdWorld, GetWorldServer().Settings));
            // Отправить пакет данных погоды
            GetWorldServer().Settings.Environment.JoinWorld(this);
            // Местоположение игрока
            SendPacket(new PacketS08PlayerPosLook(PosX, PosY, PosZ, RotationYaw, RotationPitch, IsSneaking()));
            // Передаём весь инвентарь
            SendPacket(new PacketS30WindowItems(true, Inventory.GetAll()));
            // Атрибуты игрока
            SendPlayerAbilities();
            // TODO::2026-12-26 Надо продумать точки навигации к конкретному миру!!!
            // Навигация
            SendPacket(new PacketS2CNavigatorManager(_navigator.Points, _navigator.PointMax));
            // Все статы игрока
            SendPacket(new PacketS0APlayerAttributes(Attributes.ToAllArray(), true));
            // Все значения состояния
            SendPacket(new PacketS0APlayerAttributes(Condition.ToAllArray(), false));

            // Вносим в менеджер фрагментов игрока
            GetWorldServer().Fragment.AddAnchor(this);

            // Установленный перемещенный якорь
            MountedMovedAnchor();
        }

        /// <summary>
        /// Игрок покидает игру
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void LeftGame()
        {
            GetWorldServer().Fragment.RemoveAnchor(this);
            // Сохраняем
            WriteToFile();
        }

        #endregion

        #region World

        /// <summary>
        /// Объект сетевого мира, существует только у сущностей на сервере
        /// </summary>
        public override WorldServer GetWorldServer() => _worldServer;

        /// <summary>
        /// Определить мир, при старте сингл
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void DefineWorld()
        {
            _worldServer = _server.Worlds.GetWorld(IdWorld);
        }

        /// <summary>
        /// Выход из мира, с пометкой, потом на какой зайти
        /// </summary>
        private void _ExitingWorld(byte newIdWorld)
        {
            // Выходим с мира
            GetWorldServer().RemovePlayerInWorldForNextWorld(this);
            // Устанавливаем флаги для нового мира
            _flagChangeWorld = true;
            _idChangeWorld = newIdWorld;
            // Количество тактов до перехода в другой мир,
            // нужны для выгрузки из старого. Причина разных потоков
            _changeWorldCounter = 10;
        }

        /// <summary>
        /// Начало смены мира, передаём новый id мира
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void ChangeWorldBegin(byte newIdWorld)
            => _ExitingWorld(newIdWorld);

        /// <summary>
        /// Провера окончании смены мира, если имеется, переходим
        /// </summary>
        public void ChangeWorldEnd()
        {
            if (_flagChangeWorld)
            {
                if (--_changeWorldCounter == 0)
                {
                    _flagChangeWorld = false;
                    // Смена id мира
                    IdWorld = _idChangeWorld;
                    _worldServer = _server.Worlds.GetWorld(IdWorld);
                    SendPacket(new PacketS07RespawnInWorld(IdWorld, GetWorldServer().Settings));
                    
                    // Отправить пакет данных погоды
                    GetWorldServer().Settings.Environment.JoinWorld(this);

                    // Местоположение игрока
                    if (IdWorld == 0)
                    {
                        SetPositionServer(-312, 60, 130);
                    }
                    else
                    {
                        SetPositionServer(-20, 100, 35);
                    }

                    // Вносим в менеджер фрагментов игрока
                    IsDead = false;
                    GetWorldServer().PlayerForNextWorld(this);
                    // Установленный перемещенный якорь
                    MountedMovedAnchor();
                }
            }
        }

        /// <summary>
        /// Респавна игрока
        /// </summary>
        public void Respawn()
        {
            if (IdWorld != 0)
            {
                // Не основной мир, то выходим с мира
                _ExitingWorld(0);
            }
            else
            {
                // TODO::2026-12-15 Просто ТП к месту спавна
                SetPositionServer(-312, 60, 130);
            }
            // 2. Фиксим все параметры
            Condition.Respawn();
            Damage.Respawn();
            // тут сбросить все активные блоки, открытие инвентари
            //isActionBlock = false;
            //IsOpenInventory = false;
        }

        #endregion

        #region WriteRead

        /// <summary>
        /// Записать данные игрока в файл
        /// </summary>
        public void WriteToFile()
        {
            GameFile.CheckPath(_server.Settings.PathPlayers);
            TagCompound nbt = new TagCompound();
            _WriteToNBT(nbt);
            NBTTools.WriteToFile(nbt, _pathName, true);
        }

        /// <summary>
        /// Прочесть данные игрока с файла, возращает true если файл существола
        /// </summary>
        public bool ReadFromFile()
        {
            if (File.Exists(_pathName))
            {
                try
                {
                    TagCompound nbt = NBTTools.ReadFromFile(_pathName, true);
                    ReadFromNBT(nbt);
                    return true;
                }
                catch
                {
                    return false;
                }
            }
            return false;
        }

        #endregion

        #region NBT

        protected override void _WriteToNBT(TagCompound nbt)
        {
            base._WriteToNBT(nbt);
            nbt.SetString("Token", Token);
            nbt.SetLong("TimesExisted", (long)TimesExisted);
            nbt.SetByte("IdWorld", IdWorld);
            nbt.SetBool("CreativeMode", CreativeMode);
            nbt.SetBool("NoClip", NoClip);
            nbt.SetBool("AllowFlying", AllowFlying);
            nbt.SetBool("DisableDamage", DisableDamage);
            nbt.SetBool("Invisible", IsSpectator());
            nbt.SetBool("Sneak", IsSneaking());

            _navigator.WriteToNBT(nbt);
            Attributes.WriteToNBT(nbt);
        }

        public override void ReadFromNBT(TagCompound nbt)
        {
            base.ReadFromNBT(nbt);
            Token = nbt.GetString("Token");
            TimesExisted = nbt.GetLong("TimesExisted");
            IdWorld = nbt.GetByte("IdWorld");
            CreativeMode = nbt.GetBool("CreativeMode");
            NoClip = nbt.GetBool("NoClip");
            AllowFlying = nbt.GetBool("AllowFlying");
            DisableDamage = nbt.GetBool("DisableDamage");
            SetSpectator(nbt.GetBool("Invisible"));
            SetSneaking(nbt.GetBool("Sneak"));

            _navigator.ReadFromNBT(nbt);
            Attributes.ReadFromNBT(nbt);
        }

        #endregion

        #region ChunkAddRemove

        /// <summary>
        /// Добавить игрока в конкретный чанк для клиента
        /// </summary>
        public void AddChunkClient(int chunkPosX, int chunkPosY)
            => _clientChunks.Add(new ChunkPosition(chunkPosX, chunkPosY));

        /// <summary>
        /// Удалить игрока из конкретного чанка для клиента
        /// </summary>
        public void RemoveChunkClient(int chunkPosX, int chunkPosY)
        {
            _clientChunks.Remove(chunkPosX, chunkPosY);
            SendPacket(new PacketS21ChunkData(chunkPosX, chunkPosY));
        }

        #endregion

        #region Anchor

        /// <summary>
        /// Проверить имеется ли чанк в загрузке (loadingChunksSort)
        /// </summary>
        public bool IsLoadingChunks(int x, int y)
            => _loadingChunksSort.Contains(Conv.ChunkXyToIndex(x, y));

        /// <summary>
        /// Возвращает имеется ли хоть один чанк для загрузки
        /// </summary>
        public bool CheckLoadingChunks() => _loadingChunksSort.Count > 0;

        /// <summary>
        /// Вернуть координаты чанка для загрузки
        /// </summary>
        public ulong ReturnChunkForLoading()
        {
            ulong index = _loadingChunksSort.GetLast();
            _loadingChunksSort.RemoveLast();
            int x = Conv.IndexToChunkX(index);
            int y = Conv.IndexToChunkY(index);
            _loadingChunks.Remove(x, y);
            return index;
        }

        /// <summary>
        /// Добавить якорь в конкретный чанк
        /// </summary>
        /// <param name="chunkPosX">Позиция X чанка</param>
        /// <param name="chunkPosY">Позиция Y чанка</param>
        public void AddChunk(int chunkPosX, int chunkPosY)
            => _loadingChunks.Add(new ChunkPosition(chunkPosX, chunkPosY));

        /// <summary>
        /// Удалить якорь из конкретного чанка
        /// </summary>
        /// <param name="chunkPosX">Позиция X чанка</param>
        /// <param name="chunkPosY">Позиция Y чанка</param>
        public void RemoveChunk(int chunkPosX, int chunkPosY)
            => _loadingChunks.Remove(chunkPosX, chunkPosY);

        /// <summary>
        /// Установленный перемещенный якорь
        /// </summary>
        public void MountedMovedAnchor()
        {
            _UpOverviewChunkPrev();
            ChunkPosManagedX = ChunkPositionX;
            ChunkPosManagedZ = ChunkPositionZ;
            _FilterChunkLoadQueueRevers();
        }

        /// <summary>
        /// Изменение обзора,
        /// </summary>
        public bool IsChangeOverview() => OverviewChunk != OverviewChunkPrev;

        /// <summary>
        /// Необходимо ли смещение?
        /// </summary>
        public bool IsAnOffsetNecessary() 
            => ChunkPositionX != ChunkPosManagedX || ChunkPositionZ != ChunkPosManagedZ;

        /// <summary>
        /// Фильтрация очереди загрузки фрагментов от центра к краю (реверс)
        /// </summary>
        private void _FilterChunkLoadQueueRevers()
        {
            // Реверс спирали
            _loadingChunksSort.Clear();
            _clientChunksSort.Clear();
            int x, y, i, i2, i3;
            bool isClient = false;
            int overviewClient = OverviewChunk;
            int overview = FragmentManager.GetActiveRadiusAddServer(OverviewChunk, this);

            for (i = overview; i > 0; i--)
            {
                if (!isClient && i <= overviewClient)
                {
                    isClient = true;
                }
                i2 = ChunkPosManagedX - i;
                i3 = ChunkPosManagedX + i;
                y = i + ChunkPosManagedZ;
                for (x = i2; x <= i3; x++)
                {
                    if (_loadingChunks.Contains(x, y)) _loadingChunksSort.Add(Conv.ChunkXyToIndex(x, y));
                    if (isClient && _clientChunks.Contains(x, y)) _clientChunksSort.Add(Conv.ChunkXyToIndex(x, y));
                }
                y = ChunkPosManagedZ - i;
                for (x = i2; x <= i3; x++)
                {
                    if (_loadingChunks.Contains(x, y)) _loadingChunksSort.Add(Conv.ChunkXyToIndex(x, y));
                    if (isClient && _clientChunks.Contains(x, y)) _clientChunksSort.Add(Conv.ChunkXyToIndex(x, y));
                }
                i2 = ChunkPosManagedZ - i + 1;
                i3 = ChunkPosManagedZ + i - 1;
                x = i + ChunkPosManagedX;
                for (y = i2; y <= i3; y++)
                {
                    if (_loadingChunks.Contains(x, y)) _loadingChunksSort.Add(Conv.ChunkXyToIndex(x, y));
                    if (isClient && _clientChunks.Contains(x, y)) _clientChunksSort.Add(Conv.ChunkXyToIndex(x, y));
                }
                x = ChunkPosManagedX - i;
                for (y = i2; y <= i3; y++)
                {
                    if (_loadingChunks.Contains(x, y)) _loadingChunksSort.Add(Conv.ChunkXyToIndex(x, y));
                    if (isClient && _clientChunks.Contains(x, y)) _clientChunksSort.Add(Conv.ChunkXyToIndex(x, y));
                }
            }
            // Позиция где стоит игрок
            if (_loadingChunks.Contains(ChunkPosManagedX, ChunkPosManagedZ))
            {
                _loadingChunksSort.Add(Conv.ChunkXyToIndex(ChunkPosManagedX, ChunkPosManagedZ));
            }
            if (isClient && _clientChunks.Contains(ChunkPosManagedX, ChunkPosManagedZ))
            {
                _clientChunksSort.Add(Conv.ChunkXyToIndex(ChunkPosManagedX, ChunkPosManagedZ));
            }
        }

        #endregion

        #region Drop

        /// <summary>
        /// Добавляет стек предметов в инвентарь, если это невозможно заспавнит предмет рядом
        /// </summary>
        public override void AddItemStackToInventory(ItemStack itemStack)
        {
            if (itemStack != null)
            {
                if (!Inventory.AddItemStackToInventory(itemStack))
                {
                    // Дропаем предмет
                    DropItem(itemStack, true, false);
                }
            }
        }

        /// <summary>
        /// Дропнуть предмет от сущности. Server
        /// </summary>
        /// <param name="itemStack">Стак предмета</param>
        /// <param name="inFrontOf">Флаг перед собой</param>
        /// <param name="longAway">Далеко бросить от себя</param>
        public override void DropItem(ItemStack itemStack, bool inFrontOf, bool longAway)
        {
            WorldServer worldServer = GetWorldServer();
            if (worldServer != null)
            {
                EntityBase entity = Ce.Entities.CreateEntityServer(Ce.Entities.IndexItem, worldServer);
                if (entity is EntityItem entityItem)
                {
                    entityItem.SetEntityItemStack(itemStack);
                }
                worldServer.EntityDropsEntityInWorld(this, entity, inFrontOf, longAway);
            }
        }

        #endregion

        #region Death

        /// <summary>
        /// Сгенерировать строку смерти, на основании причины смерти
        /// </summary>
        private string _GetMessageDeath(DamageSource source, EntityLiving entityAttacks)
            => string.Format(source.Name, 
                entityAttacks != null ? entityAttacks.GetName() : "");

        /// <summary>
        /// Вызывается на сервере, когда здоровье игрока достигает 0 или удаляли командой
        /// </summary>
        public void OnDeathPlayerServer(DamageSource source, EntityLiving entityAttacks = null)
        {
            if (Condition.GetHealth() > 0) Condition.SetHealth(0);
            
            string message = _GetMessageDeath(source, entityAttacks);

            // Начало смерти
            SendPacket(new PacketS19DeathOrFinish(message, true));

            // Всем сообщение
            _worldServer.Tracker.SendToAllMessage(message);
            // В лог сообщение
            _worldServer.Server.Log.Log(message);
        }

        #endregion

        /// <summary>
        /// Получить время в милисекундах с сервера
        /// </summary>
        protected override long _Time() => _server.Time();

        /// <summary>
        /// Получить объект мира
        /// </summary>
        public override WorldBase GetWorld() => _worldServer;

        /// <summary>
        /// Получить хэш по строке
        /// </summary>
        public static string GetHash(string input)
        {
            MD5 md5 = MD5.Create();
            byte[] hash = md5.ComputeHash(Encoding.UTF8.GetBytes(input));
            return BitConverter.ToString(hash).Replace("-", string.Empty).ToLower();
        }

        public override string ToString() => Login + " Lc:" 
            + _loadingChunks.ToString() + " Cc:" + _clientChunks.ToString() 
            + " dbs:" + _desiredBatchSize;
    }
}
