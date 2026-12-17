using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using RitterEule.World;

namespace RitterEule.Figuren;

// 100.) Gegner erbt direkt von NPC und somit Figur
// konkreter NPC mit Patrouillien-KI, Dialogtext (NPC) & Grundzustand (Figur)
public class BoeseSchaf : NPC
{
    // Bewegungsrahmen und vertikale Proportion beim Erstellen
    private readonly Vector2 _startPosition;
    private readonly float _patrouilleDistanz;
    private readonly bool _vertikal;
    private readonly float _hoehenFaktor;

    // Tempo und aktuelle Laufrichtung
    private float _geschwindigkeit;
    private int _richtung = 1;                                                                                          // 1 = vorwärts (rechts/unten), -1 = rückwärts (links/oben)

    // Darstellung unf Animationszustand
    private Texture2D? _textur;
    private SpriteEffects _blickrichtung = SpriteEffects.None;
    private Animationen? _gehAnimation;

    // 101.) berechnete Zielmaße (trennt Grundskalierung von Figur mit feinerer Anpassung fürs Schaf)
    public int ZielBreite => AktuelleGroesse; // aus Figur
    public int ZielHoehe => Math.Max(1, (int)MathF.Round(AktuelleGroesse * _hoehenFaktor)); // skaliert zusätzlich mit gültiger Mindespixelhöhe

    // 152.) Eigenschaften für den Angriff des Schafs
    public int AngriffsSchaden { get; set; } = 15;
    private bool _istAggressiv;
    private float _angriffCooldown;
    private const float AngriffIntervallSekunden = 1.2f;
    
    // 160.) Angriffsanimation
    private Texture2D? _texturAngriff;
    private Animationen? _angriffAnimation;
    public bool GreiftAn => _angriffAnimation is { Laeuft: true };                                                      // true solange Schaf Angriffsanimation abspielt, Property-Pattern prüft _angriffAnimation nicht null wenn null dann false keine Exception
    
    // Engere Treffer-Hitbox fürs Schaf, damit Treffer nicht schon an leeren Sprite-Rändern auslösen
    public Rectangle Hitbox
    {
        get
        {
            int breite = Math.Max(1, (int)MathF.Round(ZielBreite * 0.65f));
            int hoehe = Math.Max(1, (int)MathF.Round(ZielHoehe * 0.65f));
            int x = (int)MathF.Round(Position.X + (ZielBreite - breite) * 0.5f);
            int y = (int)MathF.Round(Position.Y + (ZielHoehe - hoehe) * 0.65f);
            return new Rectangle(x, y, breite, hoehe);
        }
    }
    
    // 128.) zum verarbeiten von Schaden beim Schaf
    public int MaxLebenspunkte { get; private set; }
    public int Lebenspunkte { get; private set; }
    public bool IstLebendig => Lebenspunkte > 0;
    private float _trefferBlitzTimer;
    
    // 102.) reicht name, startPosition, dialogText und skalierung an NPC und Figur weiter
    public BoeseSchaf(string name, Vector2 startPosition, float patrouilleDistanz = 160f, float geschwindigkeit = 80f, bool vertikal = false, string dialogText = "Mäh! Verschwinde von hier!", float skalierung = 0.75f, float hoehenFaktor = 1.1f, int maxLebenspunkte = 60) : base(name, startPosition, dialogText, skalierung)
    {
        _startPosition = startPosition;
        // gegen ungültige Werte absichern
        _patrouilleDistanz = Math.Max(0f, patrouilleDistanz);
        _geschwindigkeit = Math.Max(0f, geschwindigkeit);
        _vertikal = vertikal;
        _hoehenFaktor = Math.Max(0.1f, hoehenFaktor);
        // 149.) Lebenspunkte festsetzen
        MaxLebenspunkte = Math.Max(1, maxLebenspunkte);                                                                 // sicher nach unten ab MaxLebenspunkte bleibt mindestens 1 (keine Figur mit 0 Leben starten)
        Lebenspunkte = MaxLebenspunkte;                                                                                 // zum Start volle Lebenspunkte
    }

    // 129.) wendet eingehenden Schaden auf Schaf an
    public void SchadenNehmen(int schaden)
    {
        if (schaden <= 0 || !IstLebendig)                                                                               // bricht ab wenn Schaden <= 0 oder Schaf besiegt
        {
            return;
        }

        Lebenspunkte = Math.Max(0, Lebenspunkte - schaden);                                                             // Schaden von aktuellen Lebenspunkten abziehen, begrenzt auf 0 (keine - Lebenspunkte)
        _trefferBlitzTimer = 0.15f;                                                                                     // zeichnet Schaf für die Zeit rot beim Treffer
        // 153.) nach Treffer in Kampf--Modus
        _istAggressiv = true;
    }
    
    // 154.) Logik für den Gegenangriff
    public void VersucheSpielerAnzugreifen(Spieler spieler, float vergangeneZeit)
    {
        if (!IstLebendig || !_istAggressiv || !spieler.IstLebendig)                                                     // wenn Schaf oder Spieler tot der Schaf nicht aggressiv (noch nicht angehauen) ist wird der Block beendet
        {
            return;
        }

        // wenn ein Angriff gestartet wurde zählt ein Cooldown runter bis zum nächsten Angriff, Cooldown wird um vergangeneZeit reduziert, während cooldown wird nicht angegriffen
        if (_angriffCooldown > 0f)
        {
            _angriffCooldown = Math.Max(0f, _angriffCooldown - vergangeneZeit);
        }

        // eine Hitbox für den Bereich wo das Schaf zuschlägt erstellen
        Rectangle schlagBereich = new(Hitbox.X - 12, Hitbox.Y - 12, Hitbox.Width + 24, Hitbox.Height + 24);

        // wenn Cooldown abgeschlossen & die AngriffsHitbox übershcneidet sich mit der SpielerHitbox
        if (_angriffCooldown <= 0f && schlagBereich.Intersects(spieler.SammelHitbox))                                   // SammelHitbox ist public, darum für Treffercheck genutzt
        {
            // dann nimmt Spieler Schaden
            spieler.SchadenNehmen(AngriffsSchaden);
            _angriffCooldown = AngriffIntervallSekunden;                                                                // Wartezeit zwischen zwei Angriffen in Sekunden, sobald Schaf Spieler getroffen wird Cooldown auf dne Wert gesetzt (sonst 60x/Sekunde angreifen, Tempo kann durch Konstante justiert werden)
            _trefferBlitzTimer = 0.12f;                                                                                 // Feedback beim Zuschlagen
            
            // 162.) startet Gegenangriff ab ersten Frame
            if (_angriffAnimation != null)                                                                              // wenn Spritesheet geladen, ohne Prüfung bei Treffer NullReferenceException
            {
                _angriffAnimation.Zuruecksetzen();                                                                      // Frame-Index, Zeitmesser, Abschlusszustand (istFertig) auf Startpunkt setzen für erneutes zuschlagen
                _angriffAnimation.Aktualisieren(0.001f, true);                                        // startet im aktiven Zustand, GreiftAn = true, Zeichnen() schaltet auf _texturAngriff
            }
        }
    }
    
    // 103.) Textur (geladenes Bild im Grafikspeicher) & Spritesheet initialisieren 
    // 161.) Laden um die Angriffsanimation erweitern
    public void Laden(Texture2D textur, int gehFrames = 1, float frameDauer = 0.14f, Texture2D? texturAngriff = null,
        int angriffFrames = 4,
        float angriffFrameDauer = 0.10f)
    {
        _textur = textur;
        _texturAngriff = texturAngriff;

        if (gehFrames > 1) 
        {
            int frames = Math.Max(1, gehFrames);
            int frameBreite = Math.Max(1, textur.Width / frames);                                                       // Texturbreite durch Frame-Anzahl teilen 
            int frameHoehe = textur.Height;
            _gehAnimation = new Animationen(frameBreite, frameHoehe, frames, frameDauer);                               // Animationsinstanz erstellen
        }
        else
        {
            _gehAnimation = null;                                                                                       // wenn Frames kleiner gleich 1 sind bleibt stehen (statisches einzelbild)
        }
        
        // wie Angriffsanimation aufgebaut ist
        if (texturAngriff != null)                                                                                      // wenn Textur vorhanden
        {
            int frames = Math.Max(1, angriffFrames);                                                                    // mindestens 1 Frame vorhanden
            int frameBreite = Math.Max(1, texturAngriff.Width / frames);                                                // teilt Gesamtbreite durch Anzahl Frames, somit mindestens 1 Pixel
            int frameHoehe = texturAngriff.Height;                                                                      // volle Höhe des Sheets übernehmen
            _angriffAnimation = new Animationen(frameBreite, frameHoehe, frames, angriffFrameDauer, nurEinmalAbspielen: true); // einmal von Frame 0 - 3 anstatt Endlosschleife wie Gehanimation
        }
        else                                                                                                            // wenn Textur nicht vorhanden in den Block gesprungen und Schaf läuft normal weiter
        {
            _angriffAnimation = null;
        }
    }

    // 104.) abstrakte Überladung von Aktualisieren (Figur)
    public override void Aktualisieren(float vergangeneZeit)                                                            // Figur verlangt bestimmte Signatur
    {
        Aktualisieren(vergangeneZeit, 0, 0, null);                                             // Neutralwerte ab Aktualisieren-Methode delegieren
    }

    public void Aktualisieren(float vergangeneZeit, int weltBreite, int weltHoehe, IReadOnlyList<Rectangle>? kollider = null) // um zusätzliche Infos ergänzt, die nicht in Basisklasse sind
    {
        // 130.) solange Aufblinken aktiv vergangene Zeit seit letztem Frame abziehen
        if (_trefferBlitzTimer > 0f)
        {
            _trefferBlitzTimer = Math.Max(0f, _trefferBlitzTimer - vergangeneZeit);                                     // wenn 0 erreicht wieder auf normale Farbe wechseln
        }
        
        Vector2 delta = Vector2.Zero;                                                                                   // leere Verschiebung (0, 0) wird je nach Bewegung danach gefüllt
        
        // 105.) Zustand ob Schaf sich bewegt oder nicht
        bool bewegtSich = IstLebendig && _patrouilleDistanz > 0f && _geschwindigkeit > 0f && vergangeneZeit > 0f;

        if (bewegtSich)                                                                                                 // wenn true
        {
            // schritt berechnen
            float schritt = _geschwindigkeit * vergangeneZeit * _richtung;

            if (_vertikal)                                                                                              // bei vertikaler Bewegung Y-Bereich begrenzen
            {
                float maxY = _startPosition.Y + _patrouilleDistanz;
                float minY = _startPosition.Y;
                float naechstesY = MathHelper.Clamp(Position.Y + schritt, minY, maxY);

                // an den Endpunkten die Richtung jeweils umkehren
                if (naechstesY >= maxY && _richtung > 0)
                {
                    _richtung = -1;
                }
                else if (naechstesY <= minY && _richtung < 0)
                {
                    _richtung = 1;
                }

                delta = new Vector2(0f, naechstesY - Position.Y);
            }
            else
            {
                // das Gleiche auf der X-Achse (hauptsächliche Bewegungsart) mit Flip für Spiegelung des Sprites
                float maxX = _startPosition.X + _patrouilleDistanz;
                float minX = _startPosition.X;
                float naechstesX = MathHelper.Clamp(Position.X + schritt, minX, maxX);

                if (naechstesX >= maxX && _richtung > 0)
                {
                    _richtung = -1;
                }
                else if (naechstesX <= minX && _richtung < 0)
                {
                    _richtung = 1;
                }

                delta = new Vector2(naechstesX - Position.X, 0f);
                _blickrichtung = _richtung < 0 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
            }
            }
        // 163.) Angriffsanimation pro Frame weiterschalten während aktiv
        if (_angriffAnimation != null)                                                                                  // Absturzprüfung
        {
            if (_angriffAnimation.Laeuft)                                                                               // wenn Animation gerade abgespielt wird, FrameTimer hochzählen und zum nächsten Bild wechseln
            {
                _angriffAnimation.Aktualisieren(vergangeneZeit, true);
            }

            if (_angriffAnimation.IstFertig)                                                                            // nach letztem Frame IstFertig und setzt zurück für nächsten Angriff
            {
                _angriffAnimation.Zuruecksetzen();
            }
        }

        // 106.) wenn Kolldier wie weltBreite & weltHoehe vorhanden sind Schaf mit BewegeMitKollision bewegen
        // verhindert das Durchlaufen von Hindernissen oder Verlassen der Map
        if (kollider != null && kollider.Count > 0 && weltBreite > 0 && weltHoehe > 0)
        {
            Vector2 positionVorher = Position;
            Position = Kollision.BewegeMitKollision(Position, delta, ZielBreite, ZielHoehe, kollider, weltBreite, weltHoehe);

            // wenn delta 0 ändert das Schaf seine Richtung, z.B. damit es nicht an Wand hängen bleibt
            Vector2 tatsaechlichesDelta = Position - positionVorher;
            if (_vertikal && MathF.Abs(tatsaechlichesDelta.Y) < 0.01f && delta.Y != 0f)
            {
                _richtung *= -1;
            }
            else if (!_vertikal && MathF.Abs(tatsaechlichesDelta.X) < 0.01f && delta.X != 0f)
            {
                _richtung *= -1;
                _blickrichtung = _richtung < 0 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
            }
        }
        // wenn keine aktive kollision vorhanden wird delta direkt auf Position addiert
        else if (delta != Vector2.Zero)
        {
            Position += delta;
        }

        // 107.) Animationszustand fortsetzen
        // Gehframes fortsetzen solange Schaf in Bewegung ist, zurücksetzen wenn es steht
        _gehAnimation?.Aktualisieren(vergangeneZeit, bewegtSich);
    }

    // 165.) in Ausgangszustand zurücksetzen (z.B. bei Spielstart, wieder am Anfangspunkt, volles Leben, keine Kampfanimation)
    public void Zuruecksetzen()
    {
        // ursprüngliche Position
        Position = _startPosition;
        _richtung = 1;                                                                                                  // Ausgangsrichtung
        _blickrichtung = SpriteEffects.None;                                                                            // entfernt Spiegelung

        Lebenspunkte = MaxLebenspunkte;                                                                                 // lebenspunkte auffüllen
        _trefferBlitzTimer = 0f;                                                                                        // beendet Trefferfeedback
        _istAggressiv = false;                                                                                          // kein kampfmodus
        _angriffCooldown = 0f;                                                                                          // kein Cooldown zwischen angriffen

        _gehAnimation?.Zuruecksetzen();                                                                                 // beide Animationen (Frame-Index, Timer, Abschlussstatus) wieder auf Anfang
        _angriffAnimation?.Zuruecksetzen();
    }
    
    // 108.) Schaf zeichnen
    public void Zeichnen(SpriteBatch zeichenStapel)
    {
        // abbrechen wenn es keine Textur gibt
        if (_textur == null)
        {
            return;
        }
        
        // 131.) bricht Zeichnen ab sobald Schaf keine Lebenspunkte mehr hat
        if (!IstLebendig)
        {
            return; 
        }

        Color farbton = _trefferBlitzTimer > 0f ? Color.IndianRed : Color.White;                                  // Schaf nach Treffer kurz einfärben, sonst white für Originalfarben der Textur
        // 164.) passende Textur, richtigen Frame-Ausschnitt, Farbe und Spiegelung auswählen & Schaf zeichnen
        Rectangle zielRechteck = new((int)MathF.Round(Position.X), (int)MathF.Round(Position.Y), ZielBreite, ZielHoehe); // Zielrechteck aufbauen

        if (_texturAngriff != null && _angriffAnimation is { Laeuft: true })                                            // solange Angriffssheet vorhanden & Animation läuft
        {
            // zeichnet das in zielRechteck mit Blickrichtung
            Rectangle angriffAusschnitt = _angriffAnimation.AktuellerAusschnitt;
            zeichenStapel.Draw(_texturAngriff, zielRechteck, angriffAusschnitt, farbton, 0f, Vector2.Zero, _blickrichtung, 0f);
            return;                                                                                                     // verlässt Methode sofort damit Gehanimation nicht drunter gezeichnet wird
        }

        Rectangle? quellAusschnitt = _gehAnimation?.AktuellerAusschnitt;                                                // wenn kein Angriff wieder auf Gehanimation zurück kommen
        
        // Schaf mit Blickrichtung zeichnen
        zeichenStapel.Draw(_textur, zielRechteck, quellAusschnitt, farbton, 0f, Vector2.Zero, _blickrichtung, 0f);
    }
}