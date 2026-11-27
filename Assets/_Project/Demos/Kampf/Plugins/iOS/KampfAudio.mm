// Stellt die iOS-Audiositzung auf Wiedergabe, damit Musik und Effekte auch bei eingeschaltetem
// Lautlos-Schalter zu hören sind. Unitys Standard (Ambient) verstummt sonst mit dem Schalter.
#import <AVFoundation/AVFoundation.h>

extern "C" void KampfAudioWiedergabe()
{
    AVAudioSession *session = [AVAudioSession sharedInstance];
    NSError *fehler = nil;
    [session setCategory:AVAudioSessionCategoryPlayback withOptions:AVAudioSessionCategoryOptionMixWithOthers error:&fehler];
    if (fehler != nil) NSLog(@"[Kampf] Audiositzung: %@", fehler);
    [session setActive:YES error:nil];
}
