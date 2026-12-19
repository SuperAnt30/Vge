using WinGL.Util;

namespace Vge.Navigator
{
    /// <summary>
    /// Точка навигации
    /// </summary>
    public class NavigatorPoint
    {
        public int X { get; private set; }
        public int Z { get; private set; }
        public readonly NavigatorType Type;
        public readonly byte TypeIndex;
        public string Name { get; private set; } = "";
        public bool IsEmpty { get; private set; } = true;

        public NavigatorPoint(int typeIndex)
        {
            Type = (NavigatorType)typeIndex;
            TypeIndex = (byte)typeIndex; 
        }

        public void Remove() => IsEmpty = true;

        public void SetPoint(NavigatorPoint point)
        {
            X = point.X;
            Z = point.Z;
            Name = point.Name;
            IsEmpty = false;
        }

        public void SetPoint(int x, int z)
        {
            X = x;
            Z = z;
            IsEmpty = false;
        }

        public void SetPoint(int x, int z, string name)
        {
            X = x;
            Z = z;
            Name = name;
            IsEmpty = false;
        }

        /// <summary>
        /// Получить дистанцию до точки
        /// </summary>
        public float Distance(float x, float z) => Glm.Distance(x, z, X, Z) * .5f;

        public override string ToString()
        {
            if (IsEmpty) return "Empty";
            return Type + " " + X + " " + Z;
        }
    }
}
