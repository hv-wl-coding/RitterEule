using Microsoft.Xna.Framework;

namespace RitterEule.Figuren;

// 88.) spezialisierte abstrakte Unterklasse zu Figur
// erbt Position, Skalierung, AktuelleGroesse, Zeichnen() & Aktualisieren()
// abstrakt weil noch kein konrkreter NPC wie Enemy sondern gilt für alle Nicht-Spieler-Figuren
public abstract class NPC : Figur
{
    // Namen des NPC (unveränderlich) speichern (evtl. für Dialoge oder Namensschilder)
    public string Name { get; }
    // Sprech- oder Hinweistext des NPC (für später)
    // im Spielverlauf änderbar
    public string DialogText { get; set; }
    
    // 89.) geschützter Konstruktor mit Basis-Klassen Aufruf (für abgeleitete Klassen wie später Händler)
    protected NPC(string name, Vector2 startPosition, string dialogText = "", float skalierung = 0.75f) : base(startPosition, skalierung) // startPosition & skalierung an Konstruktor von Figur weiterreichen
    {
        // initialisiert Name & Dialogtext
        Name = name;
        DialogText = dialogText;
    }

    // 90.) liefert DialogText zurück wenn Spieler mit NPC interagieren
    public virtual string Interagieren()
    {
        return DialogText;
    }
}