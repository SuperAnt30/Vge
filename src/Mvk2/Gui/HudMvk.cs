using Mvk2.Entity.Damage;
using Mvk2.Entity.Inventory;
using Mvk2.Entity.List;
using Mvk2.Item;
using Mvk2.Renderer;
using System.Runtime.CompilerServices;
using Vge.Entity;
using Vge.Games;
using Vge.Gui.Huds;
using Vge.Item;
using Vge.Navigator;
using Vge.Renderer;
using Vge.Renderer.Mesh;
using Vge.Renderer.World;
using Vge.Util;
using WinGL.OpenGL;

namespace Mvk2.Gui
{
    /// <summary>
    /// Индикация для Малювек 
    /// </summary> 
    public class HudMvk : HudBase // HudBase HubDebug
    {
        private readonly RenderMvk _renderMvk;

        private readonly PlayerClientOwnerMvk _playerOwner;
        /// <summary>
        /// Инвентарь игрока малювек 2
        /// </summary>
        private readonly InventoryPlayerMvk _inventoryPlayer;

        /// <summary>
        /// Сетка фона инвентаря
        /// </summary>
        private readonly MeshGuiColor _meshInventoryBg;
        /// <summary>
        /// Сетка выбранного слота
        /// </summary>
        private readonly MeshGuiColor _meshInventorySelect;
        /// <summary>
        /// Сетка ХП и выносливости
        /// </summary>
        private readonly MeshGuiColor _meshHpSta;
        /// <summary>
        /// Сетка ХП и выносливости
        /// </summary>
        private readonly MeshGuiColor _meshArmor;

        /// <summary>
        /// Рендер слотов
        /// </summary>
        private readonly RenderSlots _renderSlots;
        /// <summary>
        /// Список буфера для построения сеток
        /// </summary>
        private readonly ListFlout _listBuffer = new ListFlout();

        /// <summary>
        /// Объект OpenGL для элемента управления
        /// </summary>
        private readonly GL gl;

        /// <summary>
        /// Мини карта
        /// </summary>
        private readonly MinimapRender _minimap;

        /// <summary>
        /// Колличество корманов 
        /// </summary>
        private byte _limitPocket;

        private int _hpPrev;
        private int _hpPause;

        private int _partsPrev;
        private int _partsPause;

        public HudMvk(GameBase game, RenderMvk renderMvk) : base(game)
        {
            _renderMvk = renderMvk;
            _playerOwner = _game.Player as PlayerClientOwnerMvk;
            _inventoryPlayer = _playerOwner.Inventory as InventoryPlayerMvk;

            gl = game.GetOpenGL();
            _meshInventoryBg = new MeshGuiColor(gl);
            _meshInventorySelect = new MeshGuiColor(gl);
            _meshArmor = new MeshGuiColor(gl);
            _meshHpSta = new MeshGuiColor(gl, GL.GL_STREAM_DRAW);
            _renderSlots = new RenderSlots(renderMvk);
            _minimap = new MinimapRender(gl, _playerOwner, _renderMvk.GetTextureMinimapIndex());
            
            _limitPocket = InventoryPlayerMvk.PocketCount;

            // Изменён лимит карманов
            _inventoryPlayer.LimitPocketChanged += (sender, e) => _RenderInventoryBg();
            // Слота задан
            _inventoryPlayer.SlotSetted += (sender, e) => _RenderInventory();
            // Изменён предмет внешности
            _inventoryPlayer.OutsideChanged += _InventoryPlayer_OutsideChanged;
        }

        private void _InventoryPlayer_OutsideChanged(object sender, System.EventArgs e)
            => _RenderInventory();

        /// <summary>
        /// Изменён размер окна
        /// </summary>
        public override void OnResized(int width, int height)
        {
            base.OnResized(width, height);
            _RenderInventoryBg();
            _RenderInventory();
            _RenderStats();
        }

        #region Render

        /// <summary>
        /// Рендер фона инвенторя
        /// </summary>
        protected virtual void _RenderInventoryBg()
        {
            _limitPocket = _inventoryPlayer.LimitPocket;
            int wc = Gi.Width / 2;
            int w = 222 * Gi.Si;
            int h = 50 * Gi.Si;
            int x = wc - w;
            int y = Gi.Height - h - 8 * Gi.Si;

            _listBuffer.Clear();

            // Элементы правой руки
            _listBuffer.AddRange(RenderFigure.Rectangle(x, y, wc + w, y + h,
                0, 0, .8671875f, .09765625f));

            // Блокировка слотов
            for (int i = _limitPocket; i < InventoryPlayerMvk.PocketCount; i++)
            {
                // 36 * 50
                int x2 = x + (i * 36 + 6) * Gi.Si;
                _listBuffer.AddRange(RenderFigure.Rectangle(x2, y, x2 + 36 * Gi.Si, y + h,
                    .25f, .125f, .3203125f, .22265625f));
            }

            // Левая рука 48 * 50
            _listBuffer.AddRange(RenderFigure.Rectangle(x - 56 * Gi.Si, y, x - 8 * Gi.Si, y + h,
                0, .125f, .09375f, .22265625f));

            // Сетка фона ХП
            _listBuffer.AddRange(RenderFigure.Rectangle(wc - 220 * Gi.Si, y - 11 * Gi.Si,
                wc - 2 * Gi.Si, y - 1 * Gi.Si,
                0, .25f, .42578125f, .26953125f));

            // Сетка фона Выносливости
            _listBuffer.AddRange(RenderFigure.Rectangle(wc + 2 * Gi.Si, y - 11 * Gi.Si,
                wc + 220 * Gi.Si, y - 1 * Gi.Si,
                0, .25f, .42578125f, .26953125f));

            // Сетка брони
            _listBuffer.AddRange(RenderFigure.Rectangle(wc + 226 * Gi.Si, y - 9 * Gi.Si,
                wc + 256 * Gi.Si, y + 49 * Gi.Si,
                .6875f, .125f, .74609375f, .23828125f));


            // Заполняем сетку фона
            _meshInventoryBg.Reload(_listBuffer.GetBufferAll(), _listBuffer.Count);

            // Сетка выбранного слота правой руки
            x += Gi.Si;
            _meshInventorySelect.Reload(RenderFigure.Rectangle(x, y, x + 46 * Gi.Si, y + 47 * Gi.Si,
                .125f, .125f, .21484375f, .216796875f));
        }

        /// <summary>
        /// Рендер текст и урон инвенторя
        /// </summary>
        protected virtual void _RenderInventory()
        {
            // Перед рендером
            _renderSlots.BeforeRender();

            int x = Gi.Width / 2 / Gi.Si - 222;
            int y = Gi.Height / Gi.Si - 53;

            // Левая рука
            ItemStack itemStack = _inventoryPlayer.GetCurrentLeftItem();
            _RenderItemStack(itemStack, x - 50, y);

            // Список правой руки
            for (int i = 0; i < _limitPocket; i++)
            {
                itemStack = _inventoryPlayer.GetStackInSlot(i);
                _RenderItemStack(itemStack, x + 6 + i * 36, y);
            }

            _listBuffer.Clear();

            x = Gi.Width / 2 + 226 * Gi.Si;
            y = Gi.Height - 67 * Gi.Si;

            

            // Инвентарь одежды
            if (_inventoryPlayer.GetClothProtection((int)EnumCloth.Hat) != 0) // Шапка
            {
                _listBuffer.AddRange(RenderFigure.Rectangle(x, y,
                    x + 30 * Gi.Si, y + 58 * Gi.Si,
                    .75f, .125f, .80859375f, .23828125f));
            }
            if (_inventoryPlayer.GetClothProtection((int)EnumCloth.Jacket) != 0) // Куртка
            {
                _listBuffer.AddRange(RenderFigure.Rectangle(x, y,
                    x + 30 * Gi.Si, y + 58 * Gi.Si,
                    .8125f, .125f, .87109375f, .23828125f));
            }
            if (_inventoryPlayer.GetClothProtection((int)EnumCloth.Pants) != 0) // Штаны
            {
                _listBuffer.AddRange(RenderFigure.Rectangle(x, y,
                    x + 30 * Gi.Si, y + 58 * Gi.Si,
                    .875f, .125f, .93359375f, .23828125f));
            }
            if (_inventoryPlayer.GetClothProtection((int)EnumCloth.Shoes) != 0) // Обувь
            {
                _listBuffer.AddRange(RenderFigure.Rectangle(x, y,
                    x + 30 * Gi.Si, y + 58 * Gi.Si,
                    .9375f, .125f, .99609375f, .23828125f));
            }

            // Заполняем сетку фона
            _meshArmor.Reload(_listBuffer.GetBufferAll(), _listBuffer.Count);

            // После рендера
            _renderSlots.AfterRender();
        }

        /// <summary>
        /// Рендер одной ячейки слота, текста количества и полоску урона
        /// </summary>
        private void _RenderItemStack(ItemStack itemStack, int x, int y)
        {
            if (itemStack != null)
            {
                _renderSlots.TextRenderCheck(itemStack, x, y);
                _renderSlots.DamageRender(itemStack, x, y);
                _renderSlots.MetRender(itemStack, x, y);
            }
        }

        private void _RenderStats()
        {
            int wc = Gi.Width / 2;
            int y = Gi.Height - 58 * Gi.Si;
            _listBuffer.Clear();

            // ===== Полоса ЖИЗНИ ======
            float healthMax = _playerOwner.Condition.GetHelathMax();
            float health = _playerOwner.Condition.GetHealth();

            int hp = (int)(health * 214 / healthMax);

            int xh = wc - 218 * Gi.Si;
            int hp0;
            float vh0;

            // Сетка фона ХП width = 214
            // 214 = .41796875
            if (_hpPrev == hp)
            {
                hp0 = hp;
                vh0 = .001953125f * hp0;
                _hpPause = 10;
            }
            else
            {
                int hp1;
                if (_hpPrev < hp)
                {
                    // Лечимся
                    hp0 = _hpPrev;
                    hp1 = hp;
                    _hpPrev += 2;
                    if (_hpPrev > hp) _hpPrev = hp;
                }
                else
                {
                    // Теряем здоровье
                    hp0 = hp;
                    hp1 = _hpPrev;

                    if (_hpPause > 0)
                    {
                        _hpPause--;
                    }
                    else
                    {
                        _hpPrev -= 2;
                        if (_hpPrev < hp) _hpPrev = hp;
                    }
                }
                vh0 = .001953125f * hp0;

                if (hp1 != 0)
                {
                    float vh1 = .001953125f * hp1;
                    _listBuffer.AddRange(RenderFigure.Rectangle(xh + hp0 * Gi.Si, y - 11 * Gi.Si,
                        xh + hp1 * Gi.Si, y - 1 * Gi.Si,
                        .00390625f + vh0, .3125f, .00390625f + vh1, .33203125f));
                }
            }

            _listBuffer.AddRange(RenderFigure.Rectangle(xh, y - 11 * Gi.Si,
                xh + hp0 * Gi.Si, y - 1 * Gi.Si,
                .00390625f, .28125f, .00390625f + vh0, .30078125f));

            // ===== Полоса ВЫНОСЛИВОСТИ ======

            float stamina = .63f; //_playerOwner.Attributes.StaminaCoefficient();
            float energy = .85f;// _playerOwner.Attributes.EnergyCoefficient();
            if (energy < stamina) stamina = energy;

            int staminaInt = (int)(stamina * 214f);
            int energyInt = (int)(energy * 214f);

            stamina = .001953125f * staminaInt;

            if (staminaInt != energyInt)
            {
                energy = .001953125f * energyInt;
                // Сетка промежутка между выносливостью и энергие
                // (Энергия с вычетом выносливости)
                _listBuffer.AddRange(RenderFigure.Rectangle(
                    wc + (staminaInt + 4) * Gi.Si, y - 11 * Gi.Si,
                    wc + (energyInt + 4) * Gi.Si, y - 1 * Gi.Si,
                    .00390625f + stamina, .34375f,
                    .00390625f + energy, .36328125f));
            }

            // Сетка фона Выносливости
            _listBuffer.AddRange(RenderFigure.Rectangle(wc + 4 * Gi.Si, y - 11 * Gi.Si,
                    wc + (staminaInt + 4) * Gi.Si, y - 1 * Gi.Si,
                    .00390625f, .375f,
                    .00390625f + stamina, .39453125f));

            // ===== Урон по бране ======

            int parts = _playerOwner.GetDamageParts();
            if (parts != 0)
            {
                _partsPrev = parts | _partsPrev;
                _partsPause = 20; // 1 секунда будет эффект показа где урон на одежде
            }
            else
            {
                if (_partsPause > 0) _partsPause--;
                else _partsPrev = 0;
            }

            int x = Gi.Width / 2 + 226 * Gi.Si;
            y = Gi.Height - 67 * Gi.Si;

            if (_partsPrev != 0)
            {
                // Инвентарь одежды
                if ((_partsPrev & BodyDamage.Head) != 0) // Шапка
                {
                    _listBuffer.AddRange(RenderFigure.Rectangle(x, y,
                        x + 30 * Gi.Si, y + 58 * Gi.Si,
                        .75f, .25f, .80859375f, .36328125f));
                }
                if ((_partsPrev & BodyDamage.Body) != 0) // Куртка
                {
                    _listBuffer.AddRange(RenderFigure.Rectangle(x, y,
                        x + 30 * Gi.Si, y + 58 * Gi.Si,
                        .8125f, .25f, .87109375f, .36328125f));
                }
                if ((_partsPrev & BodyDamage.Legs) != 0) // Штаны
                {
                    _listBuffer.AddRange(RenderFigure.Rectangle(x, y,
                        x + 30 * Gi.Si, y + 58 * Gi.Si,
                        .875f, .25f, .93359375f, .36328125f));
                }
                if ((_partsPrev & BodyDamage.Feet) != 0) // Обувь
                {
                    _listBuffer.AddRange(RenderFigure.Rectangle(x, y,
                        x + 30 * Gi.Si, y + 58 * Gi.Si,
                        .9375f, .25f, .99609375f, .36328125f));
                }
            }

            short air = _playerOwner.Condition.GetAir();
            short airMax = _playerOwner.Condition.GetAirMax();
            if (air != airMax)
            {
                // Кислород не максимален, значит начался процес задыхания
                if (air < 0) air = 0;
                // Сетка Air

                // Снизу-вверх
                // int y2 = air * 58 / DamageBase.AirDefault;
                //float v = .11328125f - .001953125f * y2;
                //_listBuffer.AddRange(RenderFigure.Rectangle(x, y + y2 * Gi.Si,
                //    x + 30 * Gi.Si, y + 58 * Gi.Si,
                //    .6875f, .36328125f - v, .74609375f, .36328125f));

                // Сверху-вниз
                int y2 = 58 - air * 58 / airMax;
                float v = .001953125f * y2;
                _listBuffer.AddRange(RenderFigure.Rectangle(x, y,
                    x + 30 * Gi.Si, y + y2 * Gi.Si,
                    .6875f, .25f, .74609375f, .25f + v));
            }

            // Заполняем сетку фона
            _meshHpSta.Reload(_listBuffer.GetBufferAll(), _listBuffer.Count);
        }

        #endregion

        public override void OnTick(float deltaTime)
        {
            base.OnTick(deltaTime);
            _RenderStats();
            if (_playerOwner.IsNavigatorDraw()) _minimap.Update();
        }

        /// <summary>
        /// Метод для прорисовки кадра
        /// </summary>
        /// <param name="timeIndex">коэффициент времени от прошлого TPS клиента в диапазоне 0 .. 1</param>
        public override void Draw(float timeIndex)
        {
            base.Draw(timeIndex);

            _game.Render.DepthOff();
            // Фон
            _renderMvk.ShaderBindGuiColor();
            _renderMvk.BindTextureHud();
            _meshInventoryBg.Draw();

            // Заносим в шейдор
            _game.Render.ShsEntity.BindUniformBeginGui();
            // Всё 2d закончено, рисуем 3д элементы в Gui
            _game.Render.DepthOn();

            // Предметы
            int size = 36 * Gi.Si;
            int x = Gi.Width / 2 - 222 * Gi.Si + 24 * Gi.Si;
            int y = Gi.Height - 58 * Gi.Si + 23 * Gi.Si;
            ItemStack itemStack;
            // Перечень правой руки
            for (int i = 0; i < _limitPocket; i++)
            {
                // Прорисовка предмета в стаке если есть
                itemStack = _inventoryPlayer.GetStackInSlot(i);
                if (itemStack != null)
                {
                    _game.WorldRender.Entities.GetItemGuiRender(itemStack.Item.IndexItem).MeshDraw(x + i * size, y);
                }
            }
            // Левая рука
            itemStack = _inventoryPlayer.GetCurrentLeftItem();
            if (itemStack != null)
            {
                _game.WorldRender.Entities.GetItemGuiRender(itemStack.Item.IndexItem).MeshDraw(x - 56 * Gi.Si, y);
            }

            _game.Render.DepthOff();

            _renderSlots.Draw(0, 0);

            // Выбранный
            int index = _inventoryPlayer.GetCurrentIndex();
            _renderMvk.ShaderBindGuiColor(index * size, 0);
            _renderMvk.BindTextureHud();
            _meshInventorySelect.Draw();

            _renderMvk.ShaderBindGuiColor(0, 0);
            _meshArmor.Draw();
            _meshHpSta.Draw();

            if (_playerOwner.IsNavigatorDraw())
            {
                _minimap.ClearPoints();
                foreach (NavigatorPoint point in _playerOwner.Navigator.Points)
                {
                    if (!point.IsEmpty)
                    {
                        _minimap.AddPoint(point.X, point.Z, point.TypeIndex);
                    }
                }
                _minimap.Draw(_renderMvk.ShMinimap, _renderMvk.Texture);
                //_minimap.AddPoint(-312, 130, 0);
                //_minimap.AddPoint(0, 130, 1);
                //_minimap.AddPoint(0, 0, 3);
                //_minimap.AddPoint(-300, 0, 2);
            }

            _game.Render.DepthOn();
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void BindTextureMinimap() => _minimap.BindTexture();

        public override void Dispose()
        {
            base.Dispose();
            _meshInventoryBg?.Dispose();
            _meshInventorySelect?.Dispose();
            _meshHpSta?.Dispose();
            _meshArmor?.Dispose();
            _renderSlots.Dispose();
            _minimap.Dispose();
        }
    }
}
