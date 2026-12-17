using Mvk2.Entity.Damage;
using Mvk2.Entity.Inventory;
using Mvk2.Entity.Particle;
using Mvk2.Entity.Player;
using Mvk2.Entity.Render;
using Mvk2.Gui.Screens;
using Mvk2.Item;
using System;
using Vge.Entity;
using Vge.Entity.Player;
using Vge.Games;
using Vge.Item;
using Vge.Network.Packets.Server;
using Vge.Renderer.World.Entity;
using Vge.World;
using Vge.World.Chunk;
using WinGL.Util;

namespace Mvk2.Entity.List
{
    /// <summary>
    /// Объект игрока владельца, на клиенте Mvk
    /// </summary>
    public class PlayerClientOwnerMvk : PlayerClientOwner
    {
        /// <summary>
        /// Имеется ли миникарта
        /// </summary>
        public bool IsNavigator { get; private set; }

        /// <summary>
        /// Объект инвенторя игрока
        /// </summary>
        public InventoryPlayerMvk InvPlayer { get; private set; }

        public PlayerClientOwnerMvk(GameBase game) : base(game)
        {
            _handManager = new HandManagerMvk(game, this);
            Damage = new DamageOwner(this);
        }

        /// <summary>
        /// Запуск мира
        /// </summary>
        public override void WorldStarting()
        {
            base.WorldStarting();
            PresenceBlocks = new PresenceBlocksMvk(this);
        }

        /// <summary>
        /// Инициализация для клиента
        /// </summary>
        public override void InitRender(ushort index, EntitiesRenderer entitiesRenderer)
        {
            IndexEntity = index;
            if (Ce.Entities.GetResourcesEntity(IndexEntity) is ResourcesEntity resourcesEntity)
            {
                Render = new EntityRenderOwner(this, entitiesRenderer, resourcesEntity);
            }
            else
            {
                // Отсутствует файл json, сущности
                throw new Exception(Sr.GetString(Sr.FileMissingJsonEntity, GetType().Name));
            }

            _InitMetaData();
            _InitSize();
            _CreateInventory(false);
        }

        /// <summary>
        /// Инициализация инвенторя
        /// </summary>
        protected override void _CreateInventory(bool isServer)
        {
            Inventory = InvPlayer = new InventoryPlayerMvk(null);
            Inventory.OutsideChanged += _Inventory_OutsideChanged;
            InvPlayer.CurrentIndexChanged += _InvPlayer_CurrentIndexChanged;
        }

        private void _Inventory_OutsideChanged(object sender, EventArgs e)
        {
            // Проверка предмета планшета
            IsNavigator = false;
            ItemStack itemStack = InvPlayer.GetCurrentLeftItem();
            if (itemStack != null && itemStack.Item.IndexItem == ItemsRegMvk.Tablet.IndexItem)
            {
                IsNavigator = true;
            }
            else
            {
                itemStack = InvPlayer.GetCurrentItem();
                if (itemStack != null && itemStack.Item.IndexItem == ItemsRegMvk.Tablet.IndexItem)
                {
                    IsNavigator = true;
                }
            }

            Render.OutsideItemChanged();
        }

        /// <summary>
        /// Событие изменён индекс выбраного слота правой руки
        /// </summary>
        private void _InvPlayer_CurrentIndexChanged(object sender, EventArgs e)
        {
            _handManager.SetStop();
        }

        /// <summary>
        /// Эффект горения, каждые 250 мс
        /// </summary>
        protected override void _SpawnParticlesFire(WorldClient world)
        {
            world.SpawnParticle(EntitiesFXRegMvk.FlameSmokeId,
                SizeLiving.GetCountVolume(),
                GetPositionCenterVec(),
                SizeLiving.GetSize(), 1, 0);
        }

        /// <summary>
        /// Получить общее значение защиты от одежды. Учитывая вес каждой одежды
        /// </summary>
        public float GetGeneralProtection()
        {
            float head = Inventory.GetClothProtection((int)EnumCloth.Hat); // Шапка
            float body = Inventory.GetClothProtection((int)EnumCloth.Jacket); // Куртка
            float legs = Inventory.GetClothProtection((int)EnumCloth.Pants); // Штаны
            float feet = Inventory.GetClothProtection((int)EnumCloth.Shoes); // Обувь

            return head * DamageHuman.PartWeight[3]
                + body * DamageHuman.PartWeight[2]
                + legs * DamageHuman.PartWeight[1]
                + feet * DamageHuman.PartWeight[0];
        }

        /// <summary>
        /// Для определения параметров блока чанк и локальные координаты блока
        /// </summary>
        protected override string _ToBlockInfo(ChunkBase chunk, Vector3i pos) 
            => DebugMvk.ToBlockInfo(chunk, pos);

        /// <summary>
        /// Прорисовывать ли навигатор справа сверху
        /// </summary>
        public bool IsNavigatorDraw()
        {
            
            return IsNavigator && !(_game.ModClient.Screen is ScreenNavigator);
        }

        #region Packet

        /// <summary>
        /// Пакет управления передвежением и изменением слота
        /// </summary>
        public override void PacketSetSlot(PacketS2FSetSlot packet)
        {
            short slotId = packet.SlotId;

            if (slotId < 100 || slotId == 255)
            {
                // Пришёл стак для инвентаря
                InvPlayer.SetInventorySlotContents(slotId, packet.Stack);
                //Console.WriteLine(slotId + " " + packet.Stack?.ToString());

            //    if (slot == ClientMain.Player.InventPlayer.CurrentItem)
            //    {
            //        ClientMain.Player.ItemInWorldManagerDestroyAbout();
            //    }

            }
            else
            {
                // Пришёл стак для склада
                _game.ModClient.Screen?.AcceptNetworkPackage(packet);
            }
        }

        #endregion
    }
}
