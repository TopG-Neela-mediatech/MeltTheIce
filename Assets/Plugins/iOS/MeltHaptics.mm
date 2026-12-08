// Light impact haptic for Melt the Ice (called from Haptics.cs on iOS).
#import <UIKit/UIKit.h>

extern "C" void _MeltHapticLight()
{
    static UIImpactFeedbackGenerator *generator = nil;
    if (generator == nil) generator = [[UIImpactFeedbackGenerator alloc] initWithStyle:UIImpactFeedbackStyleLight];
    [generator impactOccurred];
    [generator prepare];
}
