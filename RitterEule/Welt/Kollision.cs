using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace RitterEule.World;

public static class Kollision
{
    // 56.) kompaktere Fuß-/Körper-Hitbox, damit die Eule an Gebäuden und in engen Gängen weniger hängen bleibt
    // Kollisionsbox an den Füßen kleiner als Eulensprite (35% der Breite und 22% der Höhe)
    private const float HitboxBreitenAnteil = 0.35f;
    private const float HitboxHoehenAnteil = 0.22f;
    
    // 57.) erzeugt für ein Tile mit gesetztem Collider-Flag ein Welt-Rechteck
    // bei Gebäuden wird nur der untere Sockelbereich blockiert, damit man optisch näher herankommt
    // Welt-Rechtecke für Tiles berechnen
    public static Rectangle ErstelleTileHitbox(int tileX, int tileY, int tileWeite, int tileHoehe, bool nurUntererSockel = false)
    {
        // Tile-Koordinaten in Welt-Pixel umrechnen (obere linke Pixelposition des Tiles in der Welt)
        int x = tileX * tileWeite;
        int y = tileY * tileHoehe;

        // 58.) volle Tiles oder nur unteren Sockel zurückgeben
        if (!nurUntererSockel) // blockiert das gesamte Tile (z.B. Wasser), wenn nurUntererSockel = true (z.B. Baum) wird nur untere Hälfte als Hindernis gesetzt
        {
            return new Rectangle(x, y, tileWeite, tileHoehe);
        }

        int sockelHoehe = Math.Max(1, tileHoehe / 2);
        int sockelY = y + (tileHoehe - sockelHoehe);
        return new Rectangle(x, sockelY, tileWeite, sockelHoehe);
    }

    // 59.) Hitbox der Figur ableiten
    // berechnet eine kompakte Fuß-/Körper-Hitbox zur Sprite-Position (oben links) und -größe
    // horizontal zentriert, vertikal im unteren Bereich ausgerichtet
    public static Rectangle ErstelleKoerperHitbox(Vector2 spritePosition, int spriteBreite, int spriteHoehe)
    {
        // Breite & Höhe aus Sprite-Größe berechnen (keine Rechtecke mit 0 Werten)
        int hitboxBreite = Math.Max(1, (int)MathF.Round(spriteBreite * HitboxBreitenAnteil));
        int hitboxHoehe = Math.Max(1, (int)MathF.Round(spriteHoehe * HitboxHoehenAnteil));

        // horizontale Zentrierung & vertikale Ausrichtung
        int offsetX = (spriteBreite - hitboxBreite) / 2;                                                                // rückt Box in Mitte des Sprites
        int offsetY = spriteHoehe - hitboxHoehe;                                                                        // Box an unteren Rand des Sprites setzen

        // in Weltkoordinaten umwandeln & Rechteck erzeugen
        int x = (int)MathF.Round(spritePosition.X + offsetX); // Rectangle arbeitet in MonoGame mit Ganzzahlen
        int y = (int)MathF.Round(spritePosition.Y + offsetY);

        return new Rectangle(x, y, hitboxBreite, hitboxHoehe);
    }
    
    // 60.) prüft ob ein Rechteck mit einem beliebigen Collider in der Liste überlappt
    public static bool PruefeUeberlappung(Rectangle hitbox, IReadOnlyList<Rectangle> kollider)
    {
        for (int i = 0; i < kollider.Count; i++)                                                                        // läuft durch alle Hitboxen
        {
            if (hitbox.Intersects(kollider[i]))                                                                         // prüft Überschneidung
            {
                return true;
            }
        }

        return false;
    }

    // 61.) Achsengertennte Bewegung & Grenzprüfung
    // verschiebt eine Position achsengetrennt (erst X, dann Y) anhand der kompakten Fuß-/Körper-Hitbox
    // verhindert Überlappungen mit Colliders sowie das Verlassen der Weltgrenzen
    public static Vector2 BewegeMitKollision(Vector2 aktuellePosition, Vector2 bewegungsDelta, int breite, int hoehe, IReadOnlyList<Rectangle> kollider, int weltBreite, int weltHoehe)
    {
        // aktuelle Hitbox & Weltgrenze ermitteln
        Rectangle aktuelleHitbox = ErstelleKoerperHitbox(aktuellePosition, breite, hoehe);

        int minHitboxX = 0;
        int maxHitboxX = Math.Max(0, weltBreite - aktuelleHitbox.Width);                                                // gültigen Bereich für Hitbox innerhalb weltBreite & weltHoehe bestimmen
        int minHitboxY = 0;
        int maxHitboxY = Math.Max(0, weltHoehe - aktuelleHitbox.Height);
        // im weiteren Verlauf stattdessen mit testHitboxX.Right <= weltBreite & testHitboxY.Bottom <= weltHoehe geprüft

        // 62.) X-Bewegung prüfen
        float zielX = aktuellePosition.X + bewegungsDelta.X;                                                            // horizontale Verschiebung, nur wenn Hitbox in Welt bleibt wird aktuellePosition.X übernommen, sonst X unverändert
        Rectangle testHitboxX = ErstelleKoerperHitbox(new Vector2(zielX, aktuellePosition.Y), breite, hoehe);

        bool innerhalbX = testHitboxX.X >= minHitboxX && testHitboxX.Right <= weltBreite;
        if (innerhalbX && !PruefeUeberlappung(testHitboxX, kollider))
        {
            aktuellePosition.X = zielX;
        }

        // 63.) Y-Bewegung prüfen (mit bereits aktualisierter X-Position)
        // nutzt neuen aktuellePosition.X-Wert und testet dann zielY auf Weltgrenzen
        float zielY = aktuellePosition.Y + bewegungsDelta.Y;
        Rectangle testHitboxY = ErstelleKoerperHitbox(new Vector2(aktuellePosition.X, zielY), breite, hoehe);

        bool innerhalbY = testHitboxY.Y >= minHitboxY && testHitboxY.Bottom <= weltHoehe;
        if (innerhalbY && !PruefeUeberlappung(testHitboxY, kollider))
        {
            aktuellePosition.Y = zielY;
        }
        
        // angepasste Position zurückgeben, erst X dann Y sinnvoll damit Figur nicht beim diagonalen Bewegungen gestecken bleibt
        return aktuellePosition;
    }
}