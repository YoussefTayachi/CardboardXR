// Verbindung zur VR-Fackel (M5Stack Atom Lite) über Bluetooth LE. Sucht nach dem Dienst der Fackel,
// verbindet sich, abonniert Knopf und Ereignis und schreibt die LED-Farbe. Geht die Verbindung
// verloren, sucht es von selbst weiter. Alles läuft auf der Hauptwarteschlange, wie Unitys Update,
// darum braucht der Puffer keine Sperre. Unity fragt jedes Bild mit FackelNaechstes() ab.
//
// Dienst    7a1e0001-5c3a-4e8b-9f1d-6a2b0c4d8e01
// Knopf     7a1e0002-...  melden: 1 Byte, 1 gedrückt, 0 losgelassen
// Farbe     7a1e0003-...  schreiben: 3 Byte RGB
// Ereignis  7a1e0004-...  melden: 1 Byte, 1 kurz, 2 lang, 3 doppelt
#import <Foundation/Foundation.h>
#import <CoreBluetooth/CoreBluetooth.h>

static NSString* const kDienst = @"7A1E0001-5C3A-4E8B-9F1D-6A2B0C4D8E01";
static NSString* const kKnopf = @"7A1E0002-5C3A-4E8B-9F1D-6A2B0C4D8E01";
static NSString* const kFarbe = @"7A1E0003-5C3A-4E8B-9F1D-6A2B0C4D8E01";
static NSString* const kEreignis = @"7A1E0004-5C3A-4E8B-9F1D-6A2B0C4D8E01";

// Ereignisse an Unity: 1 kurz, 2 lang, 3 doppelt, 10 Knopf gedrückt, 11 Knopf losgelassen
static int s_Puffer[64];
static int s_Lesen = 0, s_Schreiben = 0;
static int s_Status = 0;   // 0 aus, 1 sucht, 2 verbindet, 3 verbunden, 4 Bluetooth aus oder verboten

static void Ablegen(int e)
{
    int naechster = (s_Schreiben + 1) % 64;
    if (naechster == s_Lesen) return;   // voll: lieber verwerfen als überschreiben
    s_Puffer[s_Schreiben] = e;
    s_Schreiben = naechster;
}

@interface FackelZentrale : NSObject <CBCentralManagerDelegate, CBPeripheralDelegate>
@property (nonatomic, strong) CBCentralManager* zentrale;
@property (nonatomic, strong) CBPeripheral* geraet;
@property (nonatomic, strong) CBCharacteristic* farbe;
@property (nonatomic) uint8_t r, g, b;
@property (nonatomic) BOOL farbeOffen;
@end

@implementation FackelZentrale

- (instancetype)init
{
    if ((self = [super init]))
        self.zentrale = [[CBCentralManager alloc] initWithDelegate:self queue:dispatch_get_main_queue()];
    return self;
}

- (void)suchen
{
    if (self.zentrale.state != CBManagerStatePoweredOn) return;
    s_Status = 1;
    [self.zentrale scanForPeripheralsWithServices:@[[CBUUID UUIDWithString:kDienst]] options:nil];
    NSLog(@"[Fackel] suche");
}

- (void)centralManagerDidUpdateState:(CBCentralManager*)central
{
    if (central.state == CBManagerStatePoweredOn) [self suchen];
    else { s_Status = 4; NSLog(@"[Fackel] Bluetooth nicht bereit: %ld", (long)central.state); }
}

- (void)centralManager:(CBCentralManager*)central didDiscoverPeripheral:(CBPeripheral*)peripheral
     advertisementData:(NSDictionary<NSString*, id>*)advertisementData RSSI:(NSNumber*)RSSI
{
    [central stopScan];
    self.geraet = peripheral;
    peripheral.delegate = self;
    s_Status = 2;
    NSLog(@"[Fackel] gefunden: %@", peripheral.name);
    [central connectPeripheral:peripheral options:nil];
}

- (void)centralManager:(CBCentralManager*)central didConnectPeripheral:(CBPeripheral*)peripheral
{
    [peripheral discoverServices:@[[CBUUID UUIDWithString:kDienst]]];
}

- (void)centralManager:(CBCentralManager*)central didFailToConnectPeripheral:(CBPeripheral*)peripheral error:(NSError*)error
{
    NSLog(@"[Fackel] Verbinden fehlgeschlagen: %@", error);
    self.geraet = nil; self.farbe = nil;
    [self suchen];
}

- (void)centralManager:(CBCentralManager*)central didDisconnectPeripheral:(CBPeripheral*)peripheral error:(NSError*)error
{
    NSLog(@"[Fackel] getrennt");
    self.geraet = nil; self.farbe = nil;
    [self suchen];
}

- (void)peripheral:(CBPeripheral*)peripheral didDiscoverServices:(NSError*)error
{
    for (CBService* dienst in peripheral.services)
        if ([dienst.UUID isEqual:[CBUUID UUIDWithString:kDienst]])
            [peripheral discoverCharacteristics:nil forService:dienst];
}

- (void)peripheral:(CBPeripheral*)peripheral didDiscoverCharacteristicsForService:(CBService*)service error:(NSError*)error
{
    for (CBCharacteristic* c in service.characteristics)
    {
        if ([c.UUID isEqual:[CBUUID UUIDWithString:kKnopf]] || [c.UUID isEqual:[CBUUID UUIDWithString:kEreignis]])
            [peripheral setNotifyValue:YES forCharacteristic:c];
        else if ([c.UUID isEqual:[CBUUID UUIDWithString:kFarbe]])
            self.farbe = c;
    }
    s_Status = 3;
    NSLog(@"[Fackel] verbunden");
    if (self.farbeOffen) [self schreibeFarbe];
}

- (void)peripheral:(CBPeripheral*)peripheral didUpdateValueForCharacteristic:(CBCharacteristic*)characteristic error:(NSError*)error
{
    if (error != nil || characteristic.value.length < 1) return;
    uint8_t wert = ((const uint8_t*)characteristic.value.bytes)[0];
    if ([characteristic.UUID isEqual:[CBUUID UUIDWithString:kEreignis]]) { if (wert >= 1 && wert <= 3) Ablegen(wert); }
    else if ([characteristic.UUID isEqual:[CBUUID UUIDWithString:kKnopf]]) Ablegen(wert ? 10 : 11);
}

- (void)schreibeFarbe
{
    if (self.geraet == nil || self.farbe == nil) { self.farbeOffen = YES; return; }
    uint8_t daten[3] = { self.r, self.g, self.b };
    CBCharacteristicWriteType art = (self.farbe.properties & CBCharacteristicPropertyWriteWithoutResponse)
        ? CBCharacteristicWriteWithoutResponse : CBCharacteristicWriteWithResponse;
    [self.geraet writeValue:[NSData dataWithBytes:daten length:3] forCharacteristic:self.farbe type:art];
    self.farbeOffen = NO;
}

@end

static FackelZentrale* s_Zentrale = nil;

extern "C" void FackelStarten()
{
    if (s_Zentrale == nil) s_Zentrale = [[FackelZentrale alloc] init];
}

extern "C" int FackelStatus() { return s_Status; }

// Nächstes Ereignis oder 0, wenn keins wartet.
extern "C" int FackelNaechstes()
{
    if (s_Lesen == s_Schreiben) return 0;
    int e = s_Puffer[s_Lesen];
    s_Lesen = (s_Lesen + 1) % 64;
    return e;
}

extern "C" void FackelFarbe(int r, int g, int b)
{
    if (s_Zentrale == nil) return;
    s_Zentrale.r = (uint8_t)MAX(0, MIN(255, r));
    s_Zentrale.g = (uint8_t)MAX(0, MIN(255, g));
    s_Zentrale.b = (uint8_t)MAX(0, MIN(255, b));
    [s_Zentrale schreibeFarbe];
}
