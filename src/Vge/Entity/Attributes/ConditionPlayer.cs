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

        public ConditionPlayer(PlayerBase player) : base(player) 
            => _player = player;

        #region Air

        /// <summary>
        /// Максимальное количество кислорода.
        /// 300 = 15 сек
        /// </summary>
        public override short GetAirMax() => 500;

        #endregion

        #region Helath

        /// <summary>
        /// Максимальное значение здоровья сущности
        /// </summary>
        public override float GetHelathMax() => 10;

        #endregion
    }
}
