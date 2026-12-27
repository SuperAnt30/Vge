using Vge.Entity.Player;
using Vge.NBT;
using Vge.Network.Packets.Server;

namespace Vge.Entity.Attributes
{
    /// <summary>
    /// Объект отвечает за состояние игрока
    /// </summary>
    public class ConditionPlayerServer : ConditionPlayer
    {
        /// <summary>
        /// Объект игрока
        /// </summary>
        private readonly PlayerServer _player;

        public ConditionPlayerServer(PlayerServer player) : base(player)
            => _player = player;

        /// <summary>
        /// Респавн, нужен только для игрока
        /// </summary>
        public override void Respawn()
        {
            SetAir(GetAirMax());
            SetHealth(GetHelathMax());
        }

        /// <summary>
        /// Сгенерировать массив всех параметров для передачи по сети
        /// </summary>
        public override int[] ToAllArray() => new int[]
        {
            _air
        };

        /// <summary>
        /// Задать параметр кислорода
        /// </summary>
        public override void SetAir(short air)
        {
            _air = air;
            _player.SendPacket(new PacketS0APlayerAttributes(0, _air, false));
        }

        #region NBT

        protected override void _WriteToNBT(TagCompound nbt)
        {
            //nbt.SetShort("Health", (short)(GetHealth() * 10));
            //nbt.SetShort("Air", GetAir());
        }

        protected override void _ReadFromNBT(TagCompound nbt)
        {
            //SetHealth(nbt.GetShort("Health") / 10f);
            //SetAir(nbt.GetShort("Air"));
        }

        #endregion
    }
}
