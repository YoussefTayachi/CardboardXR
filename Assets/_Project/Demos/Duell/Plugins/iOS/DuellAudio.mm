// Stellt die iOS-Audiositzung auf Wiedergabe und Aufnahme, damit das Elementduell das Schnipsen
// hört und die Klänge trotzdem laut aus dem Lautsprecher kommen, auch bei Lautlos-Schalter. Nötig,
// weil eine andere Demo die Sitzung vorher auf reine Wiedergabe gestellt haben kann; dann liefert
// das Mikrofon nur Stille.
#import <AVFoundation/AVFoundation.h>

extern "C" void DuellAudioAufnahme()
{
    AVAudioSession *session = [AVAudioSession sharedInstance];
    NSError *fehler = nil;
    [session setCategory:AVAudioSessionCategoryPlayAndRecord
             withOptions:AVAudioSessionCategoryOptionDefaultToSpeaker | AVAudioSessionCategoryOptionMixWithOthers
                   error:&fehler];
    if (fehler != nil) NSLog(@"[Duell] Audiositzung: %@", fehler);
    [session setActive:YES error:nil];
}
