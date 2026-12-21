using Mvk2.Command;
using Mvk2.Entity;
using Mvk2.Entity.Damage;
using Mvk2.Entity.List;
using Mvk2.Entity.Particle;
using Mvk2.Network;
using Mvk2.World.BlockEntity;
using System;
using Vge.Command;
using Vge.Entity.Player;
using Vge.Games;
using Vge.Network;

namespace Mvk2.Games
{
    /// <summary>
    /// Объект игрового мода для серверной части, для Малювеки 2
    /// </summary>
    public class GameModServerMvk : GameModServer
    {
        /// <summary>
        /// Объект работы с пакетами
        /// </summary>
        private ProcessServerPacketsMvk _packets;

        public GameModServerMvk() : base()
        {
            DamageSourceMvk.Initialize();
#if DEBUG
            Console.WriteLine("_construct GameModServerMvk");
#endif
        }

        /// <summary>
        /// Инициализация при создании сервера, в начале.
        /// </summary>
        public override void Init(GameServer server)
        {
            base.Init(server);
            _packets = new ProcessServerPacketsMvk(Server);
        }

        /// <summary>
        /// Создать объект сетевого игрока
        /// </summary>
        public override PlayerServer CreatePlayerServer(string login, string token, SocketSide socketSide)
            => new PlayerServerMvk(login, token, socketSide, Server);

        /// <summary>
        /// Корректировка блоков, сущностей и прочего перед инициализации миров, 
        /// тут для сервера и/или сингла!
        /// Для инициализация ID сущностей и подобного.
        /// </summary>
        public override void CorrectObjects()
        {
            base.CorrectObjects();
            // Присвоение корректных ID
            EntitiesRegMvk.InitId();
            BlocksEntityRegMvk.InitId();
            EntitiesFXRegMvk.InitId();
        }

        /// <summary>
        /// Инициализация, регистрация комманд
        /// </summary>
        public override void InitCommand(ManagerCommand managerCommand)
            => ManagerCommandMvk.Init(Server, managerCommand);

        /// <summary>
        /// Инициализация пакета пришедшие с клиента
        /// </summary>
        public override IPacket PacketsInit(byte index) => _packets.PacketsInit(index);

        /// <summary>
        /// Вызов самого пакета
        /// </summary>
        public override void ReceivePacket(SocketPacket sp) => _packets.ReceivePacket(sp);
    }
}
