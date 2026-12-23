using Vge;
using Vge.Gui.Controls;
using Vge.Renderer;
using Vge.Renderer.Mesh;
using Vge.Util;

namespace Mvk2.Gui.Controls
{

    public class FourProgresses : WidgetBase
    {
        /// <summary>
        /// Сетка уровня урона
        /// </summary>
        private readonly MeshGuiColor _mesh;

        /// <summary>
        /// Список буфера для построения сеток
        /// </summary>
        private static readonly ListFlout _listBuffer = new ListFlout();

        /// <summary>
        /// Цвета на каждую полоску
        /// </summary>
        private readonly float[] _colors = new float[12];

        /// <summary>
        /// Строка для подсказки
        /// </summary>
        private string _toolTip = "";

        /// <summary>
        /// Значения 0..1.0
        /// </summary>
        private float _one, _two, _three, _four;

        /// <summary>
        /// Четыре прогрессов списком
        /// </summary>
        public FourProgresses(WindowMain window, float[] colors) : base(window)
        {
            _colors = colors;
            SetSize(84, 32);
            _mesh = new MeshGuiColor(gl);
        }

        /// <summary>
        /// Задать данные 0..1.0
        /// </summary>
        public void SetData(float one, float two, float three, float four)
        {
            _one = one;
            _two = two;
            _three = three;
            _four = four;
            IsRender = true;
        }

        /// <summary>
        /// Задать подсказку
        /// </summary>
        public void SetToolTip(string toolTip) => _toolTip = toolTip;

        public override void Rendering()
        {
            _RenderInside(window.Render, PosX * _si, PosY * _si);
            IsRender = false;
        }

        protected void _RenderInside(RenderMain render, int x, int y)
        {
            _listBuffer.Clear();

            _RenderProogress(0, x, y, _one);
            _RenderProogress(1, x, y + 8 * Gi.Si, _two);
            _RenderProogress(2, x, y + 16 * Gi.Si, _three);
            _RenderProogress(3, x, y + 24 * Gi.Si, _four);

            _mesh.Reload(_listBuffer.GetBufferAll(), _listBuffer.Count);
        }

        private void _RenderProogress(int index, int x, int y, float value)
        {
            index *= 3;
            int valueInt = (int)(value * 80);

            _listBuffer.AddRange(RenderFigure.Rectangle(
                x + 1 * Gi.Si, y + 2 * Gi.Si, x + 83 * Gi.Si, y + 6 * Gi.Si, .16f, .16f, .16f));
            
            _listBuffer.AddRange(RenderFigure.Rectangle(
                x + 2 * Gi.Si, y + 3 * Gi.Si, x + (2 + valueInt) * Gi.Si, y + 5 * Gi.Si,
                _colors[index], _colors[index + 1], _colors[index + 2]));
        }

        /// <summary>
        /// Метод для прорисовки кадра
        /// </summary>
        /// <param name="timeIndex">коэффициент времени от прошлого TPS клиента в диапазоне 0 .. 1</param>
        public override void Draw(float timeIndex)
        {
            window.Render.ShaderBindGuiColor(0, 0);
            window.Render.FontMain.BindTexture();
            _mesh.Draw();
        }

        /// <summary>
        /// Вернуть подсказку у контрола
        /// </summary>
        public override string GetToolTip() => _toolTip;

        public override void Dispose() => _mesh?.Dispose();
    }
}
