using Vge.Entity.Player;
using Vge.Item;
using Vge.Navigator;

namespace Mvk2.Item.List.Craft
{
    /// <summary>
    /// Предмет батарейка
    /// </summary>
    public class ItemBattery : ItemBase
    {
        /// <summary>
        /// Имеется ли взаимодействие предметов в инвенторе, клик один на одного
        /// </summary>
        /// <param name="stackCurrent">Текущий стак, в воздухе</param>
        /// <param name="stackOn">На какой происходит взаимодействие</param>
        public override bool InteractionWithItem(ItemStack stackCurrent, ItemStack stackOn,
            PlayerBase entityPlayer)
        {
            // Планшейт, проверяем 
            if (stackOn.Item.IndexItem == ItemsRegMvk.Navigator.IndexItem
                && stackOn.Met > NavigatorManager.MaxPower / 4)
            {
                stackOn.SetMet(1).DamageItemNotAttempt(entityPlayer, 1);
                stackCurrent.ReduceAmount(1);
                if (entityPlayer is PlayerServer playerServer)
                {
                    // Мы на сервере качаем интелект
                    playerServer.Attributes.IntelligenceAdd(playerServer);
                }
                return true;
            }
            return false;
        }
    }
}
