using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace RitterEule.Figuren;

// 84.) abstrakte Basisklasse Figur
// keine direkte Instanz nur konkrete/spezialisierte Unterklassen (Spieler & NPC)
// Gemeinsamkeiten (keine bestimmte Steuerung oder KI)
public abstract class Figur
{
    // gemeinsame Grundkantenlänge (Spieler & NPC nutzen die selbe Normgröße)
    public const int BasisGroesse = 128;

    // speichert obere linke Ecke in den Weltkoordinaten (les- & schreibbar)
    public Vector2 Position { get; set; }
    // erlaubt Größenanpassungen (z.B. die Eule auf 75%, siehe KnightOwl)
    public float Skalierung { get; set; }

    // calculatet Property (Ganzzahl aus BasisGröße und Skalierungswert)
    // Zielrechtecke passen immer zur aktuellen Skalierung ohne veralteten Wert zu laden
    public int AktuelleGroesse => (int)MathF.Round(BasisGroesse * Skalierung);

    // 85.) geschützter Konstruktor (kann durch abgeleitete Klassen aufgerufen werden)
    protected Figur(Vector2 startPosition, float skalierung = 1f)
    {
        // sofort beim Anlegen einer Unterklasse initialisieren (noch vor Update & Draw Durchlauf)
        Position = startPosition;
        Skalierung = skalierung;
    }

    // 86.) erzwingt in jeder Unterklasse eine Aktualisieren-Methode
    // jede Figur aktualisiert Zustand zeitabhängig, wie bestimmt die Unterklasse selber, z.B. Tastatureingabe bei Spieler)
    public abstract void Aktualisieren(float vergangeneZeit);

    // 87.) Überschreibbare Renderlogik
    // virtual erlaubt z.B: Spieler eigene Textur-/Animationsauswahl und danach base.Zeichnen() wiederzuverwenden
    public virtual void Zeichnen(SpriteBatch zeichenStapel, Texture2D? textur, Rectangle? quellAusschnitt = null, SpriteEffects effekte = SpriteEffects.None)
    {
        if (textur == null)                                                                                             // fängt null-Referenzen beim Zeichnen ab
            return;

        zeichenStapel.Draw(
            textur,
            // Ziel-Rectangle aus Position und AktuelleGroesse bauen
            new Rectangle((int)MathF.Round(Position.X), (int)MathF.Round(Position.Y), AktuelleGroesse, AktuelleGroesse),
            quellAusschnitt,
            Color.White,
            0f,
            Vector2.Zero,
            effekte,
            0f
        );
    }
}