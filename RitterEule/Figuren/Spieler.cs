using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using RitterEule.World;

// 7.) Klasse Spieler liegt im Unterordner Figuren
namespace RitterEule.Figuren;

public class Spieler
{
    // 8.) Zustand & Grafik-Referenz
    // Vector2 aus Microsoft.Xna.Framework (struct Werttyp, fasst zwei Wertpaare x & y als Einheit zusammen)
    // in Position z.B. new Vector2(600, 350) > rechts / unten
    // in richtung z.B. rechts & unten gleichzeitig entsteht (1,1) & Vektorlänge 1 durch richtung.Normalize() > kein diagonaler Tempo-Vorteil
    public Vector2 Position;                                                                                            // speichert aktuelle Bildschirmkoordinate
    public float Geschwindigkeit = 250f;                                                                                // Bewegungstempo in Pixel pro Sekunde
    private Texture2D _textur;                                                                                          // geladene Grafik nur intern beim Zeichnen benötigt
    private Texture2D? _texturRunter;                                                                                     // optionales Sheet für Gehanimation nach unten (Frontalansicht)
    private Texture2D? _texturHoch;                                                                                       // optionales Sheet für Gehanimation nach oben (Rückansicht)
    // 20.) Feld für Blickrichtung anlegen
    private SpriteEffects _blickrichtung = SpriteEffects.None;                                                          // ungespiegelter Zustand ist None (Blick nach rechts)
    
    // 37.) Konstante für die Größe anlegen
    public const int BasisGroesse = 128;
    
    // 79.) Basis-Referenz für die standardmäßige Gehanimation (nullable, da erst in Laden() initialisiert)
    // Rückfall-Animation für horizontale Bewegung und als Referenz im Stand
    private Animationen? _gehAnimation;
    
    // 80.) richtungsabhängige Gehanimationen für alle vier Bewegungsrichtungen (Links/Rechts über Spiegelung, Runter, Hoch)
    // trennt den Zustand "welche Bewegungsrichtung ist aktiv" von der einzelnen Frame-Zeitsteuerung in Animationen
    private Animationen? _gehAnimationHorizontal;
    private Animationen? _gehAnimationRunter;
    private Animationen? _gehAnimationHoch;
    private Animationen? _aktiveGehAnimation;
    
    // 49.) Skalierung der Spielfigur (Grö0enanpassung je nach Situation möglich)
    public float Skalierung { get; set; } = 1f;
    
    // Aktuelle Größe in Pixeln (gerundet für saubere Rechtecke)
    public int AktuelleGroesse => (int)MathF.Round(BasisGroesse * Skalierung); 
    
    // 9.) Konstruktor
    // 50.) Skalierung an Konstruktor übergeben
    public Spieler(Vector2 startPosition, float skalierung = 1f)
    {
        Position = startPosition;                                                                                       // legt Startpunkt der Spieler-Instanz beim Erzeugen fest (noch vor geladener Grafik)
        Skalierung = skalierung;
    }

    // 10.) Ressourcen-Übergabe
    // entkoppelt Klasse Spieler vom ContentManager der Game-Klasse, KnightOwl lädt Sprite in loadContent() und reicht in diese Methode (leichter wiederverwendbar)
    public void Laden(Texture2D texturHorizontal, Texture2D? texturRunter = null, Texture2D? texturHoch = null, int gehFrames = 4, float frameDauer = 0.12f)
    {
        // 81.) Texturen speichern und für jede vorhandene Laufrichtung eine eigene Animationen-Instanz aufbauen
        // Fallback: fehlen texturRunter oder texturHoch, wird auf die horizontale Gehanimation zurückgegriffen, damit die Eule trotzdem animiert läuft
        _textur = texturHorizontal;
        _texturRunter = texturRunter;
        _texturHoch = texturHoch;

        _gehAnimationHorizontal = ErstelleAnimation(texturHorizontal, gehFrames, frameDauer);
        _gehAnimationRunter = texturRunter != null ? ErstelleAnimation(texturRunter, gehFrames, frameDauer) : _gehAnimationHorizontal;
        _gehAnimationHoch = texturHoch != null ? ErstelleAnimation(texturHoch, gehFrames, frameDauer) : _gehAnimationHorizontal;
        _gehAnimation = _gehAnimationHorizontal;

        _aktiveGehAnimation = _gehAnimationHorizontal;                                                                  // setzt horizontale Gehanimation als initialen Startzustand (Fallback/Standard)
    }
    
    // 82.) Hilfsmethode (private static, da kein Zugriff auf Instanzfelder nötig) zum Zerlegen eines horizontalen Spritesheets
    // berechnet aus Gesamtbreite / gehFrames die Einzelbild-Breite (mindestens 1 px gegen Division/0-Rechtecke) und erzeugt die Animationen-Instanz
    private static Animationen ErstelleAnimation(Texture2D textur, int gehFrames, float frameDauer)
    {
        int frames = Math.Max(1, gehFrames);
        int frameBreite = Math.Max(1, textur.Width / frames);
        int frameHoehe = textur.Height;
        return new Animationen(frameBreite, frameHoehe, frames, frameDauer);
    }

    // 11.) Eingabe & Bewegung: liest pro Update aktuellen Tastaturzustand
    // 38.) Signatur anpassen weltBreite & weltHoehe statt fensterBreite & fensterHoehe
    // 51.) Kollisionsliste hinzufügen
    public void Aktualisieren(float vergangeneZeit, int weltBreite, int weltHoehe, IReadOnlyList<Rectangle>? kollider = null)
    {
        KeyboardState tastatur = Keyboard.GetState();                                                                   // Zustand
        Vector2 richtung = Vector2.Zero;                                                                                // Richtungsvektor aus WASD & Pfeiltasten aufbauen

        if (tastatur.IsKeyDown(Keys.A) || tastatur.IsKeyDown(Keys.Left)) richtung.X -= 1;
        if (tastatur.IsKeyDown(Keys.D) || tastatur.IsKeyDown(Keys.Right)) richtung.X += 1;
        if (tastatur.IsKeyDown(Keys.W) || tastatur.IsKeyDown(Keys.Up)) richtung.Y -= 1;
        if (tastatur.IsKeyDown(Keys.S) || tastatur.IsKeyDown(Keys.Down)) richtung.Y += 1;

        // 52.) Bewegungsdelta für diesen Frame berechnen (statt Position direkt ohne Kollision zu ändern)
        Vector2 delta = Vector2.Zero;
        if (richtung != Vector2.Zero)
        {
            richtung.Normalize();                                                                                       // Vektorlänge = 1, verhindert schnelleres diagonales Laufen als gerades
            delta = richtung * Geschwindigkeit * vergangeneZeit;                                                        // verschiebt Spielfigur gleichmäßig unabhängig von Aktualisierungsraten
        }
        
        // 53.) Bewegung mit Kollisionsprüfung ausführen (falls Kollider vorhanden sind)
        if (kollider != null && kollider.Count > 0)
        {
            Position = Kollision.BewegeMitKollision(Position, delta, AktuelleGroesse, AktuelleGroesse, kollider, weltBreite, weltHoehe);
        }
        // 54.) Fallback ohne Kollisionsliste: nur auf Weltgrenzen begrenzen
        else
        {
            Position += delta;
            // 18.) Begrenzung am Fensterrand
            // int figurBreite = 128;                                                                                   // an Spielfigurgröße orientieren
            // int figurHoehe = 128;

            // 39.) Bregrenzung auf gesamte Map statt Fensterrahmen
            // float maxX = Math.Max(0, fensterBreite - figurBreite);                                                   // maximale X-Position (nie kleiner als 0, falls Fenster schmaler als Figur ist) 
            // float maxY = Math.Max(0, fensterHoehe - figurHoehe);
            float maxX = Math.Max(0, weltBreite - AktuelleGroesse); // AktuelleGroesse zwecks Skalierung 
            float maxY = Math.Max(0, weltHoehe - AktuelleGroesse);

            Position.X = MathHelper.Clamp(Position.X, 0f, maxX); // deckelt X & Y Koordinate der Position (z.B. 1280 - 128 = 1152)
            Position.Y = MathHelper.Clamp(Position.Y, 0f, maxY);
        }

        // 21.) Blickrichtung aktualisieren
        if (richtung.X < 0)                                                                                             // Figur bewegt sich nach links
        {
            _blickrichtung = SpriteEffects.FlipHorizontally;                                                            // horizontal spiegeln
        }
        else if (richtung.X > 0)                                                                                        // Figur bewegt sich nach rechts
        {
            _blickrichtung = SpriteEffects.None;                                                                        // ungespiegelt (Blick nach rechts)
        }
        
        // 83.) Bewegungszustand prüfen & aktive Gehanimation nach Laufrichtung umschalten
        // Schwellwert > 0.01f vermeidet Float-Ungenauigkeiten; bei diagonalem Lauf hat die Seitenansicht (bewegtHorizontal) Vorrang
        // bleibt die Eule stehen (bewegtSich == false), behält _aktiveGehAnimation die letzte Blickrichtung bei, während alle Animationen auf Frame 0 zurückgesetzt werden
        bool bewegtHorizontal = MathF.Abs(richtung.X) > 0.01f;
        bool bewegtVertikal = MathF.Abs(richtung.Y) > 0.01f;
        bool bewegtSich = bewegtHorizontal || bewegtVertikal;

        if (bewegtHorizontal)
        {
            _aktiveGehAnimation = _gehAnimationHorizontal;
        }
        else if (richtung.Y > 0.01f)
        {
            _aktiveGehAnimation = _gehAnimationRunter;
        }
        else if (richtung.Y < -0.01f)
        {
            _aktiveGehAnimation = _gehAnimationHoch;
        }

        _gehAnimationHorizontal?.Aktualisieren(vergangeneZeit, bewegtSich && _aktiveGehAnimation == _gehAnimationHorizontal);
        _gehAnimationRunter?.Aktualisieren(vergangeneZeit, bewegtSich && _aktiveGehAnimation == _gehAnimationRunter);
        _gehAnimationHoch?.Aktualisieren(vergangeneZeit, bewegtSich && _aktiveGehAnimation == _gehAnimationHoch);
    }

    // 12.) Darstellung: zeichnet Sprite an aktueller Position
    public void Zeichnen(SpriteBatch zeichenStapel)
    {
        Texture2D? aktuelleTextur = _textur;
        if (_aktiveGehAnimation == _gehAnimationRunter && _texturRunter != null)
            aktuelleTextur = _texturRunter;
        else if (_aktiveGehAnimation == _gehAnimationHoch && _texturHoch != null)
            aktuelleTextur = _texturHoch;

        if (aktuelleTextur != null)                                                                                     // verhindert Abstürze falls Zeichnen vor Texturübergabe aufgerufen wird
        {
            Rectangle? quellAusschnitt = _aktiveGehAnimation?.AktuellerAusschnitt;                                      // passenden Frame aus der aktiven Geh-Animation wählen
            SpriteEffects effekte = _aktiveGehAnimation == _gehAnimationHorizontal ? _blickrichtung : SpriteEffects.None; // nur horizontal spiegeln, bei Hoch/Runter Fußwechsel unverändert lassen
            
            // 40.) int groesse = 128 durch Konstante ersetzen
            // int groesse = 128;
            zeichenStapel.Draw(
                aktuelleTextur,
                new Rectangle((int)Position.X, (int)Position.Y, AktuelleGroesse, AktuelleGroesse),           // Skalierungsanpassung
                quellAusschnitt,                                                                                        // null = gesamtes Sprite zeichnen (kein Ausschnitt)
                Color.White,
                0f,                                                                                              // rotation = 0 Radiant (keine Drehung), Monogame Drehung im Bogenmaß nicht Grad
                Vector2.Zero,                                                                                           // origin = (0, 0) oben links, Drehpunkt in der Textur (obere linke Ecke (0,0)
                effekte,
                0f                                                                                             // layerDepth = 0
            );
        }
    }
}