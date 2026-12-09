using Mvk2.Entity.List;

namespace Mvk2.Entity.Damage
{
    /// <summary>
    /// Класс урона для игроков
    /// </summary>
    public class DamagePlayer : DamageHuman
    {
        private readonly PlayerServerMvk _player;

        public DamagePlayer(PlayerServerMvk player) : base(player)
            => _player = player;

        /// <summary>
        /// Имеется ли у сущности иммунитет на всё
        /// </summary>
        public override bool IsImmuneToAll() => _player.CreativeMode;
    }
}
