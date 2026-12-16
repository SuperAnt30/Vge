using System;
using WinGL.Util;

namespace Vge.Entity.Player
{
    /// <summary>
    /// Покачивание камеры при ходьбе (View Bobbing), только для клиента
    /// </summary>
    public class ViewBobbing
    {
        /// <summary>
        /// Включено ли (настройка игрока)
        /// </summary>
        public bool Enabled = true;

        /// <summary>
        /// Фаза шага
        /// </summary>
        private float _distance;
        /// <summary>
        /// Фаза шага прошлого такта
        /// </summary>
        private float _distancePrev;
        /// <summary>
        /// Сила покачивания
        /// </summary>
        private float _bob;
        /// <summary>
        /// Сила покачивания прошлого такта
        /// </summary>
        private float _bobPrev;

        /// <summary>
        /// В такте игрока. dx, dz — горизонтальное смещение за такт, motionY — вертикальная скорость
        /// </summary>
        public void Update(float dx, float dz, bool onGround, bool dead)
        {
            if (Enabled)
            {
                _distancePrev = _distance;
                _bobPrev = _bob;

                float step = Mth.Sqrt(dx * dx + dz * dz);
                // 0.3 вместо 0.6: блок вдвое меньше, шагов на блок вдвое меньше
                _distance += step * .33f;// .3f; // .33 подогнал примерно по анимации ходьбы 2026-12-16

                // Скорость в шагах Minecraft: делим на 2, предел 0.1
                float speed = Math.Min(step * .5f, .1f);
                if (!onGround || dead) speed = 0f;
                _bob += (speed - _bob) * .1f; // .4f;
            }
        }

        /// <summary>
        /// Применить покачивание к направлению взгляда и верху камеры.
        /// Возвращает смещение глаза, его прибавить к позиции камеры
        /// </summary>
        /// <param name="front">Направление взгляда (нормализованное)</param>
        /// <param name="up">Верх камеры; можно мировой (0, 1, 0)</param>
        public void Apply(ref Vector3 front, ref Vector3 up, float timeIndex)
        {
            if (Enabled)
            {
                float distance = _distancePrev + (_distance - _distancePrev) * timeIndex;
                float bob = _bobPrev + (_bob - _bobPrev) * timeIndex;
                float phase = -distance * Glm.Pi;

                // Правая ось и верх, строго перпендикулярный взгляду
                // (если передан мировой up (0,1,0), он не перпендикулярен front при взгляде вверх или вниз)
                Vector3 right = Glm.Cross(front, up).Normalize();
                Vector3 camUp = Glm.Cross(right, front);

                // Кивок вниз на шаге + наклон при падении: поворот вокруг правой оси
                float nod = (Math.Abs(Glm.Cos(phase - .2f) * bob) * 5f) / Glm.DegreesInRadians;
                float cn = Glm.Cos(nod), sn = Glm.Sin(nod);
                
                Vector3 u = camUp * cn + front * sn;
                front = front * cn - camUp * sn;

                // Крен влево-вправо: поворот верха вокруг взгляда
                float roll = Glm.Sin(phase) * bob * 3 / Glm.DegreesInRadians;
                up = u * Glm.Cos(roll) + right * Glm.Sin(roll);
            }
            // Смещение глаза: вбок и вниз на каждом шаге (вдвое в блоках — у вас блок 50 см)
            //return r * (Glm.Sin(phase) * bob) + u * (-Math.Abs(Glm.Cos(phase) * bob) * 2f);
        }
    }
}
