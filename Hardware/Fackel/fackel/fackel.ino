// VR-Fackel: der Atom Lite (M5Stack, ESP32) als Funk-Controller für alle VR-Spiele.
// Bluetooth LE, Gerätename "VR-Fackel". Der große Knopf oben meldet Drücken und Loslassen,
// die Farb-LED darunter leuchtet in der Farbe, die das Spiel schickt (Elementfarbe, Taschenlampe).
//
// Dienst      7a1e0001-5c3a-4e8b-9f1d-6a2b0c4d8e01
//   Knopf     7a1e0002-...  lesen und melden: 1 Byte, 1 gedrückt, 0 losgelassen
//   Farbe     7a1e0003-...  schreiben: 3 Byte R, G, B (0 bis 255)
//   Ereignis  7a1e0004-...  melden: 1 Byte, 1 kurz, 2 lang (ab 0,5 s), 3 doppelt
//
// Atom Lite: Knopf an GPIO 39 (gedrückt = LOW), LED SK6812 an GPIO 27.
// Ohne Verbindung atmet die LED blau, verbunden zeigt sie die Spielfarbe in voller Helligkeit (die App
// setzt Magenta, damit die Kamera die LED findet, siehe LedVerfolgung).
#include <BLEDevice.h>
#include <BLEServer.h>
#include <BLE2902.h>

#define KNOPF_PIN 39
#define LED_PIN 27

static const char* DIENST = "7a1e0001-5c3a-4e8b-9f1d-6a2b0c4d8e01";
static const char* KNOPF = "7a1e0002-5c3a-4e8b-9f1d-6a2b0c4d8e01";
static const char* FARBE = "7a1e0003-5c3a-4e8b-9f1d-6a2b0c4d8e01";
static const char* EREIGNIS = "7a1e0004-5c3a-4e8b-9f1d-6a2b0c4d8e01";

BLECharacteristic* gKnopf;
BLECharacteristic* gEreignis;
volatile bool gVerbunden = false;
uint8_t gFarbe[3] = {255, 0, 255};

bool gGedrueckt = false;
uint32_t gWechsel = 0, gDrueckAb = 0, gLetztesKurz = 0;
bool gKurzWartet = false;

void led(uint8_t r, uint8_t g, uint8_t b) { rgbLedWrite(LED_PIN, r, g, b); }   // volle Helligkeit: die Kamera sucht die LED

class Verbindung : public BLEServerCallbacks {
  void onConnect(BLEServer*) override { gVerbunden = true; Serial.println("[Fackel] verbunden"); }
  void onDisconnect(BLEServer* s) override {
    gVerbunden = false;
    Serial.println("[Fackel] getrennt, werbe wieder");
    s->startAdvertising();
  }
};

class FarbeSetzen : public BLECharacteristicCallbacks {
  void onWrite(BLECharacteristic* c) override {
    String v = c->getValue();
    if (v.length() >= 3) {
      gFarbe[0] = v[0]; gFarbe[1] = v[1]; gFarbe[2] = v[2];
      Serial.printf("[Fackel] Farbe %d %d %d\n", gFarbe[0], gFarbe[1], gFarbe[2]);
    }
  }
};

void melden(BLECharacteristic* c, uint8_t wert) {
  c->setValue(&wert, 1);
  if (gVerbunden) c->notify();
}

void setup() {
  Serial.begin(115200);
  pinMode(KNOPF_PIN, INPUT);
  led(0, 0, 80);
  BLEDevice::init("VR-Fackel");
  BLEServer* server = BLEDevice::createServer();
  server->setCallbacks(new Verbindung());
  BLEService* dienst = server->createService(DIENST);
  gKnopf = dienst->createCharacteristic(KNOPF, BLECharacteristic::PROPERTY_READ | BLECharacteristic::PROPERTY_NOTIFY);
  gKnopf->addDescriptor(new BLE2902());
  uint8_t null = 0; gKnopf->setValue(&null, 1);
  gEreignis = dienst->createCharacteristic(EREIGNIS, BLECharacteristic::PROPERTY_READ | BLECharacteristic::PROPERTY_NOTIFY);
  gEreignis->addDescriptor(new BLE2902());
  BLECharacteristic* farbe = dienst->createCharacteristic(FARBE, BLECharacteristic::PROPERTY_WRITE | BLECharacteristic::PROPERTY_WRITE_NR);
  farbe->setCallbacks(new FarbeSetzen());
  dienst->start();
  BLEAdvertising* werbung = BLEDevice::getAdvertising();
  werbung->addServiceUUID(DIENST);
  werbung->setScanResponse(true);
  BLEDevice::startAdvertising();
  Serial.println("[Fackel] bereit, werbe als VR-Fackel");
}

void loop() {
  uint32_t jetzt = millis();
  bool unten = digitalRead(KNOPF_PIN) == LOW;

  // Entprellen: Zustand erst nach 15 ms gleichbleibend übernehmen
  if (unten != gGedrueckt && jetzt - gWechsel > 15) {
    gGedrueckt = unten;
    gWechsel = jetzt;
    melden(gKnopf, unten ? 1 : 0);
    if (unten) gDrueckAb = jetzt;
    else {
      uint32_t dauer = jetzt - gDrueckAb;
      if (dauer >= 500) { melden(gEreignis, 2); gKurzWartet = false; }
      else if (gKurzWartet && jetzt - gLetztesKurz < 350) { melden(gEreignis, 3); gKurzWartet = false; }
      else { gKurzWartet = true; gLetztesKurz = jetzt; }
    }
    Serial.printf("[Fackel] Knopf %s\n", unten ? "unten" : "oben");
  }
  // kurzer Druck erst melden, wenn kein zweiter folgt
  if (gKurzWartet && !gGedrueckt && jetzt - gLetztesKurz >= 350) { melden(gEreignis, 1); gKurzWartet = false; }

  // gedrückt: dieselbe Farbe, nur ohne Abschwächung, damit die Kamera sie weiter findet
  if (gGedrueckt && gVerbunden) led(gFarbe[0], gFarbe[1], gFarbe[2]);
  else if (gGedrueckt) led(255, 255, 255);
  else if (gVerbunden) led(gFarbe[0], gFarbe[1], gFarbe[2]);
  else {
    float a = 0.5f + 0.5f * sinf(jetzt / 600.0f);
    led(0, 0, (uint8_t)(40 + 200 * a));
  }
  delay(5);
}
