using Mvk2.Entity;
using System;
using Vge.Entity;
using Vge.Entity.Player;
using Vge.Item;
using Vge.World;

namespace Mvk2.Item.List
{
    /// <summary>
    /// Предмет для спавна сущности
    /// </summary>
    public class ItemSpawn : ItemBase
    {
        /// <summary>
        /// Действие предмета ЛКМ.
        /// Для клиента.
        /// </summary>
        /// <param name="preview">Предпросмотр установки, true - без установки блока(ов)</param>
        /// <param name="begin">Первый клик, без паузы</param>
        public override ResultHandAction OnAction(bool preview, bool begin, ItemStack stack, PlayerClientOwner player)
        {
            if (!preview && !player.CreativeMode)
            {
                player.Inventory.DecrCurrentItem(1);
            }
            return new ResultHandAction(ResultHandAction.ActionType.UseItem, 4, 12);
        }

        /// <summary>
        /// Действие текущего предмета.
        /// Для сервера.
        /// </summary>
        public override void OnUseAction(ItemStack stack, PlayerServer player)
        {
            player.DropItem(stack.Copy(1), true, false);
            if (!player.CreativeMode)
            {
                player.Inventory.DecrCurrentItem(1);
            }
        }

        /// <summary>
        /// Вспомогательное действие предмета ПКМ.
        /// Для клиента.
        /// </summary>
        /// <param name="preview">Предпросмотр установки, true - без установки блока(ов)</param>
        /// <param name="begin">Первый клик, без паузы</param>
        /// /// <param name="counter">Счётчик тактов от нажатия вспомогательное действия ПКМ</param>
        public override ResultHandSecond OnSecond(bool preview, bool begin, ItemStack stack,
            PlayerClientOwner player, int counter)
        {
            ResultHandSecond result = _CheckEntitySecond(player);
            if (result.Action == ResultHandSecond.ActionType.None || player.IsKeyShift())
            {
                if (!preview && !player.CreativeMode)
                {
                    player.Inventory.DecrCurrentItem(1);
                }
                return new ResultHandSecond(ResultHandSecond.ActionType.UseItem, 12);
            }
            return result;
        }

        /// <summary>
        /// Вспомогательное действие текущего предмета.
        /// Для сервера
        /// </summary>
        /// <param name="number">Дополнительный цифровой параметр</param>
        public override void OnUseSecond(ItemStack stack, PlayerServer player, int number)
        {
            WorldServer worldServer = player.GetWorldServer();
            if (worldServer != null)
            {
                //for (int i = 0; i < 250; i++)
                {
                    EntityBase entity = Ce.Entities.CreateEntityServer(
                        EntitiesRegMvk.PoacherId, worldServer);
                    
                        //EntitiesRegMvk.ChickenId, worldServer);
                    worldServer.EntityDropsEntityInWorld(player, entity, true, false);
                }
            }

            if (!player.CreativeMode)
            {
                player.Inventory.DecrCurrentItem(1);
            }
        }
    }
}
