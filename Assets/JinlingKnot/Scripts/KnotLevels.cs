using System;

namespace JinlingKnot
{
    public static class KnotLevels
    {
        public const int Count = 11;
        static readonly string[] Titles = new string[Count]
        {
            "秦淮初织", "单线回环", "双环映月", "海棠花窗",
            "燕剪春风", "六朝流光", "云锦回纹", "金陵团花",
            "金陵蝶影", "团锦结", "盘长结"
        };

        static int Validate(int level)
        {
            if (level < 1 || level > Count) throw new ArgumentOutOfRangeException(nameof(level));
            return level;
        }

        public static string Title(int level) => Titles[Validate(level) - 1];
        public static string RouteName(int level) => level == 1 ? "Route" : $"Route{Validate(level):00}";
        public static string MusicName(int level) => Validate(level) <= 2 ? "AuthoredWeave" : $"Weave{level:00}";
        public static string SaveKey(int level) => $"Qinhuai{Validate(level):00}";
    }
}
