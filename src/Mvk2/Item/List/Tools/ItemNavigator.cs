using Mvk2.Entity.Inventory;
using Vge.Entity.Inventory;
using Vge.Item;
using Vge.Realms;
using Vge.Renderer;

namespace Mvk2.Item.List.Tools
{
    /// <summary>
    /// Предмет навигатор
    /// </summary>
    public class ItemNavigator : ItemBase
    {
        /// <summary>
        /// Мощность в минутах
        /// </summary>
        private const int _maxPower = 50;
        /// <summary>
        /// Одно деление в аккумуляторе
        /// </summary>
        private const int _oneDivision = _maxPower / 5;

        /// <summary>
        /// Задать подсказку
        /// </summary>
        public override void SetToolTipLang(string toolTip)
        {
            base.SetToolTipLang(toolTip);
            _toolTip = _toolTip + ChatStyle.Br + "-" + ChatStyle.Br
                + L.T("Power") + " {1}" + ChatStyle.Br
                + "{0}";
        }

        /// <summary>
        /// Текст в подсказке для GUI
        /// </summary>
        public override string GetToolTip(ItemStack stack)
            => string.Format(_toolTip, stack.ToStringDamaged(), 
                _maxPower - stack.Met);

        /// <summary>
        /// Нарисовать сетку буффера дополнительный дааных для GUI
        /// </summary>
        public override float[] RenderBufferMetGui(byte met, int x, int y, int si)
        {
            int m = met / _oneDivision;
            float u = m * .03125f;
            return RenderFigure.Rectangle(
                    (x + 16) * si, (y + 0) * si, (x + 32) * si, (y + 16) * si,
                    u, .0625f, u + .03125f, .09375f,
                    1f, 1f, 1f);
        }

        #region Static

        /// <summary>
        /// Обновление на сервере раз в минуту
        /// </summary>
        public static void UpdateServer(InventoryPlayerMvk inventory)
        {
            ItemStack itemStack = inventory.GetCurrentLeftItem();
            if (itemStack != null && itemStack.Item.IndexItem == ItemsRegMvk.Navigator.IndexItem
                && itemStack.Met < _maxPower)
            {
                itemStack.SetMet((byte)(itemStack.Met + 1));
                // SetCurrentLeftItem не отправит клиенту изменение, нужен SetInventorySlotContents
                inventory.SetInventorySlotContents(InventoryPlayerMvk.PocketCount, itemStack);
            }
            itemStack = inventory.GetCurrentItem();
            if (itemStack != null && itemStack.Item.IndexItem == ItemsRegMvk.Navigator.IndexItem
                && itemStack.Met < _maxPower)
            {
                itemStack.SetMet((byte)(itemStack.Met + 1));
                // SetCurrentItem не отправит клиенту изменение, нужен SetInventorySlotContents
                inventory.SetInventorySlotContents(inventory.GetCurrentIndex(), itemStack);
            }
        }

        /// <summary>
        /// Проверить навигатор в руке или нет
        /// </summary>
        public static bool CheckNavigator(InventoryBase inventory)
        {
            ItemStack itemStack = inventory.GetCurrentLeftItem();
            if (itemStack != null && itemStack.Item.IndexItem == ItemsRegMvk.Navigator.IndexItem
                && itemStack.Met < _maxPower)
            {
                return true;
            }
            else
            {
                itemStack = inventory.GetCurrentItem();
                if (itemStack != null && itemStack.Item.IndexItem == ItemsRegMvk.Navigator.IndexItem
                    && itemStack.Met < _maxPower)
                {
                    return true;
                }
            }
            return false;
        }

        #endregion
    }
}
