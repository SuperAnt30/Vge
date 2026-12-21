using Mvk2.Entity.List;
using Mvk2.Games;
using Mvk2.Gui.Controls;
using Mvk2.Renderer;
using System;
using Vge.Gui.Controls;
using Vge.Gui.Screens;
using Vge.Navigator;
using Vge.Network.Packets.Client;
using Vge.Realms;
using Vge.Renderer;
using Vge.Renderer.Font;
using Vge.Renderer.Mesh;
using Vge.Renderer.World;
using Vge.Util;
using WinGL.Actions;
using WinGL.Util;

namespace Mvk2.Gui.Screens
{
    /// <summary>
    /// Окно навигатора
    /// </summary>
    public class ScreenNavigator : ScreenWindow
    {
        private readonly WindowMvk _windowMvk;

        private readonly RenderMvk _render;

        /// <summary>
        /// Игрок мода, на клиенте
        /// </summary>
        private readonly PlayerClientOwnerMvk _player;

        private readonly HudMvk _hud;
        /// <summary>
        /// Сетка карты
        /// </summary>
        private readonly MeshGuiColor _meshMinimap;
        /// <summary>
        /// Сетка иконок
        /// </summary>
        private readonly MeshGuiColor _meshIcons;
        /// <summary>
        /// Список буфера для построения сеток
        /// </summary>
        private readonly ListFlout _listBuffer = new ListFlout();

        private readonly TextBox[] _textBoxs = new TextBox[4];
        private readonly Label[] _labels = new Label[8];
        private readonly Label[] _labelsCoord = new Label[8];

        private readonly ButtonRemove[] _buttonRemoves = new ButtonRemove[4];
        private readonly ButtonCreate[] _buttonCreates = new ButtonCreate[4];

        private readonly string[] _arStr;

        private bool _noPowerPrev;
        private bool _noConnectPrev;

        public ScreenNavigator(WindowMvk window) : base(window, 512f, 456, 272, false, true)
        {
            _windowMvk = window;
            _render = _windowMvk.GetRender();
            _toolTip = new ToolTipMvk(window);

            _meshMinimap = new MeshGuiColor(gl);
            _meshIcons = new MeshGuiColor(gl);

            _player = ((GameModClientMvk)_windowMvk.Game.ModClient).Player;
            _hud = _windowMvk.Game.Hud as HudMvk;

            FontBase font = _render.FontMain;
            FontBase fontSmall = _render.FontSmall;

            _arStr = new string[]
            {
                L.T("RespawnPoint"),
                L.T("Obelisk"),
                L.T("DiedHere"),
                L.T("Exercise"),
                "Blue", "Red", "Green", "Yellow"
            };

            int j;
            for (int i = 0; i < 4; i++)
            {
                j = i + 4;
                _labels[i] = new Label(_windowMvk, font, 174, 24, _arStr[i]);
                _labels[i].SetTextAlight(EnumAlight.Left, EnumAlightVert.Middle);

                _textBoxs[i] = new TextBox(_windowMvk, font, 146, _arStr[j], TextBox.EnumRestrictions.All, 16);
                _labels[j] = new Label(_windowMvk, font, 146, 24, "");
                _labels[j].SetTextAlight(EnumAlight.Left, EnumAlightVert.Middle);
                _buttonRemoves[i] = new ButtonRemove(_windowMvk) { Tag = (byte)j };
                _buttonRemoves[i].Click += _ButtonRemove_Click;
                _buttonCreates[i] = new ButtonCreate(_windowMvk) { Tag = (byte)j }; 
                _buttonCreates[i].Click += _ButtonCreate_Click;
            }

            for (int i = 0; i < 8; i++)
            {
                _labelsCoord[i] = new Label(_windowMvk, fontSmall, 96, 16, "");
                _labelsCoord[i].SetTextAlight(EnumAlight.Left, EnumAlightVert.Middle);
            }

            _UpdateControls(true);
            // Покуда не нужен! 2026-12-19
            //_windowMvk.Game.TrancivePacket(new PacketC0EClickWindow((byte)EnumActionClickWindow.OpenNavigator));
        }

        private void _ButtonRemove_Click(object sender, EventArgs e)
        {
            byte index = (byte)((ButtonRemove)sender).Tag;
            _player.Navigator.Points[index].Remove();
            _windowMvk.Game.TrancivePacket(new PacketC0FPointNavigator(index));
            UpdateRender();
        }

        private void _ButtonCreate_Click(object sender, EventArgs e)
        {
            byte index = (byte)((ButtonCreate)sender).Tag;
            NavigatorPoint point = _player.Navigator.Points[index];
            point.SetPoint(Mth.Round(_player.PosX), Mth.Round(_player.PosZ), _textBoxs[index - 4].Text);
            _windowMvk.Game.TrancivePacket(new PacketC0FPointNavigator(index, point.X, point.Z, point.Name));
            UpdateRender();
        }

        /// <summary>
        /// Название заголовка
        /// </summary>
        protected override string _GetTitle() => L.T("Navigator");

        public override void OnKeyDown(Keys keys)
        {
            base.OnKeyDown(keys);

            if (keys == Keys.M)
            {
                _Close();
            }
        }

        /// <summary>
        /// Запустить текстуру фона
        /// </summary>
        protected override void _BindTextureBg() => _windowMvk.GetRender().BindTextureNavigator();

        /// <summary>
        /// Запускается при создании объекта и при смене режима FullScreen
        /// </summary>
        protected override void _OnInitialize()
        {
            base._OnInitialize();

            _AddRangeControls(_labels);
            _AddRangeControls(_labelsCoord);
            _AddRangeControls(_textBoxs);
            _AddRangeControls(_buttonRemoves);
            _AddRangeControls(_buttonCreates);
        }

        /// <summary>
        /// Изменён размер окна
        /// </summary>
        protected override void _OnResized()
        {
            // Расположение окна
            PosX = (Width - WidthWindow) / 2;
            int h = Height - HeightWindow;
            // Условие, чтоб снизу всегда было видно 80
            PosY = h > 160 ? h / 2 : (h > 80 ? h - 80 : 0); 

            base._OnResized();

            _listBuffer.Clear();
            _RenderMinimap(PosX + 15, PosY + 30);

            int y = PosY + 38;
            int x = PosX + 248;
            for (int i = 0; i < 8; i++)
            {
                _labels[i].SetPosition(PosX + 270, y - 2);
                _labelsCoord[i].SetPosition(PosX + 270, y + 12);
                float u = .03125f * i + .03125f;
                y += 3;
                _listBuffer.AddRange(RenderFigure.Rectangle(
                    x * Gi.Si, y * Gi.Si, (x + 16) * Gi.Si, (y + 16) * Gi.Si,
                    u, .96875f, u + .03125f, 1f));
                y += 25;
            }

            y = PosY + 150;
            
            for (int i = 0; i < 4; i++)
            {
                _textBoxs[i].SetPosition(PosX + 270, y);
                _buttonRemoves[i].SetPosition(PosX + 420, y);
                _buttonCreates[i].SetPosition(PosX + 420, y);
                y += 28;
            }

            _meshIcons.Reload(_listBuffer.GetBufferAll(), _listBuffer.Count);
        }

        private void _RenderMinimap(int x, int y)
        {
            if (Gi.Si != 1)
            {
                x *= Gi.Si;
                y *= Gi.Si;
            }

            float u = (_player.PosX + 112) / 256f + .125f;
            float v = (_player.PosZ + 112) / 256f + .125f;
            _meshMinimap.Reload(RenderFigure.Rectangle(x, y,
                x + 224 * Gi.Si, y + 224 * Gi.Si, u, v, u + .875f, v + .875f));

            if (!_player.Navigator.NoConnect && !_player.Navigator.NoPower)
            {
                int x1, z1;
                NavigatorPoint point;
                for (int i = 0; i < 8; i++)
                {
                    point = _player.Navigator.Points[i];
                    if (!point.IsEmpty)
                    {
                        Vector2 vec = MinimapRender.GetPoint(point.X, point.Z, _player.PosFrameX, _player.PosFrameZ);
                        x1 = (int)(vec.X * 112 * Gi.Si);
                        z1 = (int)(vec.Y * -112 * Gi.Si);
                        u = point.TypeIndex * .03125f + .03125f;
                        _listBuffer.AddRange(RenderFigure.Rectangle(
                            x + 104 * Gi.Si + x1, y + 104 * Gi.Si + z1,
                            x + 120 * Gi.Si + x1, y + 120 * Gi.Si + z1,
                            u, .96875f, u + .03125f, 1f));
                    }
                }

                u = 0;
                // Центр, иконка курсор
                int[] result = _RotateRect(_player.RotationYaw);

                float u1 = u;
                float v1 = .96875f;
                float u2 = u + .03125f;
                float v2 = 1;

                x1 = x + 112 * Gi.Si;
                z1 = y + 112 * Gi.Si;

                _listBuffer.AddRange(
                    new float[]
                    {
                        result[0] + x1, result[1] + z1, u1, v1, 1, 1, 1, 1,
                        result[2] + x1, result[3] + z1, u1, v2, 1, 1, 1, 1,
                        result[4] + x1, result[5] + z1, u2, v2, 1, 1, 1, 1,
                        result[6] + x1, result[7] + z1, u2, v1, 1, 1, 1, 1
                        });
            }
            else
            {
                u = _player.Navigator.NoPower ? 0 : .0625f;
                _listBuffer.AddRange(RenderFigure.Rectangle(
                    x + 96 * Gi.Si, y + 96 * Gi.Si,
                    x + 128 * Gi.Si, y + 128 * Gi.Si,
                    u, .90625f, u + .0625f, .96875f));
            }
        }

        /// <summary>
        /// Обновить данные
        /// </summary>
        public void UpdateRender()
        {
            Resized();
            _UpdateControls(false);
        }

        private void _UpdateControls(bool init)
        {
            _noPowerPrev = _player.Navigator.NoPower;
            _noConnectPrev = _player.Navigator.NoConnect;
            bool not = _noPowerPrev || _noConnectPrev;
            NavigatorPoint point;
            for (int i = 0; i < 8; i++)
            {
                point = _player.Navigator.Points[i];
                if (not)
                {
                    _labelsCoord[i].SetVisible(false);
                }
                else
                {
                    _labelsCoord[i].SetVisible(!point.IsEmpty);
                    if (!point.IsEmpty)
                    {
                        _labelsCoord[i].SetText(ChatStyle.Bolb + ((int)point.Distance(_player.PosX, _player.PosZ)).ToString() + " m");
                    }
                }
            }

            // Управляющие кнопки
            for (int i = 0; i < 4; i++)
            {
                if (_noPowerPrev)
                {
                    _textBoxs[i].SetVisible(false);
                    _labels[i + 4].SetVisible(false);
                    _buttonCreates[i].SetVisible(false);
                    _buttonRemoves[i].SetVisible(false);
                }
                else
                {
                    point = _player.Navigator.Points[i + 4];
                    if (point.IsEmpty)
                    {
                        if (init) _textBoxs[i].SetText(_arStr[i + 4]);
                        _textBoxs[i].SetVisible(true);
                        _buttonCreates[i].SetVisible(true);
                        _labels[i + 4].SetVisible(false);
                        _buttonRemoves[i].SetVisible(false);
                    }
                    else
                    {
                        if (init) _textBoxs[i].SetText(point.Name);
                        _labels[i + 4].SetText(point.Name);
                        _textBoxs[i].SetVisible(false);
                        _buttonCreates[i].SetVisible(false);
                        _labels[i + 4].SetVisible(true);
                        _buttonRemoves[i].SetVisible(true);
                    }
                }
            }
        }

        public override void OnTick(float deltaTime)
        {
            base.OnTick(deltaTime);

            if (_noPowerPrev != _player.Navigator.NoPower
                || _noConnectPrev != _player.Navigator.NoConnect)
            {
                UpdateRender();
            }
        }

        /// <summary>
        /// Повернуть стрелку вокруг его центра на угол angle (в радианах).
        /// </summary>
        private int[] _RotateRect(float angle)
        {
            float h = 8 * Gi.Si;
            float ax = h * Glm.Cos(angle);
            float ay = h * Glm.Sin(angle);

            return new int[]
            {
                Mth.Round(-ax + ay), Mth.Round(-ay - ax), // левый верхний  (-hw, -hh)
                Mth.Round(-ax - ay), Mth.Round(-ay + ax), // левый нижний   (-hw, +hh)
                Mth.Round(ax - ay), Mth.Round(ay + ax), // правый нижний  (+hw, +hh)
                Mth.Round(ax + ay), Mth.Round(ay - ax) // правый верхний (+hw, -hh)
            };
        }

        /// <summary>
        /// Метод для прорисовки кадра
        /// </summary>
        /// <param name="timeIndex">коэффициент времени от прошлого TPS клиента в диапазоне 0 .. 1</param>
        public override void Draw(float timeIndex)
        {
            base.Draw(timeIndex);
            //_toolTip.Draw();

            if (!_player.Navigator.NoPower)
            {
                _hud.BindTextureMinimap();
                _meshMinimap.Draw();
            }

            _BindTextureBg();
            _meshIcons.Draw();
        }

        public override void Dispose()
        {
            base.Dispose();
            _meshMinimap.Dispose();
            _meshIcons.Dispose();
        }
    }
}
