using Vge.Entity.Inventory;

namespace Mvk2.Entity.Inventory
{
    /// <summary>
    /// Инвентарь человеко подобного моба
    /// </summary>
    public class InventoryHuman : InventoryList
    {
        /// <summary>
        /// Инвентарь человеко подобного моба
        /// </summary>
        /// <param name="pocketCount">Количество ячеек кормана, минимум два</param>
        public InventoryHuman(byte pocketCount) : base(pocketCount, InventoryPlayerMvk.ClothCount, 
                  (byte)(pocketCount + InventoryPlayerMvk.ClothCount), false)
        {

        }
    }
}
