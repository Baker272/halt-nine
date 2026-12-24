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
        /// <summary>Half open with the fold running from side to side, so that one half stands and the other lies flat.</summary>
        public static bool IsTableTop
        {
            get
            {
#if UNITY_ANDROID && !UNITY_EDITOR
                AndroidFoldingFeature[] folds = AndroidApplication.currentFoldingFeatures;
                return folds != null && folds.Length > 0 && folds[0].state == AndroidFoldableState.HalfOpened
                    && folds[0].orientation == AndroidFoldableOrientation.Horizontal;
#else
                return false;
#endif
            }
        }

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
