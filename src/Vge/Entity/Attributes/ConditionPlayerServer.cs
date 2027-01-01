using System;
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

        /// <summary>
        /// Счётчик паузы для выносливости
        /// </summary>
        private int _pauseAmount;

        public ConditionPlayerServer(PlayerServer player) : base(player)
            => _player = player;

        /// <summary>
        /// Респавн
        /// </summary>
        public override void Respawn()
        {
            base.Respawn();
            SetEnergy((short)GetEnergyMax());
            SetStamina(_staminaMax);
            SetHunger((short)GetHungerMax());
        }

        /// <summary>
        /// Сгенерировать массив всех параметров для передачи по сети
        /// </summary>
        public override int[] ToAllArray() => new int[]
        {
            _hunger, _air, _stamina, _energy
        };

        /// <summary>
        /// Задать параметр голода
        /// </summary>
        public override void SetHunger(short value)
        {
            _hunger = value;
            _player.SendPacket(new PacketS0APlayerAttributes(0, _hunger, false));
        }

        /// <summary>
        /// Задать параметр кислорода
        /// </summary>
        public override void SetAir(short value)
        {
            _air = value;
            _player.SendPacket(new PacketS0APlayerAttributes(1, _air, false));
        }

        /// <summary>
        /// С какой скоростью востанавливается килсород
        /// </summary>
        protected override int _GetAirAddPoint(int point) 
            => point + _player.Attributes.GetAgilityStamina();

        /// <summary>
        /// Увеличть выносливость
        /// </summary>
        private void _StaminaAdd(int point)
        {
            if (_stamina < _staminaMax)
            {
                point *= _player.Attributes.GetAgilityStamina();
                int value = _stamina;
                value += point;
                if (value > _staminaMax) value = _staminaMax;
                SetStamina((short)value);
            }
        }

        /// <summary>
        /// Уменьшить выносливость
        /// </summary>
        public void StaminaMinus(short point)
        {
            int pause = point == 0 ? 2 : point * 10; 
            if (pause > _pauseAmount) _pauseAmount = pause;

            if (_stamina > 0)
            {
                short value = _stamina;
                value -= point;
                if (value < 0) value = 0;
                SetStamina(value);
            }
        }

        /// <summary>
        /// Задать параметр выносливости
        /// </summary>
        public override void SetStamina(short value)
        {
            _stamina = value;
            _player.SendPacket(new PacketS0APlayerAttributes(2, _stamina, false));
        }

        /// <summary>
        /// Задать параметр энергии
        /// </summary>
        public override void SetEnergy(short value)
        {
            base.SetEnergy(value);
            _player.SendPacket(new PacketS0APlayerAttributes(3, _energy, false));
        }

        /// <summary>
        /// Уменьшить энергии
        /// </summary>
        public void EnergyMinus()
        {
            if (_energy > 0)
            {
                short value = _energy;
                value--;
                SetEnergy(value);
            }
        }

        /// <summary>
        /// Каждый такт на сервере, покуда только для игроков
        /// </summary>
        public override void UpdateServer()
        {
            if (_pauseAmount > 0) _pauseAmount--;

            // С какой скоростью востанавливается выносливость
            int point = 2;
            if (_player.HasInput() && _player.DeltaY == 0)
            {
                // Зажата клавиша какая-то клавиша
                if (_player.IsSneaking() && !_player.IsPositionChange())
                {
                    // Просто сидим не двигаемся, ускоряем вынос
                    point = 3;
                }
                else if (_pauseAmount == 0)
                {
                    // Иначе через такт добовляем задержку чтоб в 2 раза медленее подымался
                    point = 1;
                }
            }
            else if(_pauseAmount == 0 && (_player.IsClimb() || _player.IsInLiquid()))
            {
                // Доп пауза, чтоб нельзя было всплыть и залесть когда нет выноса
                _pauseAmount = 2;
            }
            //Console.WriteLine(_pauseAmount + " " + point);

            if (_pauseAmount == 0)
            {
                _StaminaAdd(point);
            }

            if (!_player.CreativeMode && _player.GetWorldServer().TickCounter % 600 == 0)
            {
                // Каждый 30 секунд тут
                EnergyMinus();
            }
        }

        #region NBT

        protected override void _WriteToNBT(TagCompound nbt)
        {
            nbt.SetShort("Hunger", GetHunger());
            nbt.SetShort("Stamina", GetStamina());
            nbt.SetShort("Energy", GetEnergy());
        }

        protected override void _ReadFromNBT(TagCompound nbt)
        {
            SetHunger(nbt.GetShort("Hunger"));
            SetStamina(nbt.GetShort("Stamina"));
            SetEnergy(nbt.GetShort("Energy"));

            //SetStamina(220);
            SetEnergy((short)GetEnergyMax());
            SetHunger((short)GetHungerMax());
        }

        #endregion
    }
}
