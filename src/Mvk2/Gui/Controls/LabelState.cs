using Vge;
using Vge.Gui.Controls;
using Vge.Renderer.Font;

namespace Mvk2.Gui.Controls
{
    public class LabelState : Label
    {
        /// <summary>
        /// Текстовая метка, на которую можно нажать
        /// </summary>
        /// <param name="isLine">Нужен ли контур, для отладки</param>
        public LabelState(WindowMain window, FontBase font, int width, int height, string text, bool isLine = false)
            : base(window, font, text, isLine)
        {
            SetSize(width, height);
            //vk = height / 512f;
        }

        /// <summary>
        /// Вернуть подсказку у контрола
        /// </summary>
        public override string GetToolTip() => "Тестирую ...";
    }
}
