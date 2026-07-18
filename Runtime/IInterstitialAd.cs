using UnityEngine.Events;

namespace SiPVLib.Ads
{
    public interface IInterstitialAd : IAd
    {
        public void ShowAd(string id, UnityAction onDisplayed, UnityAction onClosed, UnityAction<string> onDisplayFailed, UnityAction<string, double> onPaid);

    }
}