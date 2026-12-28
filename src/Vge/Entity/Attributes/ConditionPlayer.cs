using System.Runtime.CompilerServices;
using Vge.Entity.Player;

namespace Vge.Entity.Attributes
{
    /// <summary>
    /// Объект отвечает за состояние игрока
    /// </summary>
    public abstract class ConditionPlayer : ConditionBase
    {
        /// <summary>
        /// Объект игрока
        /// </summary>
        private readonly PlayerBase _player;

        /// <summary>
        /// Выносливость
        /// </summary>
        protected short _stamina;
        /// <summary>
        /// Энергия
        /// </summary>
        protected short _energy;
        /// <summary>
        /// Голод
        /// </summary>
        protected short _hunger;

        public ConditionPlayer(PlayerBase player) : base(player)
            => _player = player;

        #region Air

        /// <summary>
        /// Максимальное количество кислорода.
        /// 300 = 15 сек
        /// </summary>
        public override short GetAirMax() => 200;

        #endregion

        #region Helath

        /// <summary>
        /// Максимальное значение здоровья сущности
        /// </summary>
        public override float GetHelathMax() => 10;

        #endregion

        #region Stamina

        /// <summary>
        /// Увеличть выносливость
        /// </summary>
        public void StaminaAdd()
        {
            if (GetStamina() < GetStaminaMax())
            {
                short value = _stamina;
                value += 2;
                if (value > GetStaminaMax()) value = GetStaminaMax();
                SetStamina(value);
            }
        }

        /// <summary>
        /// Уменьшить выносливость
        /// </summary>
        public void StaminaMinus(short point)
        {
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
        public virtual void SetStamina(short value) => _stamina = value;
        /// <summary>
        /// Получить параметр выносливости
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public short GetStamina() => _stamina;
        /// <summary>
        /// Максимальное количество выносливости.
        /// 500 = 25 сек бега
        /// </summary>
        public virtual short GetStaminaMax() => 500;

        /// <summary>
        /// Максимальное ли значение у выносливости
        /// </summary>
        //public bool IsStaminaMax() => _stamina == GetStaminaMax();

        #endregion

        #region Energy

        /// <summary>
        /// Задать параметр энергии
        /// </summary>
        public virtual void SetEnergy(short value) => _energy = value;
        /// <summary>
        /// Получить параметр энергии
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public short GetEnergy() => _energy;
        /// <summary>
        /// Максимальное количество энергии
        /// 500 = 25 сек бега
        /// </summary>
        public virtual short GetEnergyMax() => 500;

        #endregion

        public override string ToString()
        {
            return "Health: " + GetHealth() + "/" + GetHelathMax()
                + " Air: " + GetAir() + "/" + GetAirMax()
                + " Stamina: " + GetStamina() + "/" + GetStaminaMax()
                + " Energy: " + GetEnergy() + "/" + GetEnergyMax();
        }
    }
}
