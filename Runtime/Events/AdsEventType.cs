using System;

namespace SiPVLib.Ads.Events
{
    [Serializable]
    public enum AdsEventType
    {
        None = 0,
        Load,
        LoadSuccess,
        LoadFail,
        Call,
        Display,
        Close,
        DisplaySuccess,
        DisplayFail,
        Rewarded,
        Paid,
    }
}