using Vge.Entity.Player;
using Vge.NBT;
using Vge.Network.Packets.Server;

namespace Vge.Entity.Attributes
{
    /// <summary>
    /// Объект отвечает за состояние игрока для сервера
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
            _air, _stamina, _energy
        };

        /// <summary>
        /// Задать параметр кислорода
        /// </summary>
        public override void SetAir(short value)
        {
            _air = value;
            _player.SendPacket(new PacketS0APlayerAttributes(0, _air, false));
        }

        /// <summary>
        /// Задать параметр выносливости
        /// </summary>
        public override void SetStamina(short value)
        {
            _stamina = value;
            _player.SendPacket(new PacketS0APlayerAttributes(1, _stamina, false));
        }

        /// <summary>
        /// Задать параметр энергии
        /// </summary>
        public override void SetEnergy(short value)
        {
            _energy = value;
            _player.SendPacket(new PacketS0APlayerAttributes(2, _energy, false));
        }

        #region NBT

        protected override void _WriteToNBT(TagCompound nbt)
        {
            nbt.SetShort("Stamina", GetStamina());
            nbt.SetShort("Energy", GetEnergy());
        }

        protected override void _ReadFromNBT(TagCompound nbt)
        {
            SetStamina(nbt.GetShort("Stamina"));
            SetEnergy(nbt.GetShort("Energy"));

            //SetStamina(220);
            //SetEnergy(380);
        }

        #endregion
    }
}
