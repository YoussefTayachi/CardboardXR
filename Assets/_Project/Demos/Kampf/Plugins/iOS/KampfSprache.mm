// Sprachbefehle für den Monsterkampf: hört über das Mikrofon und erkennt Sprache mit Apples
// Spracherkennung (Speech-Framework), auf dem Gerät, wenn es Deutsch dort kann. Unity fragt jedes
// Bild den bisher erkannten Text ab (KampfSpracheText) und sucht darin Befehlswörter. Jeder neue
// Erkennungslauf zählt die Runde hoch, dann beginnt Unity wieder beim ersten Wort.
// Ein Lauf endet nach Stille, Fehler oder spätestens nach 50 s (Apple begrenzt auf eine Minute),
// danach startet sofort der nächste.
#import <Foundation/Foundation.h>
#import <AVFoundation/AVFoundation.h>
#import <Speech/Speech.h>

static SFSpeechRecognizer *s_Erkenner;
static SFSpeechAudioBufferRecognitionRequest *s_Anfrage;
static SFSpeechRecognitionTask *s_Aufgabe;
static AVAudioEngine *s_Motor;
static NSString *s_Text = @"";
static NSLock *s_Sperre;
static int s_Runde = 0;
static int s_Zustand = 0;      // 0 aus, 1 fragt um Erlaubnis, 2 hört, -1 nicht erlaubt, -2 Fehler
static bool s_Soll = false;
static NSDate *s_Beginn;

static void SpracheStarten(void);

static void SpracheBeenden(void)
{
    if (s_Motor != nil)
    {
        [s_Motor stop];
        [[s_Motor inputNode] removeTapOnBus:0];
    }
    if (s_Anfrage != nil) [s_Anfrage endAudio];
    if (s_Aufgabe != nil) [s_Aufgabe cancel];
    s_Anfrage = nil;
    s_Aufgabe = nil;
    s_Motor = nil;
}

// Nächster Lauf, kurz verzögert, damit ein Fehler nicht im Kreis startet.
static void SpracheNeu(double verzoegerung)
{
    SpracheBeenden();
    if (!s_Soll) { s_Zustand = 0; return; }
    dispatch_after(dispatch_time(DISPATCH_TIME_NOW, (int64_t)(verzoegerung * NSEC_PER_SEC)), dispatch_get_main_queue(), ^{
        if (s_Soll && s_Aufgabe == nil) SpracheStarten();
    });
}

static void SpracheStarten(void)
{
    AVAudioSession *sitzung = [AVAudioSession sharedInstance];
    NSError *fehler = nil;
    // Aufnehmen und abspielen zugleich, Ton weiter über den Lautsprecher (nicht die Hörmuschel)
    [sitzung setCategory:AVAudioSessionCategoryPlayAndRecord
                    mode:AVAudioSessionModeDefault
                 options:(AVAudioSessionCategoryOptionDefaultToSpeaker | AVAudioSessionCategoryOptionMixWithOthers | AVAudioSessionCategoryOptionAllowBluetoothA2DP)
                   error:&fehler];
    if (fehler != nil) NSLog(@"[Kampf] Sprache: Audiositzung %@", fehler);
    [sitzung setActive:YES error:nil];

    s_Motor = [[AVAudioEngine alloc] init];
    SFSpeechAudioBufferRecognitionRequest *anfrage = [[SFSpeechAudioBufferRecognitionRequest alloc] init];
    anfrage.shouldReportPartialResults = YES;
    if (s_Erkenner.supportsOnDeviceRecognition) anfrage.requiresOnDeviceRecognition = YES;
    anfrage.taskHint = SFSpeechRecognitionTaskHintSearch;
    anfrage.contextualStrings = @[@"Feuer", @"Flammenwurf", @"Kratzer", @"Kralle", @"Angriff", @"Ausweichen",
                                  @"Weg", @"Spring", @"Links", @"Rechts", @"Dahin", @"Lauf", @"Ran", @"Zurück", @"Glutsturm", @"Spezial",
                                  @"Wurf", @"Werfen", @"Pack", @"Faust", @"Schlag", @"Blitz", @"Donner", @"Donnerkeil", @"Funkenstrahl",
                                  @"Blitzsprung", @"Wasserstrahl", @"Flutwelle", @"Schutz"];
    if (@available(iOS 16.0, *)) anfrage.addsPunctuation = NO;
    s_Anfrage = anfrage;

    AVAudioInputNode *eingang = [s_Motor inputNode];
    AVAudioFormat *format = [eingang outputFormatForBus:0];
    if (format.sampleRate <= 0 || format.channelCount == 0)
    {
        NSLog(@"[Kampf] Sprache: kein Mikrofon-Format");
        s_Zustand = -2;
        SpracheNeu(2.0);
        return;
    }
    [eingang installTapOnBus:0 bufferSize:1024 format:format block:^(AVAudioPCMBuffer *puffer, AVAudioTime *zeit) {
        [anfrage appendAudioPCMBuffer:puffer];
    }];
    [s_Motor prepare];
    if (![s_Motor startAndReturnError:&fehler])
    {
        NSLog(@"[Kampf] Sprache: Mikrofon startet nicht %@", fehler);
        s_Zustand = -2;
        SpracheNeu(2.0);
        return;
    }

    [s_Sperre lock];
    s_Runde++;
    s_Text = @"";
    int runde = s_Runde;
    [s_Sperre unlock];
    s_Beginn = [[NSDate alloc] init];
    s_Zustand = 2;

    s_Aufgabe = [s_Erkenner recognitionTaskWithRequest:anfrage resultHandler:^(SFSpeechRecognitionResult *ergebnis, NSError *fehler2) {
        bool ende = fehler2 != nil;
        if (ergebnis != nil)
        {
            [s_Sperre lock];
            if (runde == s_Runde) s_Text = [ergebnis.bestTranscription.formattedString copy];
            [s_Sperre unlock];
            if (ergebnis.isFinal) ende = true;
        }
        if (ende)
        {
            dispatch_async(dispatch_get_main_queue(), ^{
                if (runde == s_Runde) SpracheNeu(fehler2 != nil ? 0.3 : 0.05);
            });
        }
    }];
}

extern "C" void KampfSpracheStarten()
{
    if (s_Sperre == nil) s_Sperre = [[NSLock alloc] init];
    s_Soll = true;
    if (s_Zustand == 1 || s_Aufgabe != nil) return;
    if (s_Erkenner == nil)
        s_Erkenner = [[SFSpeechRecognizer alloc] initWithLocale:[NSLocale localeWithLocaleIdentifier:@"de-DE"]];
    if (s_Erkenner == nil) { s_Zustand = -2; NSLog(@"[Kampf] Sprache: kein Erkenner für Deutsch"); return; }
    s_Zustand = 1;
    [SFSpeechRecognizer requestAuthorization:^(SFSpeechRecognizerAuthorizationStatus status) {
        dispatch_async(dispatch_get_main_queue(), ^{
            if (status != SFSpeechRecognizerAuthorizationStatusAuthorized) { s_Zustand = -1; return; }
            [[AVAudioSession sharedInstance] requestRecordPermission:^(BOOL erlaubt) {
                dispatch_async(dispatch_get_main_queue(), ^{
                    if (!erlaubt) { s_Zustand = -1; return; }
                    if (s_Soll) SpracheStarten(); else s_Zustand = 0;
                });
            }];
        });
    }];
}

extern "C" void KampfSpracheStoppen()
{
    s_Soll = false;
    SpracheBeenden();
    if (s_Zustand > 0) s_Zustand = 0;
}

extern "C" int KampfSpracheZustand()
{
    // Lauf zu lang: neu beginnen, bevor Apple ihn nach einer Minute abbricht
    if (s_Zustand == 2 && s_Beginn != nil && [[NSDate date] timeIntervalSinceDate:s_Beginn] > 50.0)
    {
        s_Beginn = nil;
        SpracheNeu(0.05);
    }
    return s_Zustand;
}

extern "C" int KampfSpracheRunde()
{
    if (s_Sperre == nil) return 0;
    [s_Sperre lock];
    int r = s_Runde;
    [s_Sperre unlock];
    return r;
}

// Unity gibt den zurückgegebenen Speicher selbst mit free() frei.
extern "C" char *KampfSpracheText()
{
    if (s_Sperre == nil) return strdup("");
    [s_Sperre lock];
    const char *t = [s_Text UTF8String];
    char *kopie = strdup(t != NULL ? t : "");
    [s_Sperre unlock];
    return kopie;
}
