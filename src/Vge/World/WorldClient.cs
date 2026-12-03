using System;
using System.Runtime.CompilerServices;
using Vge.Entity;
using Vge.Event;
using Vge.Games;
using Vge.Network.Packets.Server;
using Vge.Renderer.World;
using Vge.Util;
using Vge.World.Block;
using Vge.World.Chunk;
using WinGL.Util;

namespace Vge.World
{
    /// <summary>
    /// Клиентский объект мира
    /// </summary>
    public class WorldClient : WorldBase
    {
        /// <summary>
        /// Посредник клиентоского чанка
        /// </summary>
        public readonly ChunkProviderClient ChunkPrClient;
        /// <summary>
        /// Мир для рендера
        /// </summary>
        public readonly WorldRenderer WorldRender;
        /// <summary>
        /// Объект игры
        /// </summary>
        public readonly GameBase Game;

        /// <summary>
        /// Флаг на изминение количество чанков
        /// </summary>
        private bool _flagDebugChunkMappingChanged;

        #region FX

        /// <summary>
        /// Кеш чанков 5×5 вокруг игрока на текущий тик. null — чанка нет или не загружен
        /// </summary>
        private readonly ChunkRender[] _cacheChunks = new ChunkRender[25];
        /// <summary>
        /// Координаты чанка в углу кеша
        /// </summary>
        private int _cacheCx, _cacheCz;
        /// <summary>
        /// Состояние генератора xorshift32
        /// </summary>
        private uint _rnd = 2463534242;
        /// <summary>
        /// Максимальное количество блоков
        /// </summary>
        private int _numberBlocks;

        #endregion

        public WorldClient(GameBase game) : base(512)
        {
            Game = game;
            IsRemote = true;
            Rnd = new Rand();
           
           // Settings = new WorldSettings();
            WorldRender = game.WorldRender;
            ChunkPr = ChunkPrClient = new ChunkProviderClient(this);
            Filer = new Profiler(game.Log, "[Client] ");
            ChunkPrClient.ChunkMappingChanged += _ChunkPrClient_ChunkMappingChanged;
            WorldRender.Starting();
        }

        /// <summary>
        /// Внести лог
        /// </summary>
        public override void SetLog(string logMessage, params object[] args)
            => Filer.Log.Client(logMessage, args);

        /// <summary>
        /// Получить время в тактах объекта Stopwatch с момента запуска проекта
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public override long ElapsedTicks() => Game.ElapsedTicks();

        /// <summary>
        /// Получить тактовое время мира
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public uint GetTickCounter() => Settings == null ? 0 : Settings.Environment.TickCounter;

        private void _ChunkPrClient_ChunkMappingChanged(object sender, System.EventArgs e)
            => _flagDebugChunkMappingChanged = true;

        /// <summary>
        /// Такт выполнения
        /// </summary>
        public void UpdateClient()
        {
            Settings.Environment.UpdateClient();

            Filer.StartSection("Entities");
            _UpdateEntities();
            Filer.EndSection();

            _DoVoidFogParticles();


            if (Ce.IsDebugDrawChunks && _flagDebugChunkMappingChanged)
            {
                _flagDebugChunkMappingChanged = false;
                OnTagDebug(Debug.Key.ChunkClient.ToString(), ChunkPr.GetListDebug());
            }
        }

        /// <summary>
        /// Останавливаем мир, НЕ смена миров
        /// </summary>
        public void Stopping()
        {
            WorldRender.Stopping();
            ChunkPrClient.Stopping();
            Game.ModClient.WorldStoped();
#if DEBUG
            Console.WriteLine("_function WorldClient.Stopping");
#endif
        }

        /// <summary>
        /// Пакет Возраждение в мире
        /// </summary>
        public void PacketRespawnInWorld(PacketS07RespawnInWorld packet)
        {
            Game.ModClient.WorldStoped();
            ChunkPr.Settings.SetHeightChunks(packet.NumberChunkSections);
            Settings = Game.ModClient.CreateWorldSettings(packet.IdSetting);
            Game.WorldRender.WorldRenderInitSetting();
            Settings.PacketRespawnInWorld(packet);
            Collision.Init();
            Group.Init();
        }

        #region Mark

        /// <summary>
        /// Сделать запрос перерендера выбранной облости псевдочанков
        /// </summary>
        public void AreaModifiedToRender(int c0x, int c0y, int c0z, int c1x, int c1y, int c1z)
        {
            int x, y, z;
            if (c0y < 0) c0y = 0;
            if (c1y > ChunkPr.Settings.NumberSectionsLess) c1y = ChunkPr.Settings.NumberSectionsLess;
            for (x = c0x; x <= c1x; x++)
            {
                for (z = c0z; z <= c1z; z++)
                {
                    ChunkRender chunk = ChunkPrClient.GetChunkRender(x, z);
                    if (chunk != null)
                    {
                        for (y = c0y; y <= c1y; y++)
                        {
                            chunk.ModifiedToRender(y);
                        }
                    }
                }
            }
        }

        /// <summary>
        /// Отметить блок для обновления
        /// </summary>
        public override void MarkBlockForUpdate(int x, int y, int z)
            => AreaModifiedToRender((x - 1) >> 4, (y - 1) >> 4, (z - 1) >> 4,
                (x + 1) >> 4, (y + 1) >> 4, (z + 1) >> 4);

        /// <summary>
        /// Отметить блоки для обновления
        /// </summary>
        public override void MarkBlockRangeForUpdate(int x0, int y0, int z0, int x1, int y1, int z1)
            => AreaModifiedToRender((x0 - 1) >> 4, (y0 - 1) >> 4, (z0 - 1) >> 4,
                (x1 + 1) >> 4, (y1 + 1) >> 4, (z1 + 1) >> 4);

        #endregion

        #region Entity

        /// <summary>
        /// Возвращает сущностьь с заданным идентификатором или null, если он не существует в этом мире.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public EntityBase GetEntityByID(int id)
        {
            if (id == Game.Player.Id) return Game.Player;
            return LoadedEntityList.Get(id);
        }

        /// <summary>
        /// Удаление сущности по индексу в текущем мире
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void RemoveEntityInWorld(int id) => GetEntityByID(id)?.SetDead();
            

        protected override void _UpdateEntity(EntityBase entity)
        {
            if (entity.AddedToChunk)
            {
                entity.UpdateClient(this, Game.DeltaTime);
            }
            base._UpdateEntity(entity);
        }

        protected override void _OnEntityAdded(EntityBase entity)
        {
            base._OnEntityAdded(entity);
            entity.SpawnClient();
        }

        /// <summary>
        /// Вызывается для всех World, когда сущность выгружается или уничтожается. 
        /// В клиентских мирах освобождает любые загруженные текстуры.
        /// В серверных мирах удаляет сущность из трекера сущностей.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        protected override void _OnEntityRemoved(EntityBase entity)
        {
            base._OnEntityRemoved(entity);
            entity.Dispose();
        }

        #endregion

        #region Entity Particle

        /// <summary>
        /// Заспавнить частицы
        /// </summary>
        public override void SpawnParticle(ushort particleId,
            int count, Vector3 pos, Vector3 offset, float motion, int parameter)
        {
            ParticlesRenderer particles = Game.WorldRender.Particles;

            if (count == 1)
            {
                particles.Spawn(particleId, pos, offset * motion, parameter);
            }
            else
            {
                if (!Options.ParticlesMany)
                {
                    count /= 4;
                    if (count < 1) count = 1;
                }

                Vector3 of;
                Vector3 m = new Vector3(0);
                for (int i = 0; i < count; i++)
                {
                    of = new Vector3(
                        (Rnd.NextFloat() - .5f) * offset.X,
                        (Rnd.NextFloat() - .5f) * offset.Y,
                        (Rnd.NextFloat() - .5f) * offset.Z);
                    if (motion > 0)
                    {
                        m = new Vector3(
                            (Rnd.NextFloat() - .5f) * motion,
                            (Rnd.NextFloat() - .5f) * motion,
                            (Rnd.NextFloat() - .5f) * motion);
                    }
                    particles.Spawn(particleId, pos + of, m, parameter);
                }
            }
        }

        /// <summary>
        /// Обработка ближайших блоков для эффектов звуков и анимации, только у клиента
        /// </summary>
        public void _DoVoidFogParticles()
        {
            long timeBegin = Game.ElapsedTicks();
            int countChunk0 = Game.Player.OverviewCircles.Count;

            if (countChunk0 > 0)
            {
                _numberBlocks = Game.Player.OverviewCircles[0].Settings.NumberBlocks;

                int px = Mth.Floor(Game.Player.PosX);
                int py = Mth.Floor(Game.Player.PosY);
                int pz = Mth.Floor(Game.Player.PosZ);

                // Пробы с радиусом 32 дают смещение -31..31: это всегда укладывается в 5 чанков по каждой оси
                _cacheCx = (px - 31) >> 4;
                _cacheCz = (pz - 31) >> 4;
                for (int i = 0; i < 5; i++)
                {
                    for (int j = 0; j < 5; j++)
                    {
                        ChunkRender chunk = (ChunkRender)GetChunk(_cacheCx + i, _cacheCz + j);
                        // Проверку загрузки делаем здесь один раз, а не на каждую пробу
                        _cacheChunks[i * 5 + j] = chunk != null && chunk.IsChunkPresent ? chunk : null;
                    }
                }

                for (int i = 0; i < 667; i++)
                {
                    _DisplayTick(px, py, pz, 4);  // радиус 16: плотно рядом
                    _DisplayTick(px, py, pz, 5);  // радиус 32: редко вдали
                }

                // Обязательные, до 12 чанков
                ChunkRender chunkRender;
                
                int countChunk = countChunk0 > 481 ? 481 : countChunk0;
                for (int i = 0; i < countChunk; i++)
                {
                    chunkRender = Game.Player.OverviewCircles[i];
                    if (chunkRender != null && chunkRender.IsChunkPresent)
                    {
                        chunkRender.RequiredRandomDisplayTick();
                    }
                }

                for (int i = 0; i < 25; i++)
                {
                    _cacheChunks[i] = null;
                }
            }

            float time = (Game.ElapsedTicks() - timeBegin) / (float)Ticker.TimerFrequency;
            Debug.ParticlesTime = (Debug.ParticlesTime * 15f + time) / 16f;
        }

        #endregion

        /// <summary>
        /// Одна проба: случайный блок вокруг игрока, чаще ближе (треугольное распределение)
        /// </summary>
        /// <param name="bits">4 — радиус 16, 5 — радиус 32</param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private void _DisplayTick(int px, int py, int pz, int bits)
        {
            // Один шаг xorshift32 на всю пробу
            uint r = _rnd;
            r ^= r << 13;
            r ^= r >> 17;
            r ^= r << 5;
            _rnd = r;

            // Шесть чисел 0..2^bits-1 из одного: разность пары даёт смещение с пиком в нуле
            int mask = (1 << bits) - 1;
            int y = py + (int)(r & mask) - (int)((r >> bits) & mask);
            if (y < 0 || y >= _numberBlocks) return;
            int x = px + (int)((r >> (bits * 2)) & mask) - (int)((r >> (bits * 3)) & mask);
            int z = pz + (int)((r >> (bits * 4)) & mask) - (int)((r >> (bits * 5)) & mask);

            // Чанк из кеша по индексу, без поиска
            ChunkRender chunk = _cacheChunks[((x >> 4) - _cacheCx) * 5 + (z >> 4) - _cacheCz];
            if (chunk == null) return;

            BlockState blockState = chunk.GetBlockState(x & 15, y, z & 15);
            BlockBase block = blockState.GetBlock();
            if (block.IsRandomDisplayTick)
            {
                block.RandomDisplayTick(this, new BlockPos(x, y, z), blockState);
            }
        }

        #region Sound

        /// <summary>
        /// Проиграть звуковой эффект, кто отслеживает entityId сущность
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public override void PlaySound(int key, Vector3 pos, float volume, float pitch, int entityId = 0)
            => Game.PlaySound(key, pos.X, pos.Y, pos.Z, volume, pitch);

        /// <summary>
        /// Проиграть звуковой эффект, по дистанции
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public override void PlaySoundDistance(int key, Vector3 pos, float volume, float pitch, float distance = 48f)
            => Game.PlaySound(key, pos.X, pos.Y, pos.Z, volume, pitch);  

        #endregion

        public override void DebugString(string logMessage, params object[] args)
            => Debug.DebugString = string.Format(logMessage, args);

        public override string ToString()
        {
            string calendar = Settings == null ? "Null" : Settings.Environment.ToString();
            return "\r\nChPr " + ChunkPrClient.ToString()
                + "\r\nCalendar " + calendar;
        } 

        /// <summary>
        /// Событие любого объекта с сервера для отладки
        /// </summary>
        public event StringEventHandler TagDebug;
        public void OnTagDebug(string title, object tag)
            => TagDebug?.Invoke(this, new StringEventArgs(title, tag));
    }
}
