using Cysharp.Threading.Tasks;
using SiPVLib.Ads.Configs;
using SiPVLib.Ads.Parameters;
using SiPVLib.Ads.Platforms;
using SiPVLib.Debugging;
using SiPVLib.Utilities;

namespace SiPVLib.Ads.Platforms.AdMob
{
    public class AdsPlatformControllerAdMob : AdsPlatformController
    {
        protected override AdsPlatform PlatformType => AdsPlatform.AdMob; 

        protected override async UniTask<bool> OnInitializeAsync()
        {
#if SIPV_ADS_ADMOB
            try
            {
                var tcs = new UniTaskCompletionSource<bool>();
                GoogleMobileAds.Api.MobileAds.Initialize(_ => tcs.TrySetResult(true));
                return await tcs.Task;
            }
            catch (System.Exception ex)
            {
                CustomLog.LogException(ex);
                return false;
            }
#else
            CustomLog.LogWarning("SIPV_ADS_ADMOB not defined — AdMob SDK not installed. Add com.google.ads.mobile package to enable.");
            await UniTask.Delay(100);
            return true;
#endif
        }

        protected override IAd CreateAdInstance(AdsType adsType)
        {
            return adsType switch
            {
                AdsType.Rewarded => new AdRewardedAdMob(),
                AdsType.Banner => new AdBannerAdMob(),
                AdsType.Interstitial => new AdInterstitialAdMob(),
                AdsType.AppOpen => new AdAppOpenAdAdMob(),
                AdsType.Native => new AdNativeAdAdMob(),
                _ => null
            };
        }

        protected override void ShowAdWithCallbacks(IAd ad, AdsShowParameters parameters)
        {
            AdsCallbackWrapper.ShowAdWithCallbacks(this, ad, parameters);
        }
    }
}

