using Vge.Entity;

namespace Mvk2.Entity.Damage
{
    public static class DamageSourceMvk
    {
        public static DamageSource Explosion { get; private set; }
        public static DamageSource Mob { get; private set; }
        public static DamageSource Musket { get; private set; }
        public static DamageSource InWall { get; private set; }

        /// <summary>
        /// Вызвать один раз при загрузке модуля, одинаково на сервере и клиенте!
        /// Порядок регистрации задаёт Id, а Id ходит по сети
        /// </summary>
        public static void Initialize()
        {
            Explosion = DamageSource.Register("Explosion");
            Mob = DamageSource.Register("Mob");
            Musket = DamageSource.Register("Musket").SetPenetration(2f);
            InWall = DamageSource.Register("InWall").SetArmor(0);
        }
    }
}
