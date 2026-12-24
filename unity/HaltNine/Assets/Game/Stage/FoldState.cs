#nullable enable
#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine.Android;
#endif

namespace HaltNine.Stage
{
    public enum FoldPosture
    {
        /// <summary>Closed, or a device without a fold.</summary>
        None,
        Flat,
        HalfOpen,
    }

    public static class FoldState
    {
        public static FoldPosture Current
        {
            get
            {
#if UNITY_ANDROID && !UNITY_EDITOR
                AndroidFoldingFeature[] folds = AndroidApplication.currentFoldingFeatures;
                if (folds != null && folds.Length > 0)
                {
                    return folds[0].state == AndroidFoldableState.HalfOpened ? FoldPosture.HalfOpen : FoldPosture.Flat;
                }
#endif
                return FoldPosture.None;
            }
        }
    }
}
