using Unity.Collections;
using UnityEditor;
     
namespace MyProject
{
    public static class LeakDetectionControl
    {
#if UNITY_EDITOR
        [MenuItem("MyProject/Jobs/Leak Detection")]
        private static void LeakDetection()
        {
            NativeLeakDetection.Mode = NativeLeakDetectionMode.Enabled;
        }
             
        [MenuItem("MyProject/Jobs/Leak Detection With Stack Trace")]
        private static void LeakDetectionWithStackTrace()
        {
            NativeLeakDetection.Mode = NativeLeakDetectionMode.EnabledWithStackTrace;
        }
             
        [MenuItem("MyProject/Jobs/No Leak Detection")]
        private static void NoLeakDetection()
        {
            NativeLeakDetection.Mode = NativeLeakDetectionMode.Disabled;
        }
#endif
    }
}
