using System;
using System.Runtime.CompilerServices;
using Vge.Entity.Player;
using WinGL.Util;

namespace Vge.Entity.Attributes
{
    /// <summary>
    /// Объект для прокачки ловкости, нужен только на сервере игрока
    /// </summary>
    public class AttributeAgility
    {
        private readonly PlayerServer _playerServer;

        /// <summary>
        /// Фиксация прыжка
        /// </summary>
        private bool _isStartJump;

        /// <summary>
        /// Накопитель пути для ловкости, в очках с учётом веса
        /// </summary>
        private float _path;

        public AttributeAgility(PlayerServer playerServer)
            => _playerServer = playerServer;

        /// <summary>
        /// Засчитать перемещение за такт. dx, dy, dz — смещение в блоках
        /// </summary>
        public void AddMovement(float dx, float dy, float dz)
        {
            if (_playerServer.IsInLiquid())
            {
                if (_playerServer.OnGround) // Ходим по дну xz
                {
                    //Console.WriteLine("LiquidOnGround");
                    _path += Mth.Sqrt(dx * dx + dz * dz) * .075f;
                    if (_playerServer.IsSprinting())
                    {
                        _playerServer.ConditionServer.StaminaMinus(1);
                    }
                }
                else // Плывём xz и y+
                {
                    // Console.WriteLine("Liquid");
                    _path += Mth.Sqrt(dx * dx + dz * dz + dy * dy) * .25f;
                    if (_playerServer.IsSprinting())
                    {
                        _playerServer.ConditionServer.StaminaMinus(2);
                    }
                    else
                    {
                        _playerServer.ConditionServer.StaminaMinus(1);
                    }
                }
            }
            else if (_playerServer.IsClimb())
            {
                if (dy > 0) // Взбираемся y+
                {
                    //Console.WriteLine("ClimbY+");
                    _path += dy * .3f;
                    _playerServer.ConditionServer.StaminaMinus(3);
                }
            }
            else if (_playerServer.OnGround)
            {
                if (dy > 0) // Прыгаем вверх
                {
                    if (!_isStartJump && _playerServer.InputJump())
                    {
                        // Старт прыжка
                        _isStartJump = true;
                        _playerServer.ConditionServer.StaminaMinus(1);
                    }

                    if (dx != 0 || dz != 0)
                    {
                        if (_isStartJump)
                        {
                            // Зафиксирован прыжок с движением
                            //Console.WriteLine("JumpMove"); // Считаем шт
                            _path += .125f; // 8 прыжков одно очко прокачки
                        }
                        else
                        {
                            // Авто прыжок с движением
                            if (_playerServer.IsSprinting()) // Бег xz
                            {
                                _path += Mth.Sqrt(dx * dx + dz * dz + dy * dy) * .1f;
                                _playerServer.ConditionServer.StaminaMinus(1);
                            }
                            else if (_playerServer.IsSneaking()) // Крадётся xz
                            {
                                _path += Mth.Sqrt(dx * dx + dz * dz + dy * dy) * .2f;
                            }
                            else
                            {
                                _path += Mth.Sqrt(dx * dx + dz * dz + dy * dy) * .075f;
                            }
                            //Console.WriteLine("AutoJumpMoveY+"); // Считаем
                            //_path += Mth.Sqrt(dx * dx + dz * dz) * .1f;
                            //_path += dy * .15f;
                        }
                    }
                    else if (!_isStartJump)
                    {
                        // Авто прыжок на месте
                        //Console.WriteLine("AutoJump-NoMoveY+"); // Считаем
                        _path += dy * .025f;
                    }
                    //else
                    //{
                    //    // Прыжок на месте
                    //    Console.WriteLine("Jump-NoMove5Y+"); // ---
                    //}
                }
                else
                {
                    _isStartJump = false;
                    if (_playerServer.IsSprinting()) // Бег xz
                    {
                        //Console.WriteLine("Sprinting");
                        _path += Mth.Sqrt(dx * dx + dz * dz) * .1f;
                        _playerServer.ConditionServer.StaminaMinus(1);
                    }
                    else if (_playerServer.IsSneaking()) // Крадётся xz
                    {
                        //Console.WriteLine("Sneaking");
                        _path += Mth.Sqrt(dx * dx + dz * dz) * .2f;
                    }
                    else
                    {
                        //Console.WriteLine("Move");
                        _path += Mth.Sqrt(dx * dx + dz * dz) * .0125f;
                    }
                }
            }
            else
            {
                if (dy > 0)
                {
                    if (dx != 0 || dz != 0)
                    {
                        // Под ногами нет блока этап взлёта
                        // Прыжок в движении
                        if (_playerServer.IsSprinting()) // Бег xz
                        {
                            //Console.WriteLine("JumpMoveY+ Sprinting");
                            _path += Mth.Sqrt(dx * dx + dz * dz + dy * dy) * .15f;
                        }
                        else if (_playerServer.IsSneaking()) // Крадётся xz
                        {
                            //Console.WriteLine("JumpMoveY+ Sneaking");
                            _path += Mth.Sqrt(dx * dx + dz * dz + dy * dy) * .2f;
                        }
                        else
                        {
                            //Console.WriteLine("JumpMoveY+");
                            _path += Mth.Sqrt(dx * dx + dz * dz + dy * dy) * .075f;
                        }
                    }
                    //else
                    //{
                    //    // Под ногами нет блока этап взлёта
                    //    // Прыжок на месте
                    //    Console.WriteLine("Jump-NoMoveY+"); // -- 
                    //}
                    _playerServer.ConditionServer.StaminaMinus(1);
                }
                else
                {
                    _isStartJump = false;

                    if (_playerServer.IsSprinting()) // Бег xz
                    {
                        _playerServer.ConditionServer.StaminaMinus(1);
                    }
                }
            }
            if (_path >= 1f)
            {
                int add = (int)_path;
                _path -= add;
                _playerServer.Attributes.AgilityAdd(_playerServer, add);
            }
        }
    }
}
