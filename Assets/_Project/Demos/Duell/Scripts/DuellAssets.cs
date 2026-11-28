using UnityEngine;

namespace CardboardXR.Demos.Duell
{
    // Alle Materialien und die Figur des Duells an einer Stelle, damit das Duell im Zimmer und die
    // VR-Arena dieselben Effekte nutzen. Wird von DuellSetup angelegt (Duell Assets.asset).
    public class DuellAssets : ScriptableObject
    {
        public Material Fels, FelsGlas, Leuchten, Flaeche, Flamme, FlammeHell, Rauch, Glut, Punkt, Spur, Ring;
        public Material Glanz, Funkenbild, Ausbruch, Brandfleck, Holo;
        public GameObject Figur;
        public Material Haut, Haare, Augen, Oberteil, Hose, Guertel;
        public AudioClip MusikArena, MusikDuell;

        // Setzt die statischen Verweise der Effekt-, Figuren- und Anzeigeklassen.
        public void Anwenden(Transform kopf)
        {
            DuellFx.Fels = Fels; DuellFx.FelsGlas = FelsGlas; DuellFx.Leuchten = Leuchten; DuellFx.Flaeche = Flaeche;
            DuellFx.Flamme = Flamme; DuellFx.FlammeHell = FlammeHell; DuellFx.Rauch = Rauch; DuellFx.Glut = Glut; DuellFx.Punkt = Punkt;
            DuellFx.Spur = Spur; DuellFx.Ring = Ring; DuellFx.Glanz = Glanz; DuellFx.Funkenbild = Funkenbild;
            DuellFx.Ausbruch = Ausbruch; DuellFx.Brandfleck = Brandfleck; DuellFx.Holo = Holo;
            Baendiger.Vorlage = Figur; Baendiger.Haut = Haut; Baendiger.Haare = Haare; Baendiger.Augen = Augen;
            Baendiger.Oberteil = Oberteil; Baendiger.Hose = Hose; Baendiger.Guertel = Guertel;
            DuellHud.Holo = Holo; DuellHud.Kopf = kopf;
            Zuschauen.Kopf = kopf;
            DuellKlang.Erzeugen();
            // Core hat keinen AudioListener: ohne ihn bleibt alles stumm.
            if (Object.FindAnyObjectByType<AudioListener>() == null) kopf.gameObject.AddComponent<AudioListener>();
        }
    }
}
