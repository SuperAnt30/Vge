using Mvk2.Entity;
using Mvk2.Entity.Damage;
using Mvk2.Entity.List;
using Mvk2.Entity.Particle;
using Mvk2.Gui;
using Mvk2.Network;
using Mvk2.Renderer.World;
using Mvk2.World;
using Mvk2.World.Biome;
using Mvk2.World.BlockEntity;
using System;
using Vge.Entity.Player;
using Vge.Games;
using Vge.Gui.Huds;
using Vge.Network;
using Vge.Network.Packets.Server;
using Vge.Renderer.World;
using Vge.World;
using WinGL.Actions;

namespace Mvk2.Games
{
    /// <summary>
    /// Объект игрового мода для клиентской части, для Малювеки 2
    /// </summary>
    public class GameModClientMvk : GameModClient
    {
        /// <summary>
        /// Объект окна малювек
        /// </summary>
        private readonly WindowMvk _windowMvk;

        /// <summary>
        /// Игрок мода, на клиенте
        /// </summary>
        public PlayerClientOwnerMvk Player { get; private set; }

        /// <summary>
        /// Объект работы с пакетами
        /// </summary>
        private ProcessClientPacketsMvk _packets;

        public GameModClientMvk(WindowMvk window) : base(window)
        {
            _windowMvk = window;
            Colors.CreateGrass(Biomes.ColorsGrass);
            Colors.CreateWater(Biomes.ColorsWater);
            DamageSourceMvk.Initialize();
#if DEBUG
            Console.WriteLine("_construct GameModClientMvk");
#endif
        }

        public override void Init(GameBase game)
        {
            base.Init(game);
            _packets = new ProcessClientPacketsMvk(game);
        }

        /// <summary>
        /// Корректировка блоков, сущностей и прочего перед инициализации миров, 
        /// тут только сетевой!
        /// Для инициализация ID сущностей и подобного.
        /// </summary>
        public override void CorrectObjects(PacketS02LoadingGame packet)
        {
            base.CorrectObjects(packet);
            // Присвоение корректных ID
            EntitiesRegMvk.InitId();
            BlocksEntityRegMvk.InitId();
            EntitiesFXRegMvk.InitId();

        }

        /// <summary>
        /// Создать настройки мира по id
        /// </summary>
        public override WorldSettings CreateWorldSettings(byte id)
        {
#if DEBUG
            Console.WriteLine("_function GameModClientMvk.CreateWorldSettings " + id);
#endif
            // Определяем настройки, в зависимости от мира
            if (id == 2)
            {
                Game.WorldRender.WorldStarted(new SkyRender(Game.Player, Game.WorldRender));
                return new WorldSettingsNightmare();
            }

            Game.WorldRender.WorldStarted(new SkyIslandRender(
                Game.Player, Game.WorldRender, _windowMvk.GetRender()));
            return new WorldSettingsIsland();
        }

        /// <summary>
        /// Мир остановлен, стоп и смена мира
        /// </summary>
        public override void WorldStoped()
        {
#if DEBUG
            Console.WriteLine("_function GameModClientMvk.ExitWorld");
#endif
            Game.WorldRender.WorldStopping();
        }

        /// <summary>
        /// Создать объект сетевого игрока
        /// </summary>
        public override PlayerClient CreatePlayerClient(PacketS0CSpawnPlayer packet)
            => new PlayerClientMvk(Game, packet.Index, packet.Uuid, packet.Login, packet.IdWorld);

        /// <summary>
        /// Создать объект игрока владельца
        /// </summary>
        public override PlayerClientOwner CreatePlayerClientOwner()
        {
            Player = new PlayerClientOwnerMvk(Game);
            return Player;
        }

        /// <summary>
        /// Создать объект индикация
        /// </summary>
        public override HudBase CreateHud() => new HudMvk(Game, _windowMvk.GetRender());

        /// <summary>
        /// Инициализация пакета пришедшие с сервера
        /// </summary>
        public override IPacket PacketsInit(byte id) => _packets.PacketsInit(id);

        /// <summary>
        /// Вызов самого пакета
        /// </summary>
        public override void ReceivePacket(IPacket packet) => _packets.ReceivePacket(packet);

        #region Key

        /// <summary>
        /// Клавиша нажата
        /// </summary>
        public override void OnKeyDown(Keys keys)
        {
            switch (keys)
            {
                // Окно чата Клавиша "T" или "~"
                case Keys.T: case Keys.Oemtilde: _windowMvk.LScreenMvk.Chat(); break;
                // скрин инвентаря
                case Keys.E: _windowMvk.LScreenMvk.Inventory(); break;
                // скрин навигатора
                case Keys.M: Player.NavigatorScreenDraw(); break;
                // скрин хранилища
                case Keys.R: _windowMvk.LScreenMvk.StorageDebug(); break;
                // скрин креативного инвентаря
                case Keys.C: 
                    if (Player.CreativeMode) _windowMvk.LScreenMvk.CreativeInventory(); break;
                case Keys.F5: Player.ViewCameraNext(); break;
                // Скрин
                case Keys.F6: DebugMvk.ScreenFileBiomeArea(Game); break;
                // DrawOrto
                case Keys.F7: Player.DebugOrtoNext(); break;
                    
            }
        }

        #endregion
    }
}
