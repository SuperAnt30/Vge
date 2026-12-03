using System;
using Vge.Gui.Controls;
using Vge.Realms;
using Vge.Renderer;
using Vge.Renderer.Font;
using Vge.Renderer.Mesh;

namespace Vge.Gui.Screens
{
    /// <summary>
    /// Экран вы умерли
    /// </summary>
    public class ScreenYouDied : ScreenBase
    {
        /// <summary>
        /// Объект шрифта
        /// </summary>
        protected FontBase _font;

        protected readonly Label _label;
        protected readonly ButtonWide _buttonRespawn;
        protected readonly ButtonWide _buttonExit;

        /// <summary>
        /// Сетка текста
        /// </summary>
        private readonly MeshGuiColor _meshTxt;
        /// <summary>
        /// Сетка фона затемнения
        /// </summary>
        protected readonly MeshGuiColor _meshBgDarken;
        /// <summary>
        /// Текст заголовка
        /// </summary>
        private readonly string _title;

        public ScreenYouDied(WindowMain window, string text) : base(window)
        {
            _meshTxt = new MeshGuiColor(gl);
            _meshBgDarken = new MeshGuiColor(gl);
            _title = ChatStyle.Bolb + L.T("YouDied") + ChatStyle.Reset;
            _font = window.Render.FontMain;

            _label = new Label(window, _font, 512, 64,
                ChatStyle.White + text + ChatStyle.Reset);
            _label.SetTextAlight(EnumAlight.Center, EnumAlightVert.Middle);
            _label.ColorChat();
            _buttonRespawn = new ButtonWide(window, _font, 340, L.T("Respawn"));
            _buttonRespawn.Click += _ButtonRespawn_Click;
            _buttonExit = new ButtonWide(window, _font, 340, L.T("ExitGame"));
            _buttonExit.Click += _ButtonExit_Click;
        }

        private void _ButtonRespawn_Click(object sender, EventArgs e)
        {
            if (window.Game != null)
            {
                window.Game.Player.Respawn();
                window.ScreenClose();
            }
        }

        private void _ButtonExit_Click(object sender, EventArgs e)
            => window.GameStopping();

        /// <summary>
        /// Запускается при создании объекта и при смене режима FullScreen
        /// </summary>
        protected override void _OnInitialize()
        {
            base._OnInitialize();
            _AddControls(_label);
            _AddControls(_buttonRespawn);
            _AddControls(_buttonExit);
        }

        /// <summary>
        /// Изменён размер окна
        /// </summary>
        protected override void _OnResized()
        {
            int w = Width / 2;
            int h = Height / 2;
            _label.SetPosition(w - _label.Width / 2, h - 56);
            _buttonRespawn.SetPosition(w - _buttonRespawn.Width / 2, h + 16);
            _buttonExit.SetPosition(w - _buttonExit.Width / 2, h + 72);
            _isRenderAdd = true;
        }

        /// <summary>
        /// Дополнительный рендер не контролов
        /// </summary>
        protected override void _RenderingAdd()
        {
            _isRenderAdd = false;

            _meshBgDarken.Reload(RenderFigure.RectangleSolid(0, 0, 
                Gi.Width, Gi.Height, .4f, .1f, .1f, .5f));

            // Чистим буфер
            _font.Clear(true, true);
            _font.SetScale(4);
            _font.SetColorShadow(Gi.ColorTextBlack);
            // Указываем опции
            _font.SetFontFX(EnumFontFX.Outline);
            // Готовим рендер текста
            int w = _font.WidthString(_title) * Gi.Si / 2;
            int w2 = Width * Gi.Si / 8 - w;
            int h = (Height * Gi.Si / 2 - 128 * Gi.Si) / 4;
            _font.RenderText(w2, h, _title);
            // Имеется Outline значит рендерим FX
            _font.RenderFX();

            // Вносим сетку
            _font.Reload(_meshTxt);
        }

        /// <summary>
        /// Дополнительная прорисовка не контролов
        /// </summary>
        protected override void _DrawAdd()
        {
            window.Render.FontMain.BindTexture();
            _meshBgDarken.Draw();

            window.Render.ShaderBindGuiColor(0, 0);
            _font.BindTexture();
            _meshTxt.Draw();
        }

        public override void Dispose()
        {
            base.Dispose();
            _meshTxt?.Dispose();
            _meshBgDarken?.Dispose();
        }
    }
}
