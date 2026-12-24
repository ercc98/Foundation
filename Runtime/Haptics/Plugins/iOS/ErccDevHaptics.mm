// UIKit haptics for HapticsService. The preset numbers follow HapticPreset.cs:
// 0 Light, 1 Medium, 2 Heavy, 3 Success, 4 Error. Devices without a Taptic Engine do nothing.
#import <UIKit/UIKit.h>

static UIImpactFeedbackGenerator *sImpacts[3];
static UINotificationFeedbackGenerator *sNotification;

static void ErccDevHaptics_PlayOnMain(int preset)
{
    if (preset >= 0 && preset <= 2)
    {
        if (sImpacts[preset] == nil)
        {
            UIImpactFeedbackStyle style = preset == 0 ? UIImpactFeedbackStyleLight
                                        : preset == 1 ? UIImpactFeedbackStyleMedium
                                                      : UIImpactFeedbackStyleHeavy;
            sImpacts[preset] = [[UIImpactFeedbackGenerator alloc] initWithStyle:style];
        }

        [sImpacts[preset] impactOccurred];
        [sImpacts[preset] prepare];
    }
    else if (preset == 3 || preset == 4)
    {
        if (sNotification == nil)
            sNotification = [[UINotificationFeedbackGenerator alloc] init];

        [sNotification notificationOccurred:preset == 3 ? UINotificationFeedbackTypeSuccess
                                                        : UINotificationFeedbackTypeError];
        [sNotification prepare];
    }
}

extern "C" void ErccDevHaptics_Play(int preset)
{
    if ([NSThread isMainThread])
        ErccDevHaptics_PlayOnMain(preset);
    else
        dispatch_async(dispatch_get_main_queue(), ^{ ErccDevHaptics_PlayOnMain(preset); });
}
