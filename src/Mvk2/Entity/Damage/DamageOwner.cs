using Vge.Entity;

namespace Mvk2.Entity.Damage
{
    /// <summary>
    /// Класс урона для игрока владельца.
    /// Урон не наносит, фиксируются иммунитеты для физики
    /// </summary>
    public class DamageOwner : DamageLiving
    {
        public DamageOwner(EntityLiving entity) : base(entity) { }

        /// <summary>
        /// Обновление в игровом такте
        /// </summary>
        public override void Update()
        {
            _UpdateInvulnerable();
        }

        /// <summary>
        /// Сущность получает урон, только на сервере.
        /// parts = 0 удар повсему телу без урона по одежде
        /// parts = N удар по всему телу
        /// </summary>
        /// <returns>true - урон был нанесён</returns>
        public override bool OnAttack(DamageSource source, int parts, float damage,
            EntityLiving entityAttack = null) => false;

        /// <summary>
        /// Атака уже после проверок имунитетов
        /// </summary>
        protected override void _OnAttack(DamageSource source, int parts, float damage, 
            EntityLiving entityAttack) { }
    }
}
