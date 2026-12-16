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
    private const int VordergrundStartIndex = 14; // Trennlinie hinter & vor spieler, zeichnet erst die Ebenen 0-11 dann 12, alles ab Lyyer 12 liegt dann vor dem Spieler

    // Referenzen zu Grafik-/Fenster-Manager & 2D-Batch-Renderer
    private GraphicsDeviceManager _grafik;                                                                              // Grafik & Fensterkonfiguration (Auflösung & Bildmodus), verbindet Game mit GraphicsDevice
    private SpriteBatch _zeichenStapel;                                                                                 // Renderer für 2D-Grafiken, sammelt Draw-Aufrufe zwischen Begin() & End() anstatt jedes Bild einzeln zu zeichnen

    // Welt- und Tileset-Felder
    private Map _map;
    // Klasse für 2D pixel in Monogame
    private Texture2D _tileset;
    private int _tilesetColumns;

    // Referenz auf Spielfigur (diese hält Position, Bewegung, Grafik)
    private Spieler _spieler;
    
    // 95.) Referenz auf das böse Schaf (abgeleitet von Figur : NPC)
    private BoeseSchaf _boeseSchaf;

    // 41.) neues Feld für Kamera
    private Kamera _kamera;

    // 45.) als Klassenfelder anlegen (hatte vorher lokale Variablen in den Methoden = unnötig, da sich die Welt nicht ändert)
    private int _weltBreite;
    private int _weltHoehe;
    
    // 112.) Hudanzeige (? = nullable, lässt auch null zuweisen, bsp. nur int geht nicht)
    private Texture2D? _hudPixel;
    
    // 139.) Verwaltungsstruktur & Grafiken für Gegenstände (Platz für LoadContent() zum Sprite laden, Update() prüft & Draw() zeichnet
    private readonly List<Item> _items = new();                                                                         // sammelt alle Items in der Spielwelt
    private Texture2D? _heiltrankTextur;                                                                                // Sprite für Heiltrank
    private Texture2D? _sackGoldTextur;
    
    // 140.) Zustand & Grafik für den Sieg
    private bool _spielGewonnen; // zum Start false ob Bedingung bereits erfüllt ist, wenn _boesesSchaf.istLebendig = false ist erfüllt, Update() hält Spiellogik an und Draw() gewonnen-Sprite
    private Texture2D? _siegTextur;
    
    // 155.) Felder für GameOver nach dem nun Schaf Aggressiv ist
    private bool _spielVerloren;
    private Texture2D? _gameOverTextur;
    
    // 166.) Feld für die Spritefont anlegen (.spritefont-Datei in Content.mgcb)
    private SpriteFont? _hudSchrift;
    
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
        IsFixedTimeStep = true;                                                                                         // Timing, standardmäßig 60 Updates/Sek (aktiviert FiexedTimeStep-Modus - ausgeführt in game.Tick() geprüft und in Update() mit ElapsedTime genutzt)

        // 15.) Spieler-Instanz mit fester Startposition
        // bei Erzeugung Größe skalieren (um die Hälfte)
        _spieler = new Spieler(new Vector2(300, 700), skalierung: 0.75f, maxLebenspunkte: 100, startGold: 10, startLebenspunkte: 50);
        
        // 96.) Böses Schaf mit Startposition, Patrouillenstrecke & Skalierung anlegen
        _boeseSchaf = new BoeseSchaf(name: "Grollbock", startPosition: new Vector2(600, 600), patrouilleDistanz: 180f, geschwindigkeit: 75f, skalierung: 0.75f, hoehenFaktor: 1.85f);
    }

    // 4.) Ressourcen-Initialisierung
    // einmaliges Aufrufen nach Start & Initialize()
    // hier später Texturen (Zeichenstapel), Sounds & Schrift laden
    protected override void LoadContent()
    {
        // 167.) Spritefont laden
        _hudSchrift = Content.Load<SpriteFont>("Fonts/HudSchrift");
        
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
        
        // 137.) lädt Spritesheet zur Angriffsanimation
        Texture2D eulenAngriff = Content.Load<Texture2D>("Sprites/ritterEule_attack");
        Texture2D eulenAngriffHorizontal = Content.Load<Texture2D>("Sprites/ritterEule_attack_horizontal");
        
        _spieler.Laden(eulenGehHorizontal, eulenGehRunter, eulenGehHoch, gehFrames: 4, frameDauer: 0.12f, texturAngriff: eulenAngriff, angriffFrames: 5, angriffFrameDauer: 0.08f, texturAngriffHorizontal: eulenAngriffHorizontal, angriffHorizontalFrames: 5, angriffHorizontalFrameDauer: 0.08f);
        
        // 97.) Sprite für das böse Schaf laden (Pfad & Frameanzahl an Spritesheet)
        Texture2D schafTextur = Content.Load<Texture2D>("Sprites/boeses_schaf");
        // 166.) Sprite für Angriffsanimation vom Schaf laden
        Texture2D schafAngriffTextur = Content.Load<Texture2D>("Sprites/boeses_schaf_angriff");
        _boeseSchaf.Laden(schafTextur, gehFrames: 4, frameDauer: 0.14f, texturAngriff: schafAngriffTextur, angriffFrames: 4, angriffFrameDauer: 0.10f);
        
        // 113.) neue Textur für Lebensanzeige anlegen (1x1 Workaround für einfarbige Rechtecke, einzelnes Pixel später mit Draw() skalieren)
        _hudPixel = new Texture2D(GraphicsDevice, 1, 1);
        _hudPixel.SetData(new[] { Color.White });
        
        // 122.) Grafiken für aufsammelbare Gegenstände aus dem Content-Ordner laden
        _heiltrankTextur = Content.Load<Texture2D>("Sprites/heiltrank");
        _sackGoldTextur  = Content.Load<Texture2D>("Sprites/sack_gold");
        
        _items.Clear(); // alle Items in der Liste _items löschen
        // Item vom Typ Heiltrank erzeugen, an gegebener Position, heilt 40, Sprite Größe 44 und Respawnzeit 30 sec, dann der _item Liste hinzufügen
        _items.Add(new Item(typ: ItemTyp.Heiltrank, position: new Vector2(800f, 420f), wert: 40, groesse: 44, respawnDauer: 30f));

        // Goldsack erzeugen
        _items.Add(new Item(typ: ItemTyp.SackGold, position: new Vector2(500f, 800f), wert: 20, groesse: 44, respawnDauer: 30f));
        
        // 141.) lädt Sprite zum Siegesbanner
        _siegTextur = Content.Load<Texture2D>("Sprites/gewonnen");
        
        // 156.) Banner für Gameover laden
        _gameOverTextur = Content.Load<Texture2D>("Sprites/game_over");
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
        
        // 98.) Patrouillenbewegung, Kollision & Animation des bösen Schafs aktualisieren
        _boeseSchaf.Aktualisieren(vergangeneZeit, _weltBreite, _weltHoehe, _map.Colliders);
        
        // 138.) in jedem update()-Durchlauf prüfen ob Angriff das Schaf trifft und Schaden 1x pro Angriff anwenden
        if (_spieler.KannSchadenVerursachen && _boeseSchaf.IstLebendig)                                                 // nur wahr wenn Spieler angreift (GreiftAn = true), Animation läuft (_angriffAnimation is true), noch kein Schaden verurursacht wurdde (!_schadenInDisemAngriffVerursacht) & Schaf lebt
        {
            // Hitboxen ermitteln
            // Rectangle angriffBox = _spieler.HoleAngriffsHitbox();                                                    // Trefferbereich von Eule abhängig zur Blickrichtung
            // Rectangle schafBox = new((int)MathF.Round(_boeseSchaf.Position.X), (int)MathF.Round(_boeseSchaf.Position.Y), _boeseSchaf.ZielBreite, _boeseSchaf.ZielHoehe); // Hitbox vom Schaf aus gerundeter Position, zielBreite & zielHoehe
            Rectangle angriffBox = _spieler.HoleAngriffsHitbox();                                                       // Hitboxen anpassen (enger) damit nicht zu früh getroffen wird
            
            // Kollision & Schaden
            if (angriffBox.Intersects(_boeseSchaf.Hitbox))                                                                        // prüft ob sich beide Rechtecke überschneiden
            {
                _boeseSchaf.SchadenNehmen(_spieler.AngriffsSchaden);                                                    // zieht Schaf 20 Leben ab und startet kurzes Aufblinken
                _spieler.MarkiereSchadenVerursacht();                                                                   // sperrt weiteren Schaden für den selben Angriff, damit ein Schlag nicht über mehrere Frames Schaden macht
            }
        }
        
        // 157.) nach Angriff des Spielers auf Schaf (beide müssen lebendig sein)
        if (_boeseSchaf.IstLebendig && _spieler.IstLebendig)
        {
            // ruft Methode für den Angriff aus BoeseSchaf auf (samt Cooldown, Hitbox, SchadenNehmen und TrefferBlitz)
            _boeseSchaf.VersucheSpielerAnzugreifen(_spieler, vergangeneZeit);
        }
        
        // 158.) Zustand für Sieg/Niederlage prüfen (spielende steuern)
        if (!_spielGewonnen && !_spielVerloren && !_boeseSchaf.IstLebendig)                                             // Siegbedingung: Spiel weder gewonnen noch verloren, Schaf ist tot
        {
            _spielGewonnen = true; 
        }
        else if (!_spielGewonnen && !_spielVerloren && !_spieler.IstLebendig)                                           // Niederlagebedingung: Spiel noch nicht gewonnen/verloren, Spieler ist tot (da else if hätte bei Unentschieden die Siegbedinung vorrang)
        {
            _spielVerloren = true;
        }

        if (_spielGewonnen || _spielVerloren)                                                                           // sobald eine Bedingung von oben eintrifft wird interne Monogame-Basislogik ausgeführt und mit return vorzeitig verlassen (Spiel friert ein)
        {
            base.Update(gameTime);
            return;
        }
        
        // 47.) Mittelpunkt der Eule in Weltkoordinaten berechnen & Kamera auf den Punkt ausrichten
        // _spieler.Position ist ein Vector2 (obere linke ecke der Eule)
        // Kantenlänge durch 2 teilen, daraus entsteht new Vector2 der addiert die eulenMitte ergibt
        // 128x128 = Mitte jeweils halbe Länge nach rechts und unten
        // Skalierung beachten
        Vector2 eulenMitte = _spieler.Position + new Vector2(_spieler.AktuelleGroesse / 2f, _spieler.AktuelleGroesse / 2f);   
        _kamera.ZentrierenAuf(eulenMitte);                                                                              // Kamera auf Mittelpunkt ausrichten
        
        // 123.) in jedem Frame prüfen ob ein item berührt wird & dessen Effekt auslösen
        if (_spieler != null)                                                                                           // Sicherheitsprüfung ob ein Spieler existiert
        {
            Rectangle spielerBox = _spieler.SammelHitbox;                                                               // die Hitbox fürs aufsammeln des Spielers holen

            foreach (Item item in _items)                                                                               // jedes item in der Liste durchgehen & Zustand aktualisieren
            {
                item.Aktualisieren(vergangeneZeit);                                                                     // zählt Respawntimer runter wenn gerade aufgesammelt

                // Kollisionsabfrage zwischen Item & Spieler, .Intersects prüft überschneidung von Rechtecken, wenn item verfügbar
                if (item.IstVerfuegbar && spielerBox.Intersects(item.Hitbox)) // Bedingungen müssen true sein: aLeft < bRight, aRight > bLeft, aTop < bBottom. aBottom > bTop
                {
                    // switch-case für Heiltrank & Goldsack
                    switch (item.Typ)
                    {
                        case ItemTyp.Heiltrank:
                            if (_spieler.Heilen(item.Wert))                                                             // Spieler um Itemwert heilen
                            {
                                item.Aufsammeln();                                                                      // nur dann aufgesammelt/verschwunden wenn Heilen true zurück gibt
                            }
                            break;

                        case ItemTyp.SackGold:
                            _spieler.GoldHinzufuegen(item.Wert);
                            item.Aufsammeln();
                            break;
                    }
                }
            }
        }
        
        // 142.) friert restliches Spiel ein, wenn gewonnen wurde
        // Spieler & Schaf werden nicht mehr aktualisiert, keine Item Updates und Kollisionschecks mehr
        if (!_spielGewonnen && !_boeseSchaf.IstLebendig)                                                                // wenn Schaf nicht mehr lebt und _spielgewonnen noch false wird auf true gestellt
        {
            _spielGewonnen = true;
        }

        if (_spielGewonnen)                                                                                             // wenn true dann nur noch base.Update(gameTime) aufrufen, Update() wird per return abgebrochen 
        {
            base.Update(gameTime);
            return;
        }
        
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
        
        // bestimmten Bereich der Map zeichnen
        _map.DrawBereich(_zeichenStapel, _tileset, _tilesetColumns, 0, VordergrundStartIndex);       // SpriteBatch, Textute2D (alle einzelnen Kacheln als Raster), Anzahl Kacheln nebeneinander im Tileset (wichtig um richtigen Ausschnitt zu berechnen), legt fest das einige Objekte in Vordergrund gezeichnet werden 
        
        // 124.) alle verfügbaren Items in Draw() zeichnen
        foreach (Item item in _items)
        {
            if (!item.IstVerfuegbar)                                                                                    // wenn Item eingesammelt bzw. auf Respawn warten Rest der Schleife überspringen (nichts wird gezeichnet)
                continue;

            if (item.Typ == ItemTyp.Heiltrank)  
            {
                // Platzhalter: Kasten hellgrün, sobald Sprite geladen Color.White damit Originalfarben des Sprites unverfälscht
                // wenn Content.Load<Texture2D>() fehlschlägt Absturz vermeiden, da sonst null-Referenz oder leeres Feld
                _zeichenStapel.Draw(_heiltrankTextur, item.Hitbox, _heiltrankTextur == _hudPixel ? Color.LimeGreen : Color.White); 
            }
            else if (item.Typ == ItemTyp.SackGold)
            {
                _zeichenStapel.Draw(_sackGoldTextur, item.Hitbox, _sackGoldTextur == _hudPixel ? Color.Gold : Color.White);
            }
        }
        // 99.) Figuren in den Zeichenstapel einreihen (vor den Vordergrund-Layern)
        _boeseSchaf.Zeichnen(_zeichenStapel);
        // 17.) Spielfigur in den Zeichenstapel einreihen
        _spieler.Zeichnen(_zeichenStapel);
        _map.DrawBereich(_zeichenStapel, _tileset, _tilesetColumns, VordergrundStartIndex, _map.Ebenen.Count);
        _zeichenStapel.End();

        // 115.) ruft Methode auf (Position, Zeichnen, Füllung)
        ZeichneStatusHudObenLinks();
        
        // 143.) Siegesbanner zeichnen wenn Spieler gewonnen hat
        if (_spielGewonnen && _siegTextur != null)                                                                      // wenn noch nicht gewonnen und Textur noch nicht geladen ist beginnt der Spritebatch (kein unnötiges Zeichnen im Normalbetrieb)
        {
            // eigener SpriteBatch damit es bewusst am Bildschirm und nicht an der Kamera klebt
            _zeichenStapel.Begin();

            // 70 % der Fensterbreite/-höhe, Seitenverhältnis beibehalten
            float maxBreite = _grafik.PreferredBackBufferWidth * 0.70f;
            float maxHoehe = _grafik.PreferredBackBufferHeight * 0.70f;
            float skalierung = Math.Min(maxBreite / _siegTextur.Width, maxHoehe / _siegTextur.Height);                  // kleineren Skalierungsfaktor, Bild vergrößern aber nicht verzerren

            // Pixelgenaue Zielmaße, skalierte Maße auf int runden und mindestens 1 Pixel damit nicht ungültig
            int breite = Math.Max(1, (int)MathF.Round(_siegTextur.Width * skalierung));
            int hoehe = Math.Max(1, (int)MathF.Round(_siegTextur.Height * skalierung));

            // Zentrierung in Bildschirmmitte, halbe Bannergröße von halber Fenstergröße abziehen
            int x = (_grafik.PreferredBackBufferWidth - breite) / 2;
            int y = (_grafik.PreferredBackBufferHeight - hoehe) / 2;

            // leicht abgedunkelter Hintergrund für besseren Kontrast
            if (_hudPixel != null)
            {
                // 1x1 weiße Textur als Vollbildrechteck nutzen
                _zeichenStapel.Draw(_hudPixel, new Rectangle(0, 0, _grafik.PreferredBackBufferWidth, _grafik.PreferredBackBufferHeight), Color.Black * 0.45f);
            }
            // zeichnet Grafik
            _zeichenStapel.Draw(_siegTextur, new Rectangle(x, y, breite, hoehe), Color.White);

            _zeichenStapel.End();
        }
        
        // 159.) Gameover-Banner wenn spieler verloren hat
        if (_spielVerloren && _gameOverTextur != null)
        {
            _zeichenStapel.Begin();

            float maxBreite = _grafik.PreferredBackBufferWidth * 0.70f;
            float maxHoehe = _grafik.PreferredBackBufferHeight * 0.70f;
            float skalierung = Math.Min(maxBreite / _gameOverTextur.Width, maxHoehe / _gameOverTextur.Height);

            int breite = Math.Max(1, (int)MathF.Round(_gameOverTextur.Width * skalierung));
            int hoehe = Math.Max(1, (int)MathF.Round(_gameOverTextur.Height * skalierung));

            int x = (_grafik.PreferredBackBufferWidth - breite) / 2;
            int y = (_grafik.PreferredBackBufferHeight - hoehe) / 2;

            if (_hudPixel != null)
            {
                _zeichenStapel.Draw(_hudPixel, new Rectangle(0, 0, _grafik.PreferredBackBufferWidth, _grafik.PreferredBackBufferHeight), Color.Black * 0.55f);
            }

            _zeichenStapel.Draw(_gameOverTextur, new Rectangle(x, y, breite, hoehe), Color.White);

            _zeichenStapel.End();
        }
        
        base.Draw(gameTime);                                                                                            // ruft Draw-Methode auf
    }
    
    // 114.) Lebensbalken + Goldanzeige, halbtransparent & Münz-Symbol mit Zähler
    private void ZeichneStatusHudObenLinks()
    {
        // kann HUD nur zeichnen wenn 1x1 Pixel-Textur und Spielerinstanz existieren
        // verhindert NullReferenceException wenn Draw vor Ressourcen/Figuren geladen wird
        if (_hudPixel == null || _spieler == null)
            return;

        // Konstanten für den Abstand zum Bildschirmrand und die Größe der Anzeige
        // für Anpassungen des Abstandes und Kastengröße an zentraler Stelle
        const int randX = 16;
        const int randY = 16;
        const int panelBreite = 230;
        const int panelHoehe = 64;

        // 116.) eigenständiger SpriteBatch ohne transformMatrix (im Bildschirmkoordinatensystem, nicht im Weltkoordinatensystem)
        // feste Position trotz Kamerabewegung
        _zeichenStapel.Begin();

        // a. halbtransparenter Hintergrund oben links
        _zeichenStapel.Draw(_hudPixel, new Rectangle(randX, randY, panelBreite, panelHoehe), Color.Black * 0.65f);

        // b. Lebenspunkte-Balken (HP)
        // lokale Variablen für Rahmen innerhalb des Kastens
        int balkenX = randX + 12;                                                                                       // Innenabstand oben & unten
        int balkenY = randY + 12;
        int balkenBreite = 206;                                                                                         // Breite passt mit 2 x 12 Abstand in den Kasten
        int balkenHoehe = 16;

        // MathHelper.Clamp (Wert muss innehralb Bereich liegen, wenn größer oder kleiner wird der max/min returned): Anteil auf 0.0. - 1.0 Bereich begrenzen & Zielbreite auf ganze Pixel runden
        // prozentualer Füllstand in Pixelbreite für roten Lebensbalken (Schutz vor Divisonsproblemen)
        float hpAnteil = MathHelper.Clamp((float)_spieler.Lebenspunkte / _spieler.MaxLebenspunkte, 0f, 1f);     // (float)-cast erzwingt Gleitkommazahldivision (sonst 50 / 100 immer 0 als int)
        int fuellBreite = (int)MathF.Round(balkenBreite * hpAnteil);

        // zuerst Hintergrundbalken in voller balkenBreite zeichnen (maximale Lebensleiste dunkelrot)
        _zeichenStapel.Draw(_hudPixel, new Rectangle(balkenX, balkenY, balkenBreite, balkenHoehe), new Color(60, 20, 20));
        // wenn größer 0 dann roten Balken drüber legen (aktuelles Leben Karmesinrot, bei 0 ausgeblendet)
        if (fuellBreite > 0)
        {
            _zeichenStapel.Draw(_hudPixel, new Rectangle(balkenX, balkenY, fuellBreite, balkenHoehe), Color.Crimson);
        }

        // c. Gold-Anzeige (Münze + Gold-Balken)
        // zweite goldene Zeile im Kasten unterhalb des ersten Balkens (16 + 36 = 52 Pixel von oben)
        int goldY = randY + 36;
        // _zeichenStapel.Draw(_hudPixel, new Rectangle(balkenX, goldY, 14, 14), Color.Gold);                           // Münzanzeige war hässlich

        // 168.) Variablen für die Goldanzeige um Wert für Font ergänzt
        int goldHoehe = 20;
        
        // pro 10 Gold ein kleines goldenes Segment (max. 18 Segmente sichtbar, damit nicht aus 230 Pixel Kasten raus geht)
        const int goldProSegment = 10;                                                       
        const int maxSegmente = 18;
        const int maxGoldAnzeige = goldProSegment * maxSegmente; // 180 als Referenzbalken
        
        _zeichenStapel.Draw(_hudPixel, new Rectangle(balkenX, goldY, balkenBreite, goldHoehe), new Color(55, 45, 15));
        
        // berechnet wieviele Gold-Segmene gezeichnet werden sollen, beide int also Ganzzahldivision (0-9 = 0, 10-9 = 1), Math.Clamp Anzahl Segmente nie unter 0, intGoldSegmente speichert Anzahl für zeichnen in for-Schleife
        int goldSegmente = Math.Clamp(_spieler.Gold / goldProSegment, 0, maxSegmente); 
        
        // versetzt jedes Segment um i * 10 Pixel nach rechts
        for (int i = 0; i < goldSegmente; i++)
        {
            // balkenX + 22 lässt Platz für 14 Pixel Symbol plus 8 Pixel Abstand
            _zeichenStapel.Draw(_hudPixel, new Rectangle(balkenX + i * 10, goldY + 2, 7, 10), Color.Gold * 0.9f);
        }
        
        // d. Zentrierte Werte mittig über beiden Balken zeichnen
        if (_hudSchrift != null) // auch ohne .spritefont wird Trennbalken ohne Werte gezeichnet und verhindert NullReferenceException
        {
            // gibt die jeweilige Zeile vor
            string hpText = $"{_spieler.Lebenspunkte} | {_spieler.MaxLebenspunkte}";
            string goldText = $"{_spieler.Gold} | {maxGoldAnzeige}";

            // übergibt Text und das jewielige Rechteck, damit Schrift mittig sitzt
            ZeichneZentriertenText(hpText, new Rectangle(balkenX, balkenY, balkenBreite, balkenHoehe), Color.White);
            ZeichneZentriertenText(goldText, new Rectangle(balkenX, goldY, balkenBreite, goldHoehe), Color.White);
        }

        // schließt HUD-Batch und übergibt an Renderer
        _zeichenStapel.End();
    }
    
    // 169.) horizontal & vertikal zentrierter Text in Anzeigenrechteck
    private void ZeichneZentriertenText(string text, Rectangle bereich, Color farbe)
    {
        if (_hudSchrift == null)                                                                                        // prüft ob Schriftart geladen wurde
            return;

        // Breite & Höhe des Textes in Pixeln messen anhand der Schriftart
        Vector2 textGroesse = _hudSchrift.MeasureString(text);                                                          // Textgröße ermitteln (X & Y)
        Vector2 position = new(bereich.X + (bereich.Width - textGroesse.X) * 0.5f, bereich.Y + (bereich.Height - textGroesse.Y) * 0.5f); // mittige Position: Textgröße vom Rechteck abziehen und durch 2 teilen
        
        // auf ganze pixel runden um flimmern bei halben zu vermeiden
        position.X = MathF.Round(position.X); 
        position.Y = MathF.Round(position.Y);

        // Text 1 Pixel nach rechts und 1 Pixel nach unten versetzt in halb transparentem Schwarz für Schatten/Kontrast für bessere Lesbarkeit
        _zeichenStapel.DrawString(_hudSchrift, text, position + new Vector2(1f, 1f), Color.Black * 0.75f);
        // dann eigentlicher Text auf die Berechnete Position
        _zeichenStapel.DrawString(_hudSchrift, text, position, farbe);
    }
}