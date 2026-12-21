using Vge.Entity;
using Vge.Entity.Particle;
using Vge.Entity.Player;
using Vge.Gui.Huds;
using Vge.Gui.Screens;
using Vge.Item;
using Vge.Network;
using Vge.Network.Packets.Server;
using Vge.Renderer.World;
using Vge.Util;
using Vge.World;
using Vge.World.Block;
using Vge.World.BlockEntity;
using WinGL.Actions;

namespace Vge.Games
{
    /// <summary>
    /// Объект игрового мода для клиентской части, этот объект наследуется другими проектами
    /// </summary>
    public class GameModClient
    {
        /// <summary>
        /// Основной клиент
        /// </summary>
        public GameBase Game { get; private set; }
        /// <summary>
        /// Цвета биомов
        /// </summary>
        public readonly ColorsBiom Colors = new ColorsBiom();
        /// <summary>
        /// Объект окна
        /// </summary>
        protected readonly WindowMain _window;

        public GameModClient(WindowMain window) => _window = window;

        public virtual void Init(GameBase game)
        {
            Game = game;
        }

        /// <summary>
        /// Объект экрана
        /// </summary>
        public ScreenBase Screen => _window.Screen;

        /// <summary>
        /// Объект экрана
        /// </summary>
        public LaunchScreen LScreen => _window.LScreen;

        /// <summary>
        /// Инициализация после старта игры, когда уже все блоки и сущности загружены
        /// </summary>
        public virtual void InitAfterStartGame() { }

        /// <summary>
        /// Корректировка блоков, сущностей и прочего перед инициализации миров, 
        /// тут только сетевой!
        /// Для инициализация ID сущностей и подобного.
        /// </summary>
        public virtual void CorrectObjects(PacketS02LoadingGame packet)
        {
            // В начальном запуске сразу передаём массивы таблиц 
            EntitiesFXReg.Correct(new CorrectTable(packet.EntitiesFX));
            BlocksReg.Correct(new CorrectTable(packet.Blocks));
            ItemsReg.Correct(new CorrectTable(packet.Items));
            EntitiesReg.Correct(new CorrectTable(packet.Entities));
            BlocksEntityReg.Correct(new CorrectTable(packet.BlocksEntity));
        }

        /// <summary>
        /// Создать настройки мира по id
        /// </summary>
        public virtual WorldSettings CreateWorldSettings(byte id) => null;

        /// <summary>
        /// Мир остановлен, стоп и смена мира
        /// </summary>
        public virtual void WorldStoped() { }

        /// <summary>
        /// Создать объект сетевого игрока
        /// </summary>
        public virtual PlayerClient CreatePlayerClient(PacketS0CSpawnPlayer packet)
            => new PlayerClient(Game, packet.Index, packet.Uuid, packet.Login, packet.IdWorld);

        /// <summary>
        /// Создать объект игрока владельца
        /// </summary>
        public virtual PlayerClientOwner CreatePlayerClientOwner() 
            => new PlayerClientOwner(Game);

        /// <summary>
        /// Создать объект индикация
        /// </summary>
        public virtual HudBase CreateHud() => new HudDebug(Game);

        /// <summary>
        /// Инициализация пакета пришедшие с сервера
        /// </summary>
        public virtual IPacket PacketsInit(byte id) => null;

        /// <summary>
        /// Вызов самого пакета
        /// </summary>
        public virtual void ReceivePacket(IPacket packet) { }

        #region Key

        /// <summary>
        /// Клавиша нажата
        /// </summary>
        public virtual void OnKeyDown(Keys keys) { }

        #endregion
    }
}
