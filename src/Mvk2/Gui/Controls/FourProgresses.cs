using Vge.Gui.Controls;
using Vge.Realms;
using Vge.Renderer;
using Vge.Renderer.Font;
using Vge.Renderer.Mesh;
using Vge.Util;
using WinGL.Util;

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
        private float[] _arValue = new float[4];

        /// <summary>
        /// Текст 0 - 100
        /// </summary>
        private string[] _arStr = new string[4];

        /// <summary>
        /// Объект шрифта
        /// </summary>
        private readonly FontBase _font;
        private readonly MeshGuiColor _meshTxt;

        private static Vector3 _colorText = new Vector3(.16f, .16f, .16f);

        /// <summary>
        /// Четыре прогрессов списком
        /// </summary>
        public FourProgresses(WindowMvk window, float[] colors) : base(window)
        {
            _font = window.GetRender().FontSmall;
            _colors = colors;
            SetSize(84, 32);
            _mesh = new MeshGuiColor(gl);
            _meshTxt = new MeshGuiColor(gl);
        }

        /// <summary>
        /// Задать данные
        /// </summary>
        public void SetData(float[] arValue, string[] arStr)
        {
            _arValue = arValue;
            _arStr = arStr;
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
            // Чистим буфер
            _font.Clear(true, true);
            _font.SetColor(_colorText);
            // Указываем опции
            _font.SetFontFX(EnumFontFX.None);

            _RenderProogress(0, x, y, _arValue[0], _arStr[0]);
            _RenderProogress(1, x, y + 8 * Gi.Si, _arValue[1], _arStr[1]);
            _RenderProogress(2, x, y + 16 * Gi.Si, _arValue[2], _arStr[2]);
            _RenderProogress(3, x, y + 24 * Gi.Si, _arValue[3], _arStr[3]);

            _mesh.Reload(_listBuffer.GetBufferAll(), _listBuffer.Count);

            // Вносим сетку
            _font.Reload(_meshTxt);
        }

        private void _RenderProogress(int index, int x, int y, float value, string text)
        {
            index *= 3;
            int valueInt = (int)(value * 66);
            // 14
            _listBuffer.AddRange(RenderFigure.Rectangle(
                x + 15 * Gi.Si, y + 2 * Gi.Si, x + 83 * Gi.Si, y + 6 * Gi.Si, .16f, .16f, .16f));
            
            _listBuffer.AddRange(RenderFigure.Rectangle(
                x + 16 * Gi.Si, y + 3 * Gi.Si, x + (16 + valueInt) * Gi.Si, y + 5 * Gi.Si,
                _colors[index], _colors[index + 1], _colors[index + 2]));

            text = ChatStyle.Bolb + text;
            int bx = (14 - _font.WidthString(text)) * Gi.Si;
            _font.RenderString(x + bx, y + 0 * Gi.Si, text);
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
            // Рисуем текст
            _font.BindTexture();
            _meshTxt.Draw();
        }

        /// <summary>
        /// Вернуть подсказку у контрола
        /// </summary>
        public override string GetToolTip() => _toolTip;

        public override void Dispose()
        {
            _mesh?.Dispose();
            _meshTxt?.Dispose();
        }
    }
}
