using Vge.World;

namespace Vge.Entity.Physics
{
    /// <summary>
    /// Физика для частичек, схоже с баллистикой но игнорируют сущности,
    /// быстро летающие предметы, через RayCust
    /// </summary>
    public class PhysicsFX : PhysicsBase
    {
        /// <summary>
        /// Физика для предмета которые не имеет силы для перемещения но может имет отскок от предметов
        /// </summary>
        /// <param name = "collidable" > false - учитываем все блоки, без атрибуты NoCollision</param>
        public PhysicsFX(CollisionBase collision, EntityBase entity)
            : base(collision, entity, 0) { }

        /// <summary>
        /// Обновить данные в такте игры
        /// </summary>
        public override void LivingUpdate()
        {
            // Лимит по максимальному импульсу
            _ImpulseLimit();

            // Проверка каллизии
            _CheckMoveCollidingPointNotEntity(true);

            // Если мелочь убираем
            ResetMinimumMotion();

            // Фиксируем перемещение
            IsMotionChange = MotionX != 0 || MotionY != 0 || MotionZ != 0;

            if (IsMotionChange)
            {
                Entity.PosX += MotionX;
                Entity.PosY += MotionY;
                Entity.PosZ += MotionZ;
            }

            // Параметр падение 
            MotionY -= _gravity;

            // Инерция
            MotionX *= Cp.AirDrag;
            MotionY *= Cp.AirDrag;
            MotionZ *= Cp.AirDrag;
        }
    }
}
