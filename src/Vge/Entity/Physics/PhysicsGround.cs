using System;
using Vge.Entity.Sizes;
using Vge.Util;
using Vge.World;
using WinGL.Util;

namespace Vge.Entity.Physics
{
    /// <summary>
    /// Физика по земле
    /// </summary>
    public class PhysicsGround : PhysicsBase
    {
        /// <summary>
        /// Коэффициент множетеля для авто прыжка в жидкости дополнение, и запрет всплытия в жидкости
        /// </summary>
        public const float FactorJumpLiquid = .75f;
        /// <summary>
        /// Не прыгаем (момент взлёта)
        /// </summary>
        private bool _isNotJump;
        /// <summary>
        /// Высота авто прыжка
        /// </summary>
        private float _heightAutoJump;
        /// <summary>
        /// Имеется ли авто прыжок
        /// </summary>
        private bool _isAutoJump;

        /// <summary>
        /// Инерция в воздухе
        /// </summary>
        private readonly float _airborneInertia;
        /// <summary>
        /// Имеет силу передвижения
        /// </summary>
        private readonly bool _hasPowerMove;
        /// <summary>
        /// Счётчик расстояния падения
        /// </summary>
        private float _counterFallDistance;

        /// <summary>
        /// Расстояние падения
        /// </summary>
        private float _fallDistance;
        /// <summary>
        /// Скорость падения
        /// </summary>
        private float _fallRate;
        /// <summary>
        /// Было ли смена позы или ускорение
        /// </summary>
        private bool _isFall;
        /// <summary>
        /// Пометка что сработал авто прыжок в текущем такте
        /// </summary>
        private bool _isMotionChangeAutoJump = false;

        /// <summary>
        /// Физика для сущности которая имеет силу для перемещения
        /// </summary>
        protected PhysicsGround(CollisionBase collision, EntityBase entity)
            : base(collision, entity)
        { 
            _airborneInertia = Cp.AirDragWithForce;
            _hasPowerMove = true;
        }

        /// <summary>
        /// Физика для предмета которые не имеет силы для перемещения но может имет отскок от предметов
        /// </summary>
        /// <param name="rebound">Коэффициент отскока, 0 нет отскока, 1 максимальный</param>
        public PhysicsGround(CollisionBase collision, EntityBase entity, float rebound)
            : base(collision, entity, rebound) => _airborneInertia = Cp.AirDrag;

        /// <summary>
        /// Задать высоту автопрыжка, если 0 нет авто прыжка
        /// </summary>
        public PhysicsGround SetHeightAutoJump(float height)
        {
            _heightAutoJump = height;
            _isAutoJump = height != 0;
            return this;
        }

        /// <summary>
        /// Обновить данные в такте игры
        /// </summary>
        public override void LivingUpdate()
        {
            // Если имеется сила для движения, тогда проверяем наличие прыжка
            _LivingUpdateJump();

            // Лимит по максимальному импульсу
            _ImpulseLimit();

            // Ускорение
            float acceleration;
            // Параметр инерции (сопративление) XZ
            float inertiaXZ;
            // Параметр инерции (сопративление) Y
            float inertiaY = Cp.AirDrag;
            // Гравитация
            float gravity = _gravity;

            if (Entity.PresenceBlocks.IsInLiquid && Entity.IsSpeed​​Limit())
            {
                //= Находимся в жидкости

                // Скоростной делитель, для ускорения хождения по блокам в жидкости
                float speedEnch = 1f; // Тут нужно добавить чару на воду, которая не превышает 3.

                if (!Entity.OnGround) speedEnch *= .5f;
                speedEnch /= 3f;

                // Трение
                inertiaY = inertiaXZ = Entity.PresenceBlocks.FactorInertiaInLiquid;
                inertiaXZ += (.546f - inertiaXZ) * speedEnch;

                // Графитация в жидкости
                gravity = Entity.PresenceBlocks.FactorGravityInLiquid;

                // Ускорение
                float s = _LivingUpdateSpeed() * .1f;
                acceleration = s + (_LivingUpdateSpeed() - s) * speedEnch;
            }
            else if (Entity.PresenceBlocks.IsClimb && Entity.IsSpeed​​Limit())
            {
                //= Находимся на лестнице

                // трение блока в воздухе как с блоков, трение блока лестницы
                inertiaY = inertiaXZ = _airborneInertia * Cp.DefaultSlipperiness;

                // Ускорение
                acceleration = Entity.Speed * 0.16277136f / (inertiaXZ * inertiaXZ * inertiaXZ);

                // Графитация на лестнице
                gravity = Entity.PresenceBlocks.FactorGravityClimb;
            }
            else if (Entity.OnGround && Entity.IsSpeed​​Limit())
            {
                //= Находимся в воздухе на твёрдой поверхности

                // трение блока под ногами
                inertiaXZ = _airborneInertia * Entity.PresenceBlocks.Slipperiness; // блок под ногами

                // Если имеется сила для движения, тогда корректируем наличие скорости
                float speed = _LivingUpdateSpeed();

                // Ускорение
                acceleration = speed * 0.16277136f / (inertiaXZ * inertiaXZ * inertiaXZ);
            }
            else
            {
                // трение блока в воздухе
                inertiaXZ = _airborneInertia;
                // Ускорение
                acceleration = _LivingUpdateSprinting();
            }

            // Если имеется сила для движения, задаём вектор передвижения
            _LivingUpdateMotion(acceleration);
            
            // Если мелочь убираем
            ResetMinimumMotion();
            // Фиксируем перемещение до колизии и всяких ограничений, чтоб эту силу сохранить
            float motionX0 = MotionX;
            float motionY0 = MotionY;
            float motionZ0 = MotionZ;
            bool onGround = Entity.OnGround;

            // Проверка каллизии
            if (Entity.Size is ISizeEntityBox sizeEntityBox)
            {
                _CheckMoveColliding(sizeEntityBox);
            }
            else
            {
                // Фиксируем перемещение
                if (MotionX != 0 || MotionY != 0 || MotionZ != 0)
                {
                    _CheckMoveCollidingPoint(true);
                }
            }

            // Если мелочь убираем
            ResetMinimumMotion();

            // Фиксируем перемещение
            IsMotionChange = MotionX != 0 || MotionY != 0 || MotionZ != 0 || _isMotionChangeAutoJump;
            _isMotionChangeAutoJump = false;

            if (IsMotionChange)
            {
                Entity.PosX += MotionX;
                Entity.PosY += MotionY;
                Entity.PosZ += MotionZ;
                //Console.WriteLine(Entity.PosZ + " =z= " + MotionZ);
                //Console.WriteLine(Entity.PosY + " =y= " + MotionY);
                MotionHorizon = Glm.Distance(new Vector2(MotionX, MotionZ));
                MotionVertical = Mth.Abs(MotionY);
                AwakenPhysics();

                

                //Debug.Player = Entity.GetChunkPosition();

                //if (Entity.Type == EnumEntity.Stone)
                //{
                //    System.Console.Write("Y:");
                //    System.Console.Write(Entity.PosY);
                //    System.Console.Write(" X:");
                //    System.Console.Write(Entity.PosX);
                //    System.Console.Write(" MY:");
                //    System.Console.Write(MotionY);
                //    System.Console.Write(" MX:");
                //    System.Console.WriteLine(MotionX);
                //}
            }
            else
            {
                MotionHorizon = MotionVertical = 0;
                if (motionX0 != 0 || motionZ0 != 0)
                {
                    AwakenPhysics();
                }
                else
                {
                    if (_indexSleep > 0) _indexSleep--;
                }
            }

            // Фиксация падения
            if (!onGround && Entity.OnGround && motionY0 < -.1f)
            {
                if (MotionY < 0) _counterFallDistance += MotionVertical;
                _fallDistance = _counterFallDistance;
                _fallRate = motionY0;
                _isFall = true;
                _counterFallDistance = 0;
            }
            else
            {
                if (MotionY < 0) _counterFallDistance += MotionVertical;
                else if (_counterFallDistance != 0) _counterFallDistance = 0;
            }

            if (_hasPowerMove)
            {
                // Только если имеет силу передвижения
                MotionX = motionX0;
                MotionZ = motionZ0;
            }

            // Параметр падение 
            MotionY -= gravity; // minecraft .08f

            // Инерция
            MotionX *= inertiaXZ;
            MotionY *= inertiaY;
            MotionZ *= inertiaXZ;
        }

        /// <summary>
        /// Фиксация падения только после LivingUpdate
        /// </summary>
        public override void Fall()
        {
            if (_isFall)
            {
                Entity.Fall(_fallRate, _fallDistance);
                _isFall = false;
            }
        }

        /// <summary>
        /// Фиксация возможен ли авто прыжок
        /// </summary>
        protected override void _AutoNotJump(float y)
        {
            if (_isAutoJump)
            {
                // Не прыгаем (момент взлёта)
                _isNotJump = Entity.OnGround 
                    || MotionY != y && MotionY < 0f
                    || Entity.PresenceBlocks.IsInAutoJump;
            }
        }
        /// <summary>
        /// Авто прыжок
        /// </summary>
        protected override void _AutoJump(AxisAlignedBB boundingBox, ref float x, ref float y, ref float z)
        {
            // Запуск проверки авто прыжка
            if (_isAutoJump && _isNotJump && (MotionX != x || MotionZ != z))
            {
                // Кэш для откада, если авто прыжок не допустим
                float monCacheX = x;
                float monCacheY = y;
                float monCacheZ = z;

                float heightAutoJump = _heightAutoJump;

                if (Entity.PresenceBlocks.IsInAutoJump)
                {
                    heightAutoJump += Entity.Size.GetHeight() * FactorJumpLiquid;
                }
                // Если сидим авто прыжок в двое ниже
                if (_IsMovementSneak())
                {
                    heightAutoJump *= 0.5f;
                }

                y = heightAutoJump;
                Collision.StaticBoundingBoxes(boundingBox.AddCoordBias(MotionX, y, MotionZ));
                ListFast<AxisAlignedBB> aabbs = Collision.ListBlock;
                int count = aabbs.Count;
                AxisAlignedBB aabbEntity2 = boundingBox.Clone();
                AxisAlignedBB aabb = aabbEntity2.AddCoordBias(MotionX, 0, MotionZ);

                // Находим смещение по Y
                float y2 = y;
                for (int i = 0; i < count; i++) y2 = aabbs[i].CalculateYOffset(aabb, y2);
                aabbEntity2 = aabbEntity2.Offset(0, y2, 0);

                // Находим смещение по X
                float x2 = MotionX;
                for (int i = 0; i < count; i++) x2 = aabbs[i].CalculateXOffset(aabbEntity2, x2);
                aabbEntity2 = aabbEntity2.Offset(x2, 0, 0);

                // Находим смещение по Z
                float z2 = MotionZ;
                for (int i = 0; i < count; i++) z2 = aabbs[i].CalculateZOffset(aabbEntity2, z2);
                aabbEntity2 = aabbEntity2.Offset(0, 0, z2);

                AxisAlignedBB aabbEntity3 = boundingBox.Clone();

                // Находим смещение по Y
                float y3 = y;
                for (int i = 0; i < count; i++) y3 = aabbs[i].CalculateYOffset(aabbEntity3, y3);
                aabbEntity3 = aabbEntity3.Offset(0, y3, 0);

                // Находим смещение по X
                float x3 = MotionX;
                for (int i = 0; i < count; i++) x3 = aabbs[i].CalculateXOffset(aabbEntity3, x3);
                aabbEntity3 = aabbEntity3.Offset(x3, 0, 0);

                // Находим смещение по Z
                float z3 = MotionZ;
                for (int i = 0; i < count; i++) z3 = aabbs[i].CalculateZOffset(aabbEntity3, z3);
                aabbEntity3 = aabbEntity3.Offset(0, 0, z3);

                y = -heightAutoJump;

                if (x2 * x2 + z2 * z2 > x3 * x3 + z3 * z3)
                {
                    x = x2;
                    z = z2;
                    // Находим итоговое смещение по Y
                    for (int i = 0; i < aabbs.Count; i++) y = aabbs[i].CalculateYOffset(aabbEntity2, y);
                }
                else
                {
                    x = x3;
                    z = z3;
                    // Находим итоговое смещение по Y
                    for (int i = 0; i < aabbs.Count; i++) y = aabbs[i].CalculateYOffset(aabbEntity3, y);
                }

                Collision.ListBlock.ClearFull();

                if (monCacheX * monCacheX + monCacheZ * monCacheZ >= x * x + z * z)
                {
                    // Нет авто прыжка, откатываем значение обратно
                    x = monCacheX;
                    y = monCacheY;
                    z = monCacheZ;
                }
                else
                {
                    // Авто прыжок

                    // Высота авто прыжка за один такт, для плавности
                    float heightAutoJumpTick = Glm.Distance(MotionX, MotionZ);
                    if (heightAutoJump < heightAutoJumpTick)
                    {
                        // За один такт
                        Entity.PosY += y + heightAutoJump;
                        y = 0;
                    }
                    else
                    {
                        // За несколько тактов
                        if (heightAutoJumpTick < (y + heightAutoJump))
                        {
                            // Это если не последний такт
                            x = monCacheX;
                            z = monCacheZ;
                        }
                        Entity.PosY += heightAutoJumpTick;
                        y = 0;
                        //Console.WriteLine(heightAutoJump + " " + Entity.PosY);
                    }
                    _isMotionChangeAutoJump = true;
                }
            }
        }

        #region Living

        /// <summary>
        /// Проверяем наличие прыжка для живой сущности
        /// </summary>
        protected virtual void _LivingUpdateJump() { }

        /// <summary>
        /// Определяем и передаём скорость перемещения для живой сущности
        /// </summary>
        protected virtual float _LivingUpdateSpeed() => Entity.Speed;

        /// <summary>
        /// Проверяем наличие ускорения для живой сущности, возвращает скорость
        /// </summary>
        protected virtual float _LivingUpdateSprinting() => Cp.AirborneAcceleration;

        /// <summary>
        /// Если имеется задаём вектор передвижени для живой сущности
        /// </summary>
        protected virtual void _LivingUpdateMotion(float acceleration) { }

        /// <summary>
        /// Сидит ли сущность
        /// </summary>
        protected virtual bool _IsMovementSneak() => false;

        #endregion
    }
}
