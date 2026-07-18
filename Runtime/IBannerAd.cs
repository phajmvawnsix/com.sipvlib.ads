using UnityEngine;
using UnityEngine.Events;

namespace SiPVLib.Ads
{
    public interface IBannerAd : IAd
    {
        public void ShowAd(string id, TextAnchor anchor, Vector2 position, UnityAction onDisplayed, UnityAction onClosed, UnityAction<string> onDisplayFailed, UnityAction<string, double> onPaid);
        public long GetShowDuration();

    }
}