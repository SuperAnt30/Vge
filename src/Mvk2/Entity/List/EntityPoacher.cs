using Mvk2.Entity.AI;
using Mvk2.Entity.AI.PathFinding;
using Mvk2.Entity.Damage;
using Mvk2.Entity.Inventory;
using Mvk2.Item;
using System;
using Vge.Entity;
using Vge.Entity.AI;
using Vge.Entity.AI.PathFinding;
using Vge.Entity.Physics;
using Vge.Entity.Sizes;
using Vge.Item;
using Vge.World;

namespace Mvk2.Entity.List
{
    /// <summary>
    /// Сущность браконьера
    /// </summary>
    public class EntityPoacher : EntityMob
    {
        public EntityPoacher() : base()
        {
            SolidHeadWithBody = false;
            _persistenceRequired = true;
        }

        /// <summary>
        /// Инициализация инвенторя
        /// </summary>
        protected override void _CreateInventory(bool isServer)
        {
            Inventory = new InventoryHuman((byte)(isServer ? 12 : 1));
            if (!isServer)
            {
                Inventory.OutsideChanged += _Inventory_OutsideChanged;
            }
        }

        private void _Inventory_OutsideChanged(object sender, EventArgs e)
        {
            Render.OutsideItemChanged();
        }

        /// <summary>
        /// Инициализация физики
        /// </summary>
        protected override void _InitPhysics(CollisionBase collision)
        {
            PhysicsGroundLiving physicsGround = new PhysicsGroundLiving(collision, this);
            physicsGround.SetHeightAutoJump(1f);
            Physics = physicsGround;
            PresenceBlocks = new PresenceBlocksMvk(this);
        }

        /// <summary>
        /// Инициализация размеров сущности
        /// </summary>
        protected override void _InitSize()
             => Size = SizeLiving = new SizeEntityLiving(this, .6f, 3.6f, 3.36f, 80);

        /// <summary>
        /// Инициализация навигации
        /// </summary>
        protected override PathNavigate _InitNavigate(WorldServer world)
            => new PathNavigateGround(this, world);

        /// <summary>
        /// Инициализация на сервере, после всех инициализаций
        /// </summary>
        protected override void _InitServer()
        {
            base._InitServer();
            Damage = new DamageHuman(this);
            //Inventory = new InventoryHuman();
            Inventory.SetStackInSlot(0, new ItemStack(ItemsRegMvk.AxeRed));
            Inventory.SetStackInSlot(13, new ItemStack(ItemsRegMvk.CapDark));
            //Inventory.SetStackInSlot(14, new ItemStack(ItemsRegMvk.Tie));
            Inventory.SetStackInSlot(15, new ItemStack(ItemsRegMvk.ShirtBranded));
            //Inventory.SetStackInSlot(16, new ItemStack(ItemsRegMvk.BackpackBranded));
            Inventory.SetStackInSlot(17, new ItemStack(ItemsRegMvk.PantsJeans));
            Inventory.SetStackInSlot(18, new ItemStack(ItemsRegMvk.BeltBranded));
            Inventory.SetStackInSlot(19, new ItemStack(ItemsRegMvk.BootsBranded));

            Speed = .1f;

            _tasks.AddTask(0, new EntityAISwimming(this));

           // _tasks.AddTask(1, new EntityAISleep(this, .3f));

            //_tasks.AddTask(2, new EntityAIRunFromFear(this, 14f, .6f, 3.8f));
            _tasks.AddTask(2, new EntityAIFindShore(this, 1.2f));

            //_tasks.AddTask(3, new EntityAIPanic(this, 1.6f));

            //-_tasks.AddTask(2, new EntityAIFollowHome(this));
            //-_tasks.AddTask(2, new EntityAIFindNestSleep(this));
            //_tasks.AddTask(4, new EntityAIFindEatGrass(this, .01f));
            //-_tasks.AddTask(3, entityAIFindNest = new EntityAIFindNestEgg(this, 1.2f));

            _tasks.AddTask(5, new EntityAIFollowOneYour(this, .004f, 1f, 32));
            _tasks.AddTask(5, new EntityAIFollowYour(this, .002f, 1.2f, 32));
            _tasks.AddTask(5, new EntityAIWander(this, .004f));
            _tasks.AddTask(6, new EntityAIWatchClosest(this, 10f));
            //_tasks.AddTask(7, new EntityAIIncreaseHealth(this));
            _tasks.AddTask(7, new EntityAILookIdle(this));
        }

        /// <summary>
        /// Игровой такт на клиенте
        /// </summary>
        /// <param name="deltaTime">Дельта последнего тика в mc</param>
        public override void UpdateClient(WorldClient world, float deltaTime)
        {
            UpdatePositionServer();
            // Поворот тела от поворота головы или движения
            _RotationBody();
            Render.UpdateClient(world, deltaTime);
        }

        /// <summary>
        /// Игровой такт на сервере
        /// </summary>
        public override void Update()
        {
            base.Update();
            return;
        }

    }
}
