// Arbeitsschritte: Imports → Spielklasse & Felder → Konstruktor → Inhalt laden → Logik aktualisieren → Bild zeichnen
// 1.) Basistypen (Game, Color, GraphicsDeviceManager, SpriteBatch, Keyboard, Keys) verfügbar machen
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;                                                                                    // für Tastatureingaben
// 13.) Spielfigur einbinden
using RitterEule.Figuren;
// 14.) World einbinden
using RitterEule.World;

using System;
using System.Collections.Generic;

// Projekt-Namensraum
namespace RitterEule;

// 2.) Spiel-Klasse von Game ableiten (zentraler Spielcontroller)
// Klasse aus dem Xna.Framework, Grundgerüst von MonoGame
// steuert Lebenszyklus: Initialize > LoadContent > Update > Draw > UnloadContent
// betreibt im Hintergrund die Hauptschleife (GameLoop) und Lebenszyklus
// Felder für Grafik und Spritestapel anlegen
public class KnightOwl : Game
{
    private const int VordergrundStartIndex = 12;

    // Referenzen zu Grafik-/Fenster-Manager & 2D-Batch-Renderer
    private GraphicsDeviceManager _grafik;                                                                              // Grafik & Fensterkonfiguration (Auflösung & Bildmodus), verbindet Game mit GraphicsDevice
    private SpriteBatch _zeichenStapel;                                                                                 // Renderer für 2D-Grafiken, sammelt Draw-Aufrufe zwischen Begin() & End() anstatt jedes Bild einzeln zu zeichnen

    // Welt- und Tileset-Felder
    private Map _map;
    private Texture2D _tileset;
    private int _tilesetColumns;

    // 14.) Referenz auf Spielfigur (diese hält Position, Bewegung, Grafik)
    private Spieler _spieler;

    // 41.) neues Feld für Kamera
    private Kamera _kamera;

    // 45.) als Klassenfelder anlegen (hatte vorher lokale Variablen in den Methoden = unnötig, da sich die Welt nicht ändert)
    private int _weltBreite;
    private int _weltHoehe;
    
    // 3.) Konstruktor beim Erzeugen der Instanz "new KnightOwl()"
    // noch bevor eigentliches Spiel startet für Fenster-/Puffergröße, Content-Verzeichnis, Mauszeiger und Update-Timing
    public KnightOwl()
    {
        _grafik = new GraphicsDeviceManager(this);                                                                 // Grafikmanager verknüpft mit Game-Instanz
        // Fenstergröße
        _grafik.PreferredBackBufferWidth = 1280;
        _grafik.PreferredBackBufferHeight = 720;
        _grafik.ApplyChanges();                                                                                         // Änderungen am Fenster übernehmen

        Content.RootDirectory = "Content";                                                                              // Ordner für Texturen Sounds, Schriften
        IsMouseVisible = true;
        IsFixedTimeStep = true;                                                                                         // Timing, standardmäßig 60 Updates/Sek

        // 15.) Spieler-Instanz mit fester Startposition
        // 51.) bei Erzeugung Größe skalieren (um die Hälfte)
        _spieler = new Spieler(new Vector2(680, 350), skalierung: 0.75f);
    }

    // 4.) Ressourcen-Initialisierung
    // einmaliges Aufrufen nach Start & Initialize()
    // hier später Texturen (Zeichenstapel), Sounds & Schrift laden
    protected override void LoadContent()
    {
        _zeichenStapel = new SpriteBatch(GraphicsDevice);                                                               // mit aktiven Graphicsdevice initialisieren

        // TMX-Map laden und Tileset-Spaltenzahl berechnen
        _map = TmxLoader.Load("Welt/map.tmx");
        _tileset = Content.Load<Texture2D>("Sprites/spritesheet");
        _tilesetColumns = Math.Max(1, _tileset.Width / _map.TileWeite);
        
        // 42.) tatsächliche Pixelgröße der Tilemap für Kamerainstanz
        // _map kennt nur Rastermaß (Anzahl Tiles & Pixelgröße eines Tiles)
        _weltBreite = _map.WeiteInTiles * _map.TileWeite;                                                               // gesamte horizontale Ausdehnung
        _weltHoehe = _map.HoeheInTiles * _map.TileHoehe;                                                                // gesamte vertikale Ausdehnung

        // 43.) Kamera-Instanz erzeugen (Konstruktor der Kameraklasse aufrufen)
        // verbindet größe sichtbares Fenster mit Größe der gesamten Map
        // Kamera weiß nun welchen Ausschnitt sie zeigt und bis wohin sie maximal gehen kann
        _kamera = new Kamera(_grafik.PreferredBackBufferWidth, _grafik.PreferredBackBufferHeight, _weltBreite, _weltHoehe);
        
        // 44.) Startposition der Kamera direkt auf die Mitte der Eule setzen
        // Skalierung beachten
        Vector2 eulenMitteStart = _spieler.Position + new Vector2(_spieler.AktuelleGroesse / 2f, _spieler.AktuelleGroesse / 2f);        
        _kamera.ZentrierenAuf(eulenMitteStart);

        // Spielfigur-Sprite einmalig laden und der Spielerklasse übergeben mit Animationen erweitert
        Texture2D eulenGehHorizontal = Content.Load<Texture2D>("Sprites/ritterEule_walk");
        Texture2D eulenGehRunter = Content.Load<Texture2D>("Sprites/ritterEule_walk_down");
        Texture2D eulenGehHoch = Content.Load<Texture2D>("Sprites/ritterEule_walk_up");

        _spieler.Laden(eulenGehHorizontal, eulenGehRunter, eulenGehHoch, gehFrames: 4, frameDauer: 0.12f);
    }

    // 5.) Spiellogik-Schleife fortlaufend pro Tick
    // läuft fortlaufend für die Spiellogik (Bewegung, Eingaben, Kollisonen, Timer)
    protected override void Update(GameTime gameTime)
    {
        // Bewegung, Timer & Simulation unabhängig von Schwankungen
        float vergangeneZeit = (float)gameTime.ElapsedGameTime.TotalSeconds;                                            // wandelt vergangene Zeit seit letztem Update in Sekunden um (Bewegungen framrate-unabhängig)
        
        // 19.) Fenstergröße übergeben
        // _spieler.Aktualisieren(vergangeneZeit, _grafik.PreferredBackBufferWidth, _grafik.PreferredBackBufferHeight);
        // 46.) Anpassung zwecks Kamerafunktion
        // 55.) Kollisionsliste der Map übergeben, damit Bewegung & Gehanimation Hindernisse (z. B. Klippen, Gebäude) respektieren statt hindurchzulaufen
        _spieler.Aktualisieren(vergangeneZeit, _weltBreite, _weltHoehe, _map.Colliders);
        
        // 47.) Mittelpunkt der Eule in Weltkoordinaten berechnen & Kamera auf den Punkt ausrichten
        // _spieler.Position ist ein Vector2 (obere linke ecke der Eule)
        // Kantenlänge durch 2 teilen, daraus entsteht new Vector2 der addiert die eulenMitte ergibt
        // 128x128 = Mitte jeweils halbe Länge nach rechts und unten
        // Skalierung beachten
        Vector2 eulenMitte = _spieler.Position + new Vector2(_spieler.AktuelleGroesse / 2f, _spieler.AktuelleGroesse / 2f);   
        _kamera.ZentrierenAuf(eulenMitte);                                                                              // Kamera auf Mittelpunkt ausrichten
        
        // Eingaben prüfen & Spielzustand aktualisieren (ausführen der Basis-Logik der Gameklasse)
        base.Update(gameTime);
    }

    // 6.) Render-Schleife & Abbruchbedingung fortlaufend für jeden Frame
    protected override void Draw(GameTime gameTime)
    {
        // Schließen des Fensters mit Escape-Taste, Exit-Methode aus Framework.Game
        if (Keyboard.GetState().IsKeyDown(Keys.Escape))
            Exit();

        GraphicsDevice.Clear(Color.CornflowerBlue);                                                                  // füllt Bildschirm vor Zeichnen mit einheitlicher Farbe (Kornblumenblau), damit keine alten Framereste da sind (leert diesen)

        // Zeichenstapel für Sprites
        // führt alle _spriteBatch.Draw()-Aufrufe aus und schickt gesamten Batch an Grafikkarte
        // _zeichenStapel.Begin();
        // 48.) Kameraverschiebung beim Zeichenstapel beachten
        _zeichenStapel.Begin(transformMatrix: _kamera.TransformationsMatrix);
        _map.DrawBereich(_zeichenStapel, _tileset, _tilesetColumns, 0, VordergrundStartIndex);
        // 17.) Spielfigur in den Zeichenstapel einreihen
        _spieler.Zeichnen(_zeichenStapel);
        _map.DrawBereich(_zeichenStapel, _tileset, _tilesetColumns, VordergrundStartIndex, _map.Ebenen.Count);
        _zeichenStapel.End();

        base.Draw(gameTime);                                                                                            // ruft Draw-Methode auf
    }
}