using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CruiserNav
{
    [BepInPlugin(GUID, NAME, VERSION)]
    public class Plugin : BaseUnityPlugin
    {
        public const string GUID = "oi1-50.cruisernav";
        public const string NAME = "CruiserNav";
        public const string VERSION = "1.0.0";

        internal static ManualLogSource Log;
        internal static ConfigEntry<bool> ShowArrows;
        internal static ConfigEntry<Key> ToggleKey;
        internal static ConfigEntry<bool> ShowFireExits;
        internal static ConfigEntry<bool> OnlyWhileDriving;
        internal static ConfigEntry<float> RefreshInterval;
        internal static ConfigEntry<float> ArrowSpacing;

        private void Awake()
        {
            Log = Logger;
            ShowArrows       = Config.Bind("General", "ShowArrows", true, "화살표 켜기/끄기 (게임 중 토글 키로 변경 가능)");
            ToggleKey        = Config.Bind("General", "ToggleKey", Key.N, "화살표 켜기/끄기 키");
            ShowFireExits    = Config.Bind("General", "ShowFireExits", true, "후문(비상구) 경로(파랑)도 표시");
            OnlyWhileDriving = Config.Bind("General", "OnlyWhileDriving", true, "내가 크루저를 운전할 때만 표시");
            RefreshInterval  = Config.Bind("General", "RefreshInterval", 0.5f, "경로 갱신 주기(초)");
            ArrowSpacing     = Config.Bind("Visual", "ArrowSpacing", 4f, "화살표 간격(m)");

            RouteDatabase.Load(Path.GetDirectoryName(Info.Location));

            // 씬 전환 시 파괴되지 않도록 별도 오브젝트에 부착
            var go = new GameObject("CruiserNav");
            go.hideFlags = HideFlags.HideAndDontSave;
            DontDestroyOnLoad(go);
            go.AddComponent<CruiserNavigator>();

            Log.LogInfo($"{NAME} {VERSION} loaded");
        }
    }
}
    }
}
