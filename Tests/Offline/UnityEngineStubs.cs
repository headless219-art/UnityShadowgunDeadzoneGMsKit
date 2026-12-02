using System.Collections.Generic;
namespace UnityEngine
{
    public static class Mathf
    {
        public static int Clamp(int value, int min, int max)
        {
            if (value < min) return min;
            if (value > max) return max;
            return value;
        }
        public static int Min(int a, int b) { return a < b ? a : b; }
    }
    public static class PlayerPrefs
    {
        private static readonly Dictionary<string, int> Values = new Dictionary<string, int>();
        public static void SetInt(string key, int value) { Values[key] = value; }
        public static int GetInt(string key, int defaultValue)
        {
            int value;
            return Values.TryGetValue(key, out value) ? value : defaultValue;
        }
        public static void Save() { }
        public static void DeleteAll() { Values.Clear(); }
    }
}