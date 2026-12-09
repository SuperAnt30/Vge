using Mvk2.Entity.Inventory;
using Mvk2.Entity.Particle;
using System;
using Vge.Entity.Player;
using Vge.Games;
using Vge.World;

namespace Mvk2.Entity.List
{
    /// <summary>
    /// Объект игроков на клиентской стороне
    /// </summary>
    public class PlayerClientMvk : PlayerClient
    {
        public PlayerClientMvk(GameBase game, int id, string uuid, string login, byte idWorld) 
            : base(game, id, uuid, login, idWorld) { }

        /// <summary>
        /// Инициализация инвенторя
        /// </summary>
        protected override void _CreateInventory(bool isServer)
        {
            Inventory = new InventoryPlayerClientMvk();
            Inventory.OutsideChanged += Inventory_OutsideChanged;
        }

        private void Inventory_OutsideChanged(object sender, EventArgs e)
            => Render.OutsideItemChanged();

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
    }
}
