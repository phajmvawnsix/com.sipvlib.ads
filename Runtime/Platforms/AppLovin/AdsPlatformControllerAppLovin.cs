using System.Linq;
using Cysharp.Threading.Tasks;
using SiPVLib.Ads.Configs;
using SiPVLib.Ads.Parameters;
using SiPVLib.Ads.Platforms;
using SiPVLib.Config;
using SiPVLib.Debugging;
using SiPVLib.Utilities;

namespace SiPVLib.Ads.Platforms.AppLovin
{
    // AppLovin discontinued its standalone SDK in favor of AppLovin MAX — there is no
    // separate classic AppLovin package to integrate against. This controller reuses the
    // MaxSdk API (same as AdsPlatformControllerMax) but is gated by its own scripting
    // define (SIPV_ADS_APPLOVIN) so it can be toggled independently of the Max platform.
    // Both can run simultaneously against different ad unit IDs without conflict, since
    // every MaxSdkCallbacks handler below filters by adUnitId.
    public class AdsPlatformControllerAppLovin : AdsPlatformController
    {
        protected override AdsPlatform PlatformType => AdsPlatform.AppLovin;

        protected override async UniTask<bool> OnInitializeAsync()
        {
#if SIPV_ADS_APPLOVIN
            try
            {
                var configPlatform = ConfigManager.GetAll<ConfigAdsPlatform>().FirstOrDefault(c => c.PlatformType == PlatformType);
                if (configPlatform != null && !string.IsNullOrEmpty(configPlatform.AppId))
                    MaxSdk.SetSdkKey(configPlatform.AppId);

                var tcs = new UniTaskCompletionSource<bool>();
                MaxSdkCallbacks.OnSdkInitializedEvent += _ => tcs.TrySetResult(true);
                MaxSdk.InitializeSdk();
                return await tcs.Task;
            }
            catch (System.Exception ex)
            {
                CustomLog.LogException(ex);
                return false;
            }
#else
            CustomLog.LogWarning("SIPV_ADS_APPLOVIN not defined — add it in Player Settings after confirming the MAX SDK is installed to enable this platform.");
            await UniTask.Delay(100);
            return true;
#endif
        }

        protected override IAd CreateAdInstance(AdsType adsType)
        {
            return adsType switch
            {
                AdsType.Rewarded => new AdRewardedAppLovin(),
                AdsType.Banner => new AdBannerAppLovin(),
                AdsType.Interstitial => new AdInterstitialAppLovin(),
                AdsType.AppOpen => new AdAppOpenAdAppLovin(),
                AdsType.Native => new AdNativeAdAppLovin(),
                _ => null
            };
        }

        protected override void ShowAdWithCallbacks(IAd ad, AdsShowParameters parameters)
        {
            AdsCallbackWrapper.ShowAdWithCallbacks(this, ad, parameters);
        }
    }
}

