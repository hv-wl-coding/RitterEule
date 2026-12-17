using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using RitterEule.World;

// 7.) Klasse Spieler liegt im Unterordner Figuren
namespace RitterEule.Figuren;

public class Spieler : Figur
{
    // 8.) Zustand & Grafik-Referenz
    // Vector2 aus Microsoft.Xna.Framework (struct Werttyp, fasst zwei Wertpaare x & y als Einheit zusammen)
    // in Position z.B. new Vector2(600, 350) > rechts / unten
    // in richtung z.B. rechts & unten gleichzeitig entsteht (1,1) & Vektorlänge 1 durch richtung.Normalize() > kein diagonaler Tempo-Vorteil
    // public Vector2 Position;                                                                                         // speichert aktuelle Bildschirmkoordinate
    public float Geschwindigkeit = 250f;                                                                                // Bewegungstempo in Pixel pro Sekunde
    
    private Texture2D _textur;                                                                                          // geladene Grafik nur intern beim Zeichnen benötigt
    private Texture2D? _texturRunter;                                                                                   // optionales Sheet für Gehanimation nach unten (Frontalansicht)
    private Texture2D? _texturHoch;                                                                                     // optionales Sheet für Gehanimation nach oben (Rückansicht)
    // 20.) Feld für Blickrichtung anlegen
    private SpriteEffects _blickrichtung = SpriteEffects.None;                                                          // ungespiegelter Zustand ist None (Blick nach rechts)
    
    // 37.) Konstante für die Größe anlegen
    // public const int BasisGroesse = 128;
    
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
    // public float Skalierung { get; set; } = 1f;
    
    // Aktuelle Größe in Pixeln (gerundet für saubere Rechtecke)
    // public int AktuelleGroesse => (int)MathF.Round(BasisGroesse * Skalierung); 
    
    // 109.) Statuswerte für Spieler
    public int MaxLebenspunkte { get; private set; }
    public int Lebenspunkte { get; private set; }
    public int Gold { get; private set; }

    public bool IstLebendig => Lebenspunkte > 0;
    
    // 132.) Eigenschaften für das Angriffssystem
    public int AngriffsSchaden { get; set; } = 20; // 20 Schaden 
    public bool GreiftAn { get; private set; } // zeigt an ob Angriffs gerade aktiv läuft
    public bool KannSchadenVerursachen => GreiftAn && !_schadenInDiesemAngriffVerursacht && _angriffAnimation is { Laeuft: true }; // true wenn Spieler gerade angreift, noch kein Schaden im Angriff ausgeteilt wurde und Animation läuft

    private Texture2D? _texturAngriff;                                                                                  // dazugehöriges Spritesheet
    private Animationen? _angriffAnimation;                                                                             // Frameabfolge und Laufzeit der Angriffsanimation
    private KeyboardState _vorherigeTastatur;                                                                           // Tastaturzustand des vorherigen Frames, damit Leertaste sauber als neu erkannt wird & nicht dauerhaft gefeuert wird
    private bool _schadenInDiesemAngriffVerursacht;                                                                     // verhindert Mehrfachschaden mit einem Schlag
    private bool _blicktNachLinks;                                                                                      // aktuell nicht sinnvoll da nach unten geschlagen wird (Hitbox unterhalb der Eule) / Blickrichtung als logischer Zustand (zusätzlich zu _blickrichtung für SpriteEffects)
    private bool _blicktNachUnten;                                                                                      // mehrere Schlagrichtungen, darum links (Spiegelung) und unten nun sinnvoll
    private Texture2D? _texturAngriffHorizontal;
    private Animationen? _angriffAnimationHorizontal;
    private Animationen? _aktiveAngriffAnimation;
    
    // 144.) Faktor zum Feintuning, falls die Eule im Angriffssheet optisch kleiner/größer als beim Laufen wirkt
    public float AngriffGroessenFaktor { get; set; } = 1.35f;
    
    // 145.) Berührungsrechteck
    // in Update() wird geprüft ob Item sich mit spieler.SammelHitbox überschneidet
    public Rectangle SammelHitbox => Kollision.ErstelleKoerperHitbox(Position, AktuelleGroesse, AktuelleGroesse);
    
    // 9.) Konstruktor
    // 50.) Skalierung an Konstruktor übergeben
    // 110.) Statuswerte ergänzen
    public Spieler(Vector2 startPosition, float skalierung = 1f, int maxLebenspunkte = 100, int startGold = 0, int? startLebenspunkte = null) : base(startPosition, skalierung)
    {
        // Position = startPosition;                                                                                    // legt Startpunkt der Spieler-Instanz beim Erzeugen fest (noch vor geladener Grafik)
        // Skalierung = skalierung;
        MaxLebenspunkte = Math.Max(1, maxLebenspunkte);
        Lebenspunkte = startLebenspunkte.HasValue ? Math.Clamp(startLebenspunkte.Value, 0, MaxLebenspunkte) : MaxLebenspunkte;
        Gold = Math.Max(0, startGold);
    }

    // 111.) Methoden bzgl. Lebensanzeige und Gold
    public void SchadenNehmen(int schaden)
    {
        if (schaden <= 0)
        {
            return;
        }
        // 146.) zieht Spieler Lebenspunkte bei erlittenem Schaden ab (keine negativen Lebenspunkte)
        Lebenspunkte = Math.Max(0, Lebenspunkte - schaden);                                                             // 0 mit berechneten Wert vergleichen und größeren nehmen
    }

    // 147.) Methoden für Heilen und Gold einsammeln
    public bool Heilen(int betrag)
    {
        if (betrag <= 0 || Lebenspunkte >= MaxLebenspunkte)
        {
            return false;                                                                                               // bricht ab wenn Heilwert 0 oder negativ ist oder Spieler volles Leben hat (lässt Heiltrank liegen wenn nichts bringt)
        }

        Lebenspunkte = Math.Min(MaxLebenspunkte, Lebenspunkte + betrag);                                                // deckelt Ergebnis bei MaxLebenspunkte
        return true;
    }

    public void GoldHinzufuegen(int betrag)
    {
        if (betrag <= 0)                                                                                                 // ignoriert 0 oder negativ damit kein Gold verloren geht
        {
            return;
        }
        Gold += betrag;                                                                                                 // addiert Betrag auch Goldbestand
    }
    
    // 10.) Ressourcen-Übergabe
    // entkoppelt Klasse Spieler vom ContentManager der Game-Klasse, KnightOwl lädt Sprite in loadContent() und reicht in diese Methode (leichter wiederverwendbar)
    // 148.) übergibt Spieler-Klasse alle geladenen spritesheets & baut passende Geh- & Angriffsanimation
    public void Laden(Texture2D texturHorizontal, Texture2D? texturRunter = null, Texture2D? texturHoch = null, int gehFrames = 4, float frameDauer = 0.12f, Texture2D? texturAngriff = null, int angriffFrames = 5, float angriffFrameDauer = 0.10f, Texture2D? texturAngriffHorizontal = null, int angriffHorizontalFrames = 5, float angriffHorizontalFrameDauer = 0.08f)
    {
        // 81.) Texturen speichern und für jede vorhandene Laufrichtung eine eigene Animationen-Instanz aufbauen
        // Fallback: fehlen texturRunter oder texturHoch, wird auf die horizontale Gehanimation zurückgegriffen, damit die Eule trotzdem animiert läuft
        _textur = texturHorizontal;
        _texturRunter = texturRunter;
        _texturHoch = texturHoch;
        _texturAngriff = texturAngriff;
        _texturAngriffHorizontal = texturAngriffHorizontal;
        
        _gehAnimationHorizontal = ErstelleAnimation(texturHorizontal, gehFrames, frameDauer);
        _gehAnimationRunter = texturRunter != null ? ErstelleAnimation(texturRunter, gehFrames, frameDauer) : _gehAnimationHorizontal;
        _gehAnimationHoch = texturHoch != null ? ErstelleAnimation(texturHoch, gehFrames, frameDauer) : _gehAnimationHorizontal;
        _gehAnimation = _gehAnimationHorizontal;
        
        // 133.) legt Angriffsanimation an wenn beim Laden Textur übergeben wurde
        // für einmalige Schlaganimation
        if (texturAngriff != null)
        {
            _angriffAnimation = ErstelleAnimation(texturAngriff, angriffFrames, angriffFrameDauer, nurEinmalAbspielen: true);
        }
        
        if (texturAngriffHorizontal != null)
        {
            _angriffAnimationHorizontal = ErstelleAnimation(texturAngriffHorizontal, angriffHorizontalFrames, angriffHorizontalFrameDauer, nurEinmalAbspielen: true);
        }
        
        _aktiveGehAnimation = _gehAnimationHorizontal;                                                                  // setzt horizontale Gehanimation als initialen Startzustand (Fallback/Standard)
        _aktiveAngriffAnimation = _angriffAnimation;
    }
    
    // 82.) Hilfsmethode (private static, da kein Zugriff auf Instanzfelder nötig) zum Zerlegen eines horizontalen Spritesheets
    // berechnet aus Gesamtbreite / gehFrames die Einzelbild-Breite (mindestens 1 px gegen Division/0-Rechtecke) und erzeugt die Animationen-Instanz
    private static Animationen ErstelleAnimation(Texture2D textur, int gehFrames, float frameDauer, bool nurEinmalAbspielen = false)
    {
        int frames = Math.Max(1, gehFrames);
        int frameBreite = Math.Max(1, textur.Width / frames);
        int frameHoehe = textur.Height;
        return new Animationen(frameBreite, frameHoehe, frames, frameDauer, nurEinmalAbspielen: nurEinmalAbspielen);    // neues Objekt Animationen an Spieler.ErstelleAnimation (retunr) übergeben an ein Feld wie _gehAnimationHorizontal oder _angriffAnimation 
    }
    
    // 134.) Kampfmethoden
    public Rectangle HoleAngriffsHitbox()
    {
        if (_blicktNachUnten && _aktiveGehAnimation == _gehAnimationRunter)                                             // wenn Eule nach unten guckt
        {
            // Hitbox proportional zu AktuelleGroesse skalieren, auf ganze pxiel runden
            int breiteUnten = (int)MathF.Round(AktuelleGroesse * 0.35f);        
            int hoeheUnten = (int)MathF.Round(AktuelleGroesse * 0.22f);
            int xUnten = (int)MathF.Round(Position.X + (AktuelleGroesse - breiteUnten) * 0.5f);                       // waagerecht mittig ausrichten (halbieren für Mitte)
            int yUnten = (int)MathF.Round(Position.Y + AktuelleGroesse - 8f);                                         // senkrecht an Unterkante

            return new Rectangle(xUnten, yUnten, breiteUnten, hoeheUnten);                                   // fertiger Trefferbereich
        }
        // Hitbox proportional zur Spielergröße skalieren / horizontaler Schlag links oder rechts
        int breite = (int)MathF.Round(AktuelleGroesse * 0.35f);
        int hoehe = (int)MathF.Round(AktuelleGroesse * 0.22f);
        
        // vertikal auf Körpermitte/Brusthöhe der Eule
        int y = (int)MathF.Round(Position.Y + (AktuelleGroesse - hoehe) * 0.55f);

        // rechts neben Eule (mit Überlappung) oder links daneben
        int x = _blicktNachLinks ? (int)MathF.Round(Position.X - breite + 8f) : (int)MathF.Round(Position.X + AktuelleGroesse - 8f);
        
        // Horizontal mittig unter dem Spieler ausrichten
        // int x = (int)MathF.Round(Position.X + (AktuelleGroesse - breite) * 0.5f);

        // Direkt unterhalb der Figur starten (- 8px leichte Überlappung nach oben, damit nahe Gegner erwischt werden)
        // int y = (int)MathF.Round(Position.Y + AktuelleGroesse);

        return new Rectangle(x, y, breite, hoehe);                                                           // gibt festes Rechteck zurück das gegen Gegner-Hitbox prüft 
    }

    // 166.)
    private bool NutztHorizontalenAngriff()
    {
        // _texturAngriffHorizontal vorhanden, horizontaler Schlag,
        // sonst nach unten, wenn _blicktNachUnten && _aktiveGehAnimation == _gehAnimationRunter
        if (_texturAngriffHorizontal == null || _angriffAnimationHorizontal == null)
            return false;

        return !(_blicktNachUnten && _aktiveGehAnimation == _gehAnimationRunter);
    }

    private (Texture2D? Textur, Animationen? Animation) HoleAktivenAngriff()
    {
        if (NutztHorizontalenAngriff())
        {
            return (_texturAngriffHorizontal, _angriffAnimationHorizontal);
        }

        return (_texturAngriff, _angriffAnimation);
    }

    
    // ein Angriff trifft ein mal
    public void MarkiereSchadenVerursacht()
    {
        _schadenInDiesemAngriffVerursacht = true; // stellt KannSchadenVerursachen auf false
    }

    // 91.) Überladung, erfüllt Vorgabe aus Figur ohne doppelte Bewegungs-, Kollisions, Animationslogik
    // jede Klasse die von Figur erbt muss eine Aktualisieren-Methode mit dem Parameter haben
    // später gemeinsame Referenz vom Typ List<Figur>
    // für KnightOwl.cs ändert sich nichts
    public override void Aktualisieren(float vergangeneZeit)
    {
        Aktualisieren(vergangeneZeit, 0, 0, null);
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
        
        // 135.) Lebenszyklus eines Angriffs mit leertaste steuern (Auslösen, Weiterlaufen, Zurücksetzen)
        bool leertasteNeuGedrueckt = tastatur.IsKeyDown(Keys.Space) && !_vorherigeTastatur.IsKeyDown(Keys.Space);       // ist leertaste im aktuellen Frame gedrückt und im vorherigen nicht gedrückt

        // Angriff starten
        if (leertasteNeuGedrueckt && !GreiftAn && (_angriffAnimation != null || _angriffAnimationHorizontal != null))
        {
            GreiftAn = true;                                                                                            // gerade neuer Angriff
            _schadenInDiesemAngriffVerursacht = false;                                                                  // zurücksetzen damit wieder einmal Schade gemacht werden darf
            _angriffAnimation?.Zuruecksetzen();                                                                         // startet sauber bei Frame 0
            _angriffAnimationHorizontal?.Zuruecksetzen();
            
            var (_, aktiveAnim) = HoleAktivenAngriff();                                                       // ruft Textur und Animation für aktuellen Angriff auswählen (_ ignoriert Textur, weil nur Animation (aktivAnim) gebraucht wird
            _aktiveAngriffAnimation = aktiveAnim;
            _aktiveAngriffAnimation?.Aktualisieren(0.001f, true);                                     // stößt Animation im Start-Frame mit kleiner Zeit an
        }
        else if (GreiftAn)
        {
            if (_angriffAnimation == null)
            {
                GreiftAn = false;                                                                                       // ohne Animation wird Zustand auf nicht Angreifen gesetzt
            }
            else
            {
                _angriffAnimation?.Aktualisieren(vergangeneZeit, true);                                             // läuft sonst mit vergangener Frame-Zeit weiter

                if (_angriffAnimation.IstFertig) 
                {
                    GreiftAn = false;                                                                                   // Angriff endet 
                    _angriffAnimation.Zuruecksetzen(); // Animation wieder auf Anfang für nächsten Schlag
                    _aktiveAngriffAnimation = null;
                }
            }
        }
        _vorherigeTastatur = tastatur;                                                                                  // speichert am Ende des Frames aktuelle Tastaturbelegung für nächsten Aktualisieren Durchlauf
        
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
        else if (weltBreite > 0 && weltHoehe > 0)
        {
            Position += delta;
            // 18.) Begrenzung am Fensterrand
            // int figurBreite = 128;                                                                                   // an Spielfigurgröße orientieren
            // int figurHoehe = 128;

            // 39.) Bregrenzung auf gesamte Map statt Fensterrahmen
            // float maxX = Math.Max(0, fensterBreite - figurBreite);                                                   // maximale X-Position (nie kleiner als 0, falls Fenster schmaler als Figur ist) 
            // float maxY = Math.Max(0, fensterHoehe - figurHoehe);
            float maxX = Math.Max(0, weltBreite - AktuelleGroesse);                                                     // AktuelleGroesse zwecks Skalierung 
            float maxY = Math.Max(0, weltHoehe - AktuelleGroesse);

            // 92.) aktuelle Position des Spielers deckeln damit nicht aus der Map läuft
            Position = new Vector2(MathHelper.Clamp(Position.X, 0f, maxX), MathHelper.Clamp(Position.Y, 0f, maxY)); // deckelt X & Y Koordinate der Position (z.B. 1280 - 128 = 1152)
        }

        // 21.) Blickrichtung aktualisieren
        if (!GreiftAn)
        {
            if (richtung.X < 0)                                                                                         // Figur bewegt sich nach links
            {
                _blickrichtung = SpriteEffects.FlipHorizontally;                                                        // horizontal spiegeln
                _blicktNachLinks = true;
                _blicktNachUnten = false;
            }
            else if (richtung.X > 0)                                                                                    // Figur bewegt sich nach rechts
            {
                _blickrichtung = SpriteEffects.None;                                                                    // ungespiegelt (Blick nach rechts)
                _blicktNachLinks = false;
                _blicktNachUnten = false;
            }
            else if (richtung.Y > 0.01f)                                                                                // wenn nicht horizontal gesteuert wird greift der Block                                                                     // aktualisieren der Blickrichtung (Richtung.X hat Vorrang)
            {
                _blicktNachUnten = true;                                                                                // sobald nach unten gedrückt wird true
            }
            else if (richtung.Y < -0.01f)
            {
                _blicktNachUnten = false;                                                                               // nach oben false
            }
            // _blickNachUnten bleibt true bleibt auch nahc dem nach unten gehen true (auch wenn nicht mehr gedrückt wird, schlägt wieder nach unten)
        }

        // 83.) Bewegungszustand prüfen & aktive Gehanimation nach Laufrichtung umschalten
        // Schwellwert > 0.01f vermeidet Float-Ungenauigkeiten; bei diagonalem Lauf hat die Seitenansicht (bewegtHorizontal) Vorrang
        // bleibt die Eule stehen (bewegtSich == false), behält _aktiveGehAnimation die letzte Blickrichtung bei, während alle Animationen auf Frame 0 zurückgesetzt werden
        bool bewegtHorizontal = MathF.Abs(richtung.X) > 0.01f; // wegen Rundungsabweichungen, sagen das Wert deutlich größer 0 ist, dann gilt als horizontal bewegt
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

        // 93.) pro Frame richtungsabhängige Animationsinstanzen steuern (weiterlaufen oder wieder auf Frame 0)
        _gehAnimationHorizontal?.Aktualisieren(vergangeneZeit, bewegtSich && _aktiveGehAnimation == _gehAnimationHorizontal);
        _gehAnimationRunter?.Aktualisieren(vergangeneZeit, bewegtSich && _aktiveGehAnimation == _gehAnimationRunter);
        _gehAnimationHoch?.Aktualisieren(vergangeneZeit, bewegtSich && _aktiveGehAnimation == _gehAnimationHoch);
    }

    // 12.) Darstellung: zeichnet Sprite an aktueller Position
    public void Zeichnen(SpriteBatch zeichenStapel)
    {
        Texture2D? aktuelleTextur = _textur;                                                                            // Rückfalltextur horizontales
        if (_aktiveGehAnimation == _gehAnimationRunter && _texturRunter != null)
        {
            aktuelleTextur = _texturRunter;                                                                             // prüfen ob Gehanimation runter aktiv & eigenes Spritesheet geladen, dann wechseln
        }
        else if (_aktiveGehAnimation == _gehAnimationHoch && _texturHoch != null)
        {
            aktuelleTextur = _texturHoch;
        }

        if (aktuelleTextur == null)                                                                                     // verhindert Abstürze falls Zeichnen vor Texturübergabe aufgerufen wird
        {
            return;
        }

        // 136.) wenn Eule zuschlägt und Textur & Animation vorhanden wird statt gehen Angriffssprite berechnet
        if (GreiftAn)                                                                                                   // wenn Angriff aktiv & Animation & Textur geladen
        {
            var (angriffTextur, angriffAnim) = HoleAktivenAngriff();
            if (angriffTextur != null && angriffAnim != null)
            {
                Rectangle ausschnitt = _angriffAnimation.AktuellerAusschnitt;                                           // Rechteck des aktuell laufenden Frames aus Angriffssheet

                bool istHorizontal = NutztHorizontalenAngriff();                                                        // Hilfmethode in bool speichern, true wenn horizontales Sheet und false für unten
                float groessenFaktor = istHorizontal ? 1.35f : AngriffGroessenFaktor;                                   // Horizontal true, skalierung gleich 1.35f sonst Konfigurierte Größe
                
                // float faktor = NutztHorizontalenAngriff() ? 1.0f : AngriffGroessenFaktor;
                // float gehFrameHoehe = _gehAnimationHorizontal?.AktuellerAusschnitt.Height ?? ausschnitt.Height;      // Framehöhe der horizontalen Gehanimation
                // float skalenAnpassung = ausschnitt.Height / Math.Max(1f, gehFrameHoehe);                             // vergleich unterschiedliche Pixelhöhen zwischen Geh- & Angriffsanimation an

                int zielHoehe = Math.Max(1, (int)MathF.Round(AktuelleGroesse * groessenFaktor));                      // skaliert AktuelleGroesse mit skalenAnpassung und AngriffsGroessenFaktor
                float verhaeltnisBreiteZuHoehe = (float)ausschnitt.Width / Math.Max(1, ausschnitt.Height);              // berechnet Seitenverhältnis des Angriffframes
                int zielBreite = Math.Max(1, (int)MathF.Round(zielHoehe * verhaeltnisBreiteZuHoehe));                 // leitet passende Breite ab (damit nicht verzerrt wird)

                int zielX;
                if (istHorizontal)
                {
                    // mehr Raum in Schlagrichtung geben, damit der ausgestreckte Speer Platz hat
                    zielX = _blicktNachLinks ? (int)MathF.Round(Position.X + AktuelleGroesse - zielBreite) : (int)MathF.Round(Position.X);
                }
                else
                {
                    zielX = (int)MathF.Round(Position.X + (AktuelleGroesse - zielBreite) * 0.5f);
                }

                // Fußlinie am Boden halten, damit die Eule beim Vergrößern nicht nach oben springt
                int zielY = (int)MathF.Round(Position.Y + AktuelleGroesse - zielHoehe);

                // horizontalen Angriff mit _blickrichtung spiegeln, beim Schlag nach unten ungespiegelt
                SpriteEffects angriffEffekt = NutztHorizontalenAngriff() ? _blickrichtung : SpriteEffects.None;

                Rectangle zielRechteck = new(zielX, zielY, zielBreite, zielHoehe);
                zeichenStapel.Draw(angriffTextur, zielRechteck, ausschnitt, Color.White, 0f, Vector2.Zero, _blickrichtung, 0f);
                return;                                                                                                 // sorgt dafür das nicht zusätzlich Gehsprite gezzeichnet wird
            }
        }
        
        Rectangle? quellAusschnitt = _aktiveGehAnimation?.AktuellerAusschnitt;                                          // passenden Frame aus der aktiven Geh-Animation wählen, Quellrechteck aus dem Spritesheet (was aus der Textur ausgeschnitten wird, während Rest das Zielrechteck ist also wo und wie groß)
        SpriteEffects effekte = _aktiveGehAnimation == _gehAnimationHorizontal ? _blickrichtung : SpriteEffects.None;   // nur horizontal spiegeln, bei Hoch/Runter Fußwechsel unverändert lassen
            
        // 94.) ruft aus Spieler.Zeichnen() die Basis Zeichnen() von Figur auf
        base.Zeichnen(zeichenStapel, aktuelleTextur, quellAusschnitt, effekte);
        
        /*
        // 40.) int groesse = 128 durch Konstante ersetzen
        // int groesse = 128;
        zeichenStapel.Draw(
            aktuelleTextur,
            new Rectangle((int)Position.X, (int)Position.Y, AktuelleGroesse, AktuelleGroesse),                          // Skalierungsanpassung
            quellAusschnitt,                                                                                            // null = gesamtes Sprite zeichnen (kein Ausschnitt)
            Color.White,
            0f,                                                                                                         // rotation = 0 Radiant (keine Drehung), Monogame Drehung im Bogenmaß nicht Grad
            Vector2.Zero,                                                                                               // origin = (0, 0) oben links, Drehpunkt in der Textur (obere linke Ecke (0,0)
            effekte,
            0f);                                                                                                        // layerDepth = 0
        */
    }
}