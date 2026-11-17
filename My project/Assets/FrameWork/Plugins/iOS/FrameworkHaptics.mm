#import <UIKit/UIKit.h>

// Phát phản hồi gốc của iOS; thiết bị không hỗ trợ sẽ tự bỏ qua.
extern "C" void FrameworkPlayHaptic(int strength)
{
    if (@available(iOS 10.0, *))
    {
        static UIImpactFeedbackGenerator *generators[3];
        int index = strength < 0 ? 0 : (strength > 2 ? 2 : strength);
        if (generators[index] == nil)
        {
            UIImpactFeedbackStyle styles[] = {
                UIImpactFeedbackStyleLight, UIImpactFeedbackStyleMedium, UIImpactFeedbackStyleHeavy
            };
            generators[index] = [[UIImpactFeedbackGenerator alloc] initWithStyle:styles[index]];
        }
        [generators[index] prepare];
        [generators[index] impactOccurred];
    }
}
