namespace Vge.Entity
{
    /// <summary>
    /// Перечень базовых источников урона
    /// </summary>
    public static class DamageSource
    {
        /// <summary>
        /// Вне мира
        /// </summary>
        public const byte OutOfWorld = 0;
        /// <summary>
        /// Падение
        /// </summary>
        public const byte Fall = 1;
        /// <summary>
        /// В огне, когда зашёл в него
        /// </summary>
        public const byte InFire = 2;
        /// <summary>
        /// От огня, когда долго горел из-за огня
        /// </summary>
        public const byte OnFire = 3;
        /// <summary>
        /// Лава
        /// </summary>
        public const byte Lava = 4;
        /// <summary>
        /// Тонем
        /// </summary>
        public const byte Drown = 5;
        /// <summary>
        /// Игрок
        /// </summary>
        public const byte Player = 6;

        public readonly static string[] Names = new string[] {
            "OutOfWorld",
            "Fall",
            "InFire",
            "OnFire",
            "Lava",
            "Drown",
            "Player"
        };


        ///// <summary>
        ///// В стене
        ///// </summary>
        //InWall,
        ///// <summary>
        ///// Соприкосновение с кактусом
        ///// </summary>
        //Cactus,
        ///// <summary>
        ///// Источник взрыва
        ///// </summary>
        //ExplosionSource,
        ///// <summary>
        ///// Кусочек
        ///// </summary>
        //Piece,
        
        ///// <summary>
        ///// Нанести урон мобом
        ///// </summary>
        //CauseMobDamage,
        ///// <summary>
        ///// Принудительная смерть от команды
        ///// </summary>
        //Kill,
        ///// <summary>
        ///// Заноза в кровате
        ///// </summary>
        //Splinter,
        ///// <summary>
        ///// Мушкет
        ///// </summary>
        //Musket
    }
}
