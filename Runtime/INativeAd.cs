using UnityEngine;
using UnityEngine.Events;

namespace SiPVLib.Ads
{
    public interface INativeAd : IAd
    {
        public void ShowAd(string id, TextAnchor anchor, Vector2 position, float aspectRatio, UnityAction onDisplayed, UnityAction onClosed, UnityAction<string> onDisplayFailed, UnityAction<string, double> onPaid);
        public long GetShowDuration();
    }
}