using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace RitterEule;
// 117.) keine Strings oder beliebige Zahlen 
// enum = feste Menge benannter ganzzahliger Konstanten: enum ItemTyp {Heiltrank, SackGold}, Heiltrank mit 0 und SackGold mit 1 nummeriert
public enum ItemTyp
{
    Heiltrank,
    SackGold
}

// 118.) festplatziertes Item in der Spielwelt
public class Item
{
    // Konstante für Standartrespawnzeit
    public const float StandardRespawnSekunden = 60f;

    // unveränderliche Eigenschaften
    public ItemTyp Typ { get; }                                                                                         // Art des Items
    public Vector2 Position { get; }                                                                                    // wo das Item liegt (Weltkooridnaten)
    public int Groesse { get; }                                                                                         // Größe des Sprites
    // Wert
    public int Wert { get; }                                                                                            // Wert z.B. 20 Gold
    public float RespawnDauer { get; }                                                                                  // Respawnzeit

    // Status
    public bool IstVerfuegbar => !IstAufgesammelt; // expression-bodied Property, Gegenteil von Aufgesammelt zurück geben
    public bool IstAufgesammelt { get; private set; } // wenn gerade eingesammelt wurde = true und auf Respawn warten, sonst false
    public float VerbleibendeRespawnZeit { get; private set; } // Countdown in Sekunden zum erneuten erscheinen

    // 119.) berechnete Hitbox
    // bei jedem Zugriff neu aus position & Größe (Runden auf ganzzahligen pixelwert, da als int gecastet wird)
    public Rectangle Hitbox => new((int)MathF.Round(Position.X), (int)MathF.Round(Position.Y), Groesse, Groesse);

    public Item(ItemTyp typ, Vector2 position, int wert, int groesse = 48, float respawnDauer = StandardRespawnSekunden)
    {
        Typ = typ;
        Position = position;
        Wert = Math.Max(1, wert);                                                                                       // verhindert 0
        Groesse = Math.Max(8, groesse);                                                                                 // verhindert winzige/negative Hitboxen
        RespawnDauer = Math.Max(1f, respawnDauer);                                                                      // verhindert winzige oder negative Respawnzeiten
    }

    // 120.) Logik fürs Aufsammeln & timer starten
    public void Aufsammeln()
    {
        // wenn IstAufgesammelt also bereits aufgesammelt true ist passiert bei weiterem Male nichts (kein doppelter Respawntimer)
        if (IstAufgesammelt)
        {
            return;
        }

        IstAufgesammelt = true;
        VerbleibendeRespawnZeit = RespawnDauer;
    }

    // 121.) Respawntimer runterzählen
    // wird pro Frame mit der verstrichenen Zeit seit letztem Update aufgerufen 
    public void Aktualisieren(float vergangeneZeit)
    {
        if (!IstAufgesammelt)                                                                                           // wenn nicht im Respawn sofort abbrechen
        {
            return;
        }

        VerbleibendeRespawnZeit -= vergangeneZeit;
        if (VerbleibendeRespawnZeit <= 0f)                                                                              // wenn RespawnZeit auf oder unter 0 wirds auf 0 geklemmt
        {
            VerbleibendeRespawnZeit = 0f;
            IstAufgesammelt = false;                                                                                    // IstAufgesammelt wieder false damit item verfügbar
        }
    }

    // 122.) Rendering wenn verfügbar und Textur vorhanden
    public void Zeichnen(SpriteBatch zeichenStapel, Texture2D? textur, Rectangle? quellAusschnitt = null)
    {
        // eingesammelte Items werden nicht angezeigt und bei null keine ArgumentNullException entstehen lassen
        if (!IstVerfuegbar || textur == null)
        {
            return;
        }

        zeichenStapel.Draw(
            textur,                                                                                                     // Sprite
            Hitbox,                                                                                                     // Zielrechteck in der Welt, Skalierung des Items
            quellAusschnitt, 
            Color.White
        );
    }
}