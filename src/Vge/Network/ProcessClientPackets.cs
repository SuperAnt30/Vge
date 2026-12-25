using System;
using System.Runtime.CompilerServices;
using Vge.Entity;
using Vge.Entity.Inventory;
using Vge.Entity.Player;
using Vge.Games;
using Vge.Network.Packets;
using Vge.Network.Packets.Client;
using Vge.Network.Packets.Server;
using Vge.Util;
using Vge.World.Block;

namespace Vge.Network
{
    /// <summary>
    /// Обработка клиентсиких пакетов для сервером
    /// </summary>
    public class ProcessClientPackets
    {
        /// <summary>
        /// Основной клиент
        /// </summary>
        public readonly GameBase Game;
        /// <summary>
        /// По сети, false значит сервер этого же клиента
        /// </summary>
        public readonly bool IsNet;

        /// <summary>
        /// Трафик в байтах
        /// </summary>
        public long Traffic { get; private set; } = 0;

        /// <summary>
        /// Массив очередей пакетов
        /// </summary>
        private readonly DoubleList<IPacket> _packets = new DoubleList<IPacket>();

        /// <summary>
        /// Объект который из буфера данных склеивает пакеты
        /// </summary>
        private ReadPacket _readPacket = new ReadPacket();

        /// <summary>
        /// Время в мс сколько загружались чанки у клиента
        /// </summary>
        private long _timeReceiveChunk;
        /// <summary>
        /// Какое количество загружало чанков у клиента
        /// </summary>
        private byte _countReceiveChunk;

        public ProcessClientPackets(GameBase client)
        {
            Game = client;
            IsNet = client is GameNet;
        }

        /// <summary>
        /// Передача данных для клиента
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void ReceiveBuffer(byte[] buffer, int count)
        {
            Traffic += count + Ce.SizeHeaderTCP;

            byte id = buffer[0];
            IPacket packet = id < 0x80
                ? PacketsInit.InitServer(id)
                : Game.ModClient.PacketsInit(id);

            if (packet != null)
            {
                _readPacket.SetBuffer(buffer);
                _ReceivePacket(_readPacket.Receive(packet));
            }
        }

        private void _ReceivePacket(IPacket packet)
        {
            byte index = packet.Id;
            if (index <= 2 || index == 0x20)
            {
                //if (IsNet) Game.Log.Client("Packet {0:X}", index);
                switch (index)
                {
                    case 0x00: _Handle00Pong((Packet00PingPong)packet); break;
                    case 0x01: _Handle01KeepAlive((Packet01KeepAlive)packet); break;
                    case 0x02: _Handle02LoadingGame((PacketS02LoadingGame)packet); break;
                    case 0x20: _Handle20ChunkSend((PacketS20ChunkSend)packet); break;
                }
            }
            else
            {
                // Мир есть, заносим в пакет с двойным буфером, для обработки в такте
                _packets.Add(packet);
            }
        }

        /// <summary>
        /// Передача данных для клиента в последовотельности игрового такта
        /// </summary>
        private void _UpdateReceivePacket(IPacket packet)
        {
            //if (IsNet) 
            //if (packet.Id != 0x21) Game.Log.Client("Packet {0:X}", packet.Id);
            //if (packet.Id != 0x21) Console.WriteLine("Packet {0:X}", packet.Id);

            if (packet.Id < 0x80)
            {

                switch (packet.Id)
                {
                    case 0x03: _Handle03JoinGame((PacketS03JoinGame)packet); break;
                    case 0x04: _Handle04TimeUpdate((PacketS04TickUpdate)packet); break;
                    case 0x05: _Handle05Ready((PacketS05Ready)packet); break;
                    case 0x06: _Handle06PlayerEntryRemove((PacketS06PlayerEntryRemove)packet); break;
                    case 0x07: _Handle07RespawnInWorld((PacketS07RespawnInWorld)packet); break;
                    case 0x08: _Handle08PlayerPosLook((PacketS08PlayerPosLook)packet); break;
                    case 0x0A: _Handle0APlayerAttributes((PacketS0APlayerAttributes)packet); break;
                    case 0x0B: _Handle0BAnimation((PacketS0BAnimation)packet); break;
                    case 0x0C: _Handle0CSpawnPlayer((PacketS0CSpawnPlayer)packet); break;
                    case 0x0F: _Handle0FSpawnMob((PacketS0FSpawnMob)packet); break;
                    case 0x10: _Handle10EntityEquipment((PacketS10EntityEquipment)packet); break;
                    case 0x13: _Handle13DestroyEntities((PacketS13DestroyEntities)packet); break;
                    case 0x14: _Handle14EntityMotion((PacketS14EntityMotion)packet); break;
                    case 0x19: _Handle19DeathOrFinish((PacketS19DeathOrFinish)packet); break;
                    case 0x1C: _Handle1CEntityMetadata((PacketS1CEntityMetadata)packet); break;
                    case 0x21: _Handle21ChunkData((PacketS21ChunkData)packet); break;
                    case 0x22: _Handle22MultiBlockChange((PacketS22MultiBlockChange)packet); break;
                    case 0x23: _Handle23BlockChange((PacketS23BlockChange)packet); break;
                    case 0x29: _Handle29SoundEffect((PacketS29SoundEffect)packet); break;
                    case 0x2A: _Handle2AParticles((PacketS2AParticles)packet); break;
                    case 0x2B: _Handle2BEnvironment((PacketS2BEnvironment)packet); break;
                    case 0x2C: _Handle2CNavigatorManager((PacketS2CNavigatorManager)packet); break;
                    case 0x2F: _Handle2FSetSlot((PacketS2FSetSlot)packet); break;
                    case 0x30: _Handle30WindowItems((PacketS30WindowItems)packet); break;
                    case 0x3A: _Handle3AMessage((PacketS3AMessage)packet); break;
                    case 0x39: _Handle39PlayerAbilities((PacketS39PlayerAbilities)packet); break;
                }
            }
            else
            {
                Game.ModClient.ReceivePacket(packet);
            }
        }

        /// <summary>
        /// Игровой такт клиента
        /// </summary>
        public void Update()
        {
            if (!_packets.Empty())
            {
                _packets.Step();
                int count = _packets.CountBackward;
                if (count > 0)
                {
                    for (int i = 0; i < count; i++)
                    {
                        _UpdateReceivePacket(_packets.GetNext());
                    }
                    if (_countReceiveChunk > 0)
                    {
                        Game.TrancivePacket(new PacketC20AcknowledgeChunks((int)_timeReceiveChunk, _countReceiveChunk, false));
                        _countReceiveChunk = 0;
                        _timeReceiveChunk = 0;
                    }
                }
            }
        }

        /// <summary>
        /// Отправить пакет сообщения основному игроку через защищённую от потоков
        /// </summary>
        public void PlayerOwnerPacketMessage(string message)
            => _packets.Add(new PacketS3AMessage(message));

        /// <summary>
        /// Очистить пакеты в двойной буферизации
        /// </summary>
        public void Clear() => _packets.Clear();

        #region Handles

        /// <summary>
        /// Пакет связи
        /// </summary>
        private void _Handle00Pong(Packet00PingPong packet) 
            => Game.Player.SetPing(packet.ClientTime);

        /// <summary>
        /// KeepAlive
        /// </summary>
        private void _Handle01KeepAlive(Packet01KeepAlive packet)
            => Game.TrancivePacket(packet);

        /// <summary>
        /// Загрузка игры
        /// </summary>
        private void _Handle02LoadingGame(PacketS02LoadingGame packet)
            => Game.PacketLoadingGame(packet);

        /// <summary>
        /// Пакет соединения игрока с сервером
        /// </summary>
        private void _Handle03JoinGame(PacketS03JoinGame packet)
            => Game.PlayerOnTheServer(packet.Index, packet.Uuid);

        /// <summary>
        /// Пакет синхронизации времени с сервером
        /// </summary>
        private void _Handle04TimeUpdate(PacketS04TickUpdate packet)
            => Game.World.Settings.Environment.SetTickCounter(packet.Tick);

        /// <summary>
        /// Пакет готовность игры
        /// </summary>
        private void _Handle05Ready(PacketS05Ready packet)
            => Game.GameStartingNet();

        /// <summary>
        /// Пакет игрок зашёл или вышел из сервера, для чата
        /// </summary>
        private void _Handle06PlayerEntryRemove(PacketS06PlayerEntryRemove packet)
            => Game.PlayerEntryRemove(packet);

        /// <summary>
        /// Пакет Возраждение в мире
        /// </summary>
        private void _Handle07RespawnInWorld(PacketS07RespawnInWorld packet)
            => Game.Player.PacketRespawnInWorld(packet);

        /// <summary>
        /// Пакет расположения игрока, при старте, телепорт, рестарте и тп
        /// </summary>
        private void _Handle08PlayerPosLook(PacketS08PlayerPosLook packet)
        {
            if (packet.Action == PacketS08PlayerPosLook.EnumAction.Impulse)
            {
                Game.Player.Physics.ImpulseX = packet.X;
                Game.Player.Physics.ImpulseY = packet.Y;
                Game.Player.Physics.ImpulseZ = packet.Z;
            }
            else if (packet.Action == PacketS08PlayerPosLook.EnumAction.Moving
                || packet.Action == PacketS08PlayerPosLook.EnumAction.Begin)
            {
                Game.Player.PosX = packet.X;
                Game.Player.PosY = packet.Y;
                Game.Player.PosZ = packet.Z;
                Game.Player.RotationPrevYaw = Game.Player.RotationYaw = packet.Yaw;
                Game.Player.RotationPrevPitch = Game.Player.RotationPitch = packet.Pitch;
                if (packet.Action == PacketS08PlayerPosLook.EnumAction.Begin
                    && packet.IsSneaking)
                {
                    // Если мы сидели при выходе. Надо соблюдать все шаги
                    Game.Player.SetSneaking(true); // Фиксируем положение сидя
                    Game.Player.Sitting(); // Меняем размер на сидя
                    // Надо сгенерировать флаг для анимации,
                    // по умолчанию false по этому сразу вкл и тут же выкл
                    Game.Player.Movement.SetSneak(true); 
                    Game.Player.Movement.SetSneak(false);
                }
            }
            Game.Player.Physics.AwakenPhysics();
            Debug.Player = Game.Player.GetChunkPosition();
        }

        /// <summary>
        /// Пакет атрибут игрока
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private void _Handle0APlayerAttributes(PacketS0APlayerAttributes packet)
             => Game.Player.PacketPlayerAttributes(packet);

        /// <summary>
        /// Пакет анимации сущности
        /// </summary>
        private void _Handle0BAnimation(PacketS0BAnimation packet)
        {
            EntityBase entity = Game.World.GetEntityByID(packet.EntityId);
            if (entity != null && entity.Render != null)
            {
                switch (packet.Action)
                {
                    case PacketS0BAnimation.EnumAction.Moving:
                        entity.Render.SetMovingFlags(packet.Moving); break;
                    case PacketS0BAnimation.EnumAction.Code:
                        entity.Render.SetAnimationCode(packet.Code, packet.Speed); break;
                    case PacketS0BAnimation.EnumAction.CodeAdd:
                        entity.Render.SetAnimationCodeAdd(packet.Code, packet.Speed); break;
                    case PacketS0BAnimation.EnumAction.Stopping:
                        entity.Render.StoppingClip(packet.Code); break;
                    case PacketS0BAnimation.EnumAction.EyeOpen:
                        entity.Render.SetEyeOpen(true); break;
                    case PacketS0BAnimation.EnumAction.EyeClose:
                        entity.Render.SetEyeOpen(false); break;
                    case PacketS0BAnimation.EnumAction.Damage:
                        if (entity is PlayerClientOwner player)
                        {
                            player.DamageStarting(packet.Moving);
                        }
                        break;
                }
            }
        }

        /// <summary>
        /// Пакет спавна других игроков
        /// </summary>
        private void _Handle0CSpawnPlayer(PacketS0CSpawnPlayer packet)
        {
            // Игрок в видимости обзора, надо заспавнить
            // Или после смерти
            if (Game.Player.IdWorld == packet.IdWorld)
            {
                // После проверки, что оба в одном мире
                PlayerClient player = Game.ModClient.CreatePlayerClient(packet);

                player.SpawnPosition(packet.X, packet.Y, packet.Z);
                player.OnGround = packet.OnGround;
                player.SpawnRotation(packet.Yaw, packet.Pitch);
                player.Inventory.SetOutside(packet.Stacks);
                player.UpdateWatchedObjectsFromList(packet.Data);

                Game.World.SpawnEntityInWorld(player);
            }
        }

        /// <summary>
        /// Пакет спавна мобов
        /// </summary>
        private void _Handle0FSpawnMob(PacketS0FSpawnMob packet)
        {
            EntityBase entity = Ce.Entities.CreateEntityClient(packet.IndexEntity, Game.WorldRender.Entities);

            entity.SetEntityId(packet.Index);
            entity.SpawnPosition(packet.X, packet.Y, packet.Z);
            entity.OnGround = packet.OnGround;
            if (entity is EntityLiving entityLiving)
            {
                entityLiving.SpawnRotation(packet.Yaw, packet.Pitch);
                entityLiving.Inventory?.SetOutside(packet.Stacks);
            }
            entity.UpdateWatchedObjectsFromList(packet.Data);
            Game.World.SpawnEntityInWorld(entity);
        }

        /// <summary>
        /// Пакет смены видимых предметов у сущности
        /// </summary>
        private void _Handle10EntityEquipment(PacketS10EntityEquipment packet)
        {
            EntityBase entity = Game.World.GetEntityByID(packet.EntityId);
            if (entity != null && entity is EntityLiving entityLiving && entityLiving.Inventory != null)
            {
                entityLiving.Inventory.SetInventorySlotContents(packet.SlotId, packet.Stack);
            }
        }

        /// <summary>
        /// Пакет удаление сущностей
        /// </summary>
        private void _Handle13DestroyEntities(PacketS13DestroyEntities packet)
        {
            int count = packet.Ids.Length;
            for (int i = 0; i < count; i++)
            {
                 Game.World.RemoveEntityInWorld(packet.Ids[i]);
            }
        }

        /// <summary>
        /// Пакет перемещения сущности
        /// </summary>
        private void _Handle14EntityMotion(PacketS14EntityMotion packet)
        {
           // Game.World
            EntityBase entity = Game.World.GetEntityByID(packet.EntityId);
            if (entity != null)
            {
                entity.PosServerX = packet.X;
                entity.PosServerY = packet.Y;
                entity.PosServerZ = packet.Z;
                
                entity.OnGround = packet.OnGround;
                entity.SetPhysicsSleepDebug(packet.Sleep);

                if (entity is EntityLiving entityLiving)
                {
                    entityLiving.RotationServerYaw = packet.Yaw;
                    entityLiving.RotationServerPitch = packet.Pitch;

                    //entityLiving.SetMotionServer(
                    //    packet.GetPos(), packet.GetYaw(), packet.GetPitch(),
                    //    packet.OnGround());
                }
                //else if (entity is EntityItem entityItem)
                //{
                //    entityItem.SetMotionServer(packet.GetPos(), packet.OnGround());
                //}
                //else if (entity is EntityThrowable entityThrowable)
                //{
                //    entityThrowable.SetMotionServer(packet.GetPos(), packet.OnGround());
                //}
            }
        }

        /// <summary>
        /// Пакет статуса игрока, умирае или конец игры
        /// </summary>
        private void _Handle19DeathOrFinish(PacketS19DeathOrFinish packet)
            => Game.Player.PacketDeathOrFinish(packet);

        /// <summary>
        /// Пакет дополнительных данных сущности
        /// </summary>
        private void _Handle1CEntityMetadata(PacketS1CEntityMetadata packet)
        {
            EntityBase entity = Game.World.GetEntityByID(packet.EntityId);
            if (entity != null && packet.Data.Length > 0)
            {
                entity.UpdateWatchedObjectsFromList(packet.Data);
            }
        }

        /// <summary>
        /// Замер скорости закачки чанков.
        /// Обрабатываем сразу, не дожидаясь такта
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private void _Handle20ChunkSend(PacketS20ChunkSend packet)
            => Game.Player.PacketChunckSend(packet);

        /// <summary>
        /// Пакет изменённые псевдо чанки
        /// </summary>
        private void _Handle21ChunkData(PacketS21ChunkData packet)
        {
            long time = Game.Time();
            if (Game.World.ChunkPrClient.PacketChunckData(packet))
            {
                // Считаем время
                _countReceiveChunk++;
                _timeReceiveChunk += Game.Time() - time;
            }
            Debug.BlockChange = "ChunkData: " + packet.FlagsYAreas;
        }

        /// <summary>
        /// Пакет много изменённых блоков
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private void _Handle22MultiBlockChange(PacketS22MultiBlockChange packet)
        {
            packet.ReceivedBlocks(Game.World);
            Debug.BlockChange = "MultiBlock: " + packet.Count();
        }

        /// <summary>
        /// Пакет один изменённый блок
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private void _Handle23BlockChange(PacketS23BlockChange packet)
        {
            Game.World.SetBlockState(packet.GetBlockPos(), packet.GetBlockState(), BlockFlag.None);
            if ((packet.Progress & 1 << 7) != 0)
            {
                // Удаление
                Game.World.SetBlockDestroy(packet.GetBlockPos(), 0);
            }
            else if(packet.Progress != 0)
            {
                Game.World.SetBlockDestroy(packet.GetBlockPos(), packet.Progress);
            }
            Debug.BlockChange = "BlockChange";
        }

        /// <summary>
        /// Пакет звукового эффекта в глобальных координатах мира
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private void _Handle29SoundEffect(PacketS29SoundEffect packet)
            => Game.PlaySound(packet.SoundId, packet.X, packet.Y, packet.Z, packet.Volume, packet.Pitch);

        /// <summary>
        /// Пакет эффектов частички
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private void _Handle2AParticles(PacketS2AParticles packet)
            => Game.World.SpawnParticle(packet.PacketId, packet.Count, packet.GetPosition(), 
                packet.GetOffset(), packet.Motion, packet.Parameter);

        /// <summary>
        /// Пакет изменения погоды
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private void _Handle2BEnvironment(PacketS2BEnvironment packet)
            => Game.World.Settings.Environment.SetEnvironmentClient(packet.EnvironmentId);

        /// <summary>
        /// Пакет менеджера навигации
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private void _Handle2CNavigatorManager(PacketS2CNavigatorManager packet)
            => Game.Player.PacketNavigatorManager(packet);

        /// <summary>
        /// Пакет управления передвежением и изменением слота
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private void _Handle2FSetSlot(PacketS2FSetSlot packet)
            => Game.Player.PacketSetSlot(packet);

        /// <summary>
        /// Пакет окна списка предметов, стартово все придметы игрока
        /// </summary>
        private void _Handle30WindowItems(PacketS30WindowItems packet)
        {
            if (packet.IsInventory)
            {
                Game.Player.Inventory.SetAll(packet.Stacks);
            }
            else
            {
                Game.ModClient.Screen.AcceptNetworkPackage(packet);
            }
        }

        /// <summary>
        /// Пакет получения сообщения с сервера
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private void _Handle3AMessage(PacketS3AMessage packet)
            => Game.Player.PacketMessage(packet);

        /// <summary>
        /// Пакет атрибут игрока
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private void _Handle39PlayerAbilities(PacketS39PlayerAbilities packet)
            => Game.Player.PacketPlayerAbilities(packet);

        #endregion
    }
}
