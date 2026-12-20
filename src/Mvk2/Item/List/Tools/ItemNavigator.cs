using Mvk2.Entity.List;
using Vge.Entity.Player;
using Vge.Item;
using Vge.Navigator;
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
        /// Одно деление в аккумуляторе
        /// </summary>
        private const int _oneDivision = NavigatorManager.MaxPower / 4;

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
                NavigatorManager.MaxPower - stack.Met);

        /// <summary>
        /// Нарисовать сетку буффера дополнительный дааных для GUI
        /// </summary>
        public override float[] RenderBufferMetGui(byte met, int x, int y, int si)
        {
            int m = met / _oneDivision;
            float u = m * .03125f;
            return RenderFigure.Rectangle(
                    (x + 16) * si, (y + 0) * si, (x + 32) * si, (y + 32) * si,
                    u, .0625f, u + .03125f, .125f,
                    1f, 1f, 1f);
        }

        /// <summary>
        /// Вспомогательное действие предмета ПКМ.
        /// Для клиента.
        /// </summary>
        /// <param name="preview">Предпросмотр установки, true - без установки блока(ов)</param>
        /// <param name="begin">Первый клик, без паузы</param>
        /// <param name="counter">Счётчик тактов от нажатия вспомогательное действия ПКМ</param>
        public override ResultHandSecond OnSecond(bool preview, bool begin, ItemStack stack,
            PlayerClientOwner player, int counter)
        {
            ResultHandSecond result = _CheckEntitySecond(player);
            if (result.Action != ResultHandSecond.ActionType.None)
            {
                return result;
            }

            if (preview)
            {
                if (player is PlayerClientOwnerMvk playerMvk)
                {
                    playerMvk.NavigatorScreenDraw();
                    return new ResultHandSecond(ResultHandSecond.ActionType.UseItem);
                }
            }
           
            return new ResultHandSecond(ResultHandSecond.ActionType.None);
        }
    }
}
