namespace Mvk2.Entity.Damage
{
    /// <summary>
    /// Константы расположения урона по телу
    /// </summary>
    public static class BodyDamage
    {
        /// <summary>
        /// Удар по всему телу, но без урона по одежде
        /// </summary>
        public const int Null = 0;
        /// <summary>
        /// Стопы
        /// </summary>
        public const int Feet = 1;
        /// <summary>
        /// Ноги
        /// </summary>
        public const int Legs = 2;
        /// <summary>
        /// Тело
        /// </summary>
        public const int Body = 4;
        /// <summary>
        /// Голова
        /// </summary>
        public const int Head = 8;
        /// <summary>
        /// Все
        /// </summary>
        public const int All = Feet | Legs | Body | Head;
    }
}
