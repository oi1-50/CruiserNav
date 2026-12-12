using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;

namespace CruiserNav
{
    /// <summary>지도 이미지 위에 그린 경로(픽셀 좌표)</summary>
    public class MapRoute
    {
        public string Moon;
        public Vector2 Ship;
        public Vector2 Main;
        public List<Vector2> MainRoute = new List<Vector2>();
        public List<Vector2> FireRoute = new List<Vector2>();
    }

    public static class RouteDatabase
    {
        private static readonly Dictionary<string, MapRoute> routes = new Dictionary<string, MapRoute>(StringComparer.OrdinalIgnoreCase);

        public static void Load(string pluginDir)
        {
            string file = Path.Combine(pluginDir, "routes.txt");
            string text = File.Exists(file) ? File.ReadAllText(file) : DefaultRoutes.Text;
            Parse(text);
            Plugin.Log.LogInfo($"경로 {routes.Count}개 로드 ({(File.Exists(file) ? "routes.txt" : "기본값")})");
        }

        /// <summary>"41 Experimentation" 같은 행성 이름으로 경로 찾기</summary>
        public static MapRoute Find(string planetName)
        {
            if (string.IsNullOrEmpty(planetName)) return null;
            foreach (var kv in routes)
                if (planetName.IndexOf(kv.Key, StringComparison.OrdinalIgnoreCase) >= 0)
                    return kv.Value;
            return null;
        }

        private static void Parse(string text)
        {
            routes.Clear();
            MapRoute cur = null;
            foreach (var raw in text.Split('\n'))
            {
                string line = raw.Trim();
                if (line.Length == 0 || line.StartsWith("#")) continue;
                if (line.StartsWith("["))
                {
                    cur = new MapRoute { Moon = line.Trim('[', ']') };
                    routes[cur.Moon] = cur;
                    continue;
                }
                if (cur == null) continue;
                int eq = line.IndexOf('=');
                if (eq < 0) continue;
                string key = line.Substring(0, eq).Trim();
                var pts = ParsePoints(line.Substring(eq + 1));
                switch (key)
                {
                    case "ship": cur.Ship = pts[0]; break;
                    case "main": cur.Main = pts[0]; break;
                    case "main_route": cur.MainRoute = pts; break;
                    case "fire_route": cur.FireRoute = pts; break;
                }
            }
        }

        private static List<Vector2> ParsePoints(string s)
        {
            var list = new List<Vector2>();
            foreach (var tok in s.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries))
            {
                var xy = tok.Split(',');
                list.Add(new Vector2(
                    float.Parse(xy[0], CultureInfo.InvariantCulture),
                    float.Parse(xy[1], CultureInfo.InvariantCulture)));
            }
            return list;
        }
    }
}
