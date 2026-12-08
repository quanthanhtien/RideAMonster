using System;

namespace RideADino
{
    /// <summary>
    /// Placeholder for rewarded ads (GDD 13.1). No SDK is integrated: it shows a short overlay and grants
    /// the reward, so the reward flows can be tested. Never interrupts a ride.
    /// </summary>
    public static class AdService
    {
        /// <summary>Actually riding / in the air (being knocked down is fine: that's when the revive ad plays).</summary>
        static bool Riding => RunController.I && (RunController.I.State == RunState.Riding || RunController.I.State == RunState.Airborne);

        /// <summary>Interstitial placeholder (e.g. after declining a revive): a short full-screen ad, then continue.</summary>
        public static void ShowInterstitial(string placement, Action onDone)
        {
            Analytics.Log("interstitial_ad_requested", ("placement", placement));
            if (GameUI.I) GameUI.I.ShowAdOverlay(1.5f, () => { Analytics.Log("interstitial_ad_completed", ("placement", placement)); onDone?.Invoke(); });
            else onDone?.Invoke();
        }

        public static void ShowRewarded(string placement, Action onReward)
        {
            if (Riding) { GameUI.I?.Toast("Not during a ride"); return; }
            Analytics.Log("rewarded_ad_requested", ("placement", placement));
            if (GameUI.I) GameUI.I.ShowAdOverlay(1.5f, () => { Analytics.Log("rewarded_ad_completed", ("placement", placement)); onReward?.Invoke(); });
            else onReward?.Invoke();
        }
    }
}
