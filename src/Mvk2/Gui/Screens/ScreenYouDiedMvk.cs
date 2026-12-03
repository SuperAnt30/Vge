using Vge.Gui.Screens;

namespace Mvk2.Gui.Screens
{
    public class ScreenYouDiedMvk : ScreenYouDied
    {
        public ScreenYouDiedMvk(WindowMvk window, string text) : base(window, text)
        {
            _font = window.GetRender().FontLarge;
            _buttonRespawn.SetFont(_font);
            _buttonExit.SetFont(_font);
            _label.SetFont(_font);
        }
    }
}
