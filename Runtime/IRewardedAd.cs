using System;
using SiPVLib.Ads.Events;
using UnityEngine.Events;

namespace SiPVLib.Ads
{
    public interface IRewardedAd : IAd
    {
        public void ShowAd(string id, UnityAction onDisplayed, UnityAction<AdsEventRewarded> onRewardedSuccess,
            UnityAction<string> onRewardedFailed, UnityAction onRewardedClosed, UnityAction<string, double> onPaid);
    }
}