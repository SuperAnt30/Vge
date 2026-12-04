using Mvk2.Entity.Damage;
using Vge.Entity;
using Vge.Entity.List;
using Vge.Entity.Physics;
using Vge.World;

namespace Mvk2.Entity.List
{
    /// <summary>
    /// Сущность предмета
    /// </summary>
    public class EntityItemMvk : EntityItem
    {
        /// <summary>
        /// Инициализация физики
        /// </summary>
        protected override void _InitPhysics(CollisionBase collision)
        {
            Physics = new PhysicsGround(collision, this, .5f);
            PresenceBlocks = new PresenceBlocksMvk(this);
        }

        /// <summary>
        /// Инициализация на сервере, после всех инициализаций
        /// </summary>
        protected override void _InitServer()
        {
            Damage = new DamageItem(this);
        }
    }
}
