using UnityEngine;

namespace Oreshnik
{
    /// <summary>
    /// Мост к Java-плагину автообновления (com.angrycatgameprod.oreshnik.UpdateManager).
    /// Плагин лежит в Assets/Plugins/Android/OreshnikUpdater.jar, провайдер и разрешения — в AndroidManifest.xml.
    /// </summary>
    public static class AndroidUpdater
    {
        const string UnityPlayerClass = "com.unity3d.player.UnityPlayer";
        const string UpdaterClass = "com.angrycatgameprod.oreshnik.UpdateManager";

        public static void CheckOnStart()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (AndroidJavaClass up = new AndroidJavaClass(UnityPlayerClass))
                using (AndroidJavaObject activity = up.GetStatic<AndroidJavaObject>("currentActivity"))
                using (AndroidJavaClass um = new AndroidJavaClass(UpdaterClass))
                {
                    um.CallStatic("checkOnStart", activity);
                }
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("Oreshnik updater: " + e.Message);
            }
#endif
        }

        public static void OnHostResume()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (AndroidJavaClass up = new AndroidJavaClass(UnityPlayerClass))
                using (AndroidJavaObject activity = up.GetStatic<AndroidJavaObject>("currentActivity"))
                using (AndroidJavaClass um = new AndroidJavaClass(UpdaterClass))
                {
                    um.CallStatic("onHostResume", activity);
                }
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("Oreshnik updater: " + e.Message);
            }
#endif
        }
    }
}
