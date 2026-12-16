using System;
using Microsoft.Xna.Framework; // für Rectangle genutzt

namespace RitterEule.Figuren;

// einzelne, zeitgesteuerte Sprite-Sequenz (z.B. nach unten gehen) kapseln ohne Texture2D oder Koordinaten zu kennen
// reines Zeit/Ausschnittsmodell für Sprites
public class Animationen
{
    // 73.) Animationskonfigurtion:
    // readonly beim Erzeugen gesetzt, danach nicht mehr verändert
    // beschreiben wie Spritesheet aufgebaut ist und abgespielt werden soll
    // Größe einzelner Animation, Anzahl Einzelbilder, Dauer wie lange ein Frame bleibt, Position im Raster des Sheets
    private readonly int _frameBreite;
    private readonly int _frameHoehe;
    private readonly int _anzahlFrames;
    private readonly float _frameDauer;                                                                                 // Sekunden pro Frame (z. B. 0.12f = ca. 8.3 FPS)
    private readonly int _startSpalte;
    private readonly int _zeile;

    // 74.) veränderlicher Abspielzustand
    // Momentzustand der Animation, läuft die Eule gerade oder hoch?, welcher Frametakt ist aktuelle dran
    private float _zeitZaehler;                                                                                         // verstrichene Zeit
    private int _aktuellerFrameIndex;                                                                                   // aktueller Schritt

    // kein externer Code kann den Lauftstatus verfälschen
    public bool Laeuft { get; private set; }
    
    // 75.) berechnete Property/Rechteck
    public Rectangle AktuellerAusschnitt
    {
        get
        {
            // bei jedem Zugriff spalte bilden & das Rechteck daraus berechnen
            // abstrakter Animationsschritt in konkrete Pixelkoordinaten auf Sheet übersetzen, SpriteBatch.Draw() schneidet richtiges Einzelbild raus
            int spalte = _startSpalte + _aktuellerFrameIndex;
            return new Rectangle(spalte * _frameBreite, _zeile * _frameHoehe, _frameBreite, _frameHoehe);
        }
    }
    
    // 125.) zuvor springt _aktuellerFrameIndex mit % _anzahlFrames auf 0, für einen Angriff ist _nurEinmalAbspielen = true praktisch, bleibt nach letztem Frame stehen und meldet IstFertig
    private readonly bool _nurEinmalAbspielen;
    public bool IstFertig { get; private set; }

    // 76.) Konstruktor & Eingabevalidierung
    // verhindert Folgefehler wie 0-Pixel-Ausschnitte, negative Framezeiten oder Endlosschleifen beim Initialisieren der Animation
    public Animationen(int frameBreite, int frameHoehe, int anzahlFrames, float frameDauer = 0.12f, int startSpalte = 0, int zeile = 0, bool nurEinmalAbspielen = false)
    {
        // auf ungültige Werte prüfen
        if (frameBreite <= 0) throw new ArgumentOutOfRangeException(nameof(frameBreite));
        if (frameHoehe <= 0) throw new ArgumentOutOfRangeException(nameof(frameHoehe));
        if (anzahlFrames <= 0) throw new ArgumentOutOfRangeException(nameof(anzahlFrames));
        if (frameDauer <= 0f) throw new ArgumentOutOfRangeException(nameof(frameDauer));

        _frameBreite = frameBreite;
        _frameHoehe = frameHoehe;
        _anzahlFrames = anzahlFrames;
        _frameDauer = frameDauer;
        _startSpalte = startSpalte;
        _zeile = zeile;
        _nurEinmalAbspielen = nurEinmalAbspielen;
    }

    // 77.) Zeitfortschritt
    // steuert ob Eule geht oder steht (Ausgangszustand)
    // Zeitakkumulation für animation unabhängig von Framerate (kann Lag abfangen)
    public void Aktualisieren(float vergangeneZeit, bool aktiv)
    {
        if (!aktiv)                                                                                                     // direkter Abbruch
        {
            Zuruecksetzen();
            return;
        }

        // 126.) Ende einer Einmal-Animation (Angriff)
        if (_nurEinmalAbspielen && IstFertig)
        {
            Laeuft = false;                                                                                             // Animation gestoppt
            return;
        }
        
        // 150.) aktiven zustand der Naimation setzen & vergangene Frame-Zeit zählen
        Laeuft = true;                                                                                                  // wenn aktiv true dann Laeuft true und Zähler addieren
        _zeitZaehler += vergangeneZeit;

        // 151.) Animation frameschrittweise & zeitgesteuert weiterschalten (auch wenn ein Frame länger dauert)
        while (_zeitZaehler >= _frameDauer)                                                                             // zieht _frameDauer ab solange Zähler größer gleich
        {
            _zeitZaehler -= _frameDauer;                                                                                // zieht eine Framedauer ab
            
            // 127.) für Animationen mit einem Durchlauf
            if (_nurEinmalAbspielen) 
            {
                if (_aktuellerFrameIndex < _anzahlFrames - 1)                                                           // nächsten Frame ansteuern, solange nicht der letzte erreicht ist
                {
                    _aktuellerFrameIndex++;
                }
                else                                                                                                    // letzter Frame erreicht
                {
                    _aktuellerFrameIndex = _anzahlFrames - 1;                                                           // hält Frameindex fest auf letztem Bild
                    IstFertig = true;                                                                                   // Durchlauf beendet
                    Laeuft = false;                                                                                     // stoppt Animation
                    _zeitZaehler = 0f;                                                                                  // löscht verbleibende Restzeit damit nichts hängen bleibt
                    break;
                }
            }
            else
            {
                _aktuellerFrameIndex = (_aktuellerFrameIndex + 1) % _anzahlFrames; // Gehbewegung als nahtlose Endlosschleife 0 > 1 > 2 > 3 > 0
            }
        }
    }

    // 78.) Reset für Grundzustand
    // kein angefangener Resttimer beim nächsten loslaufen der alten Bewegung, startet also wieder beim 1. Frame
    public void Zuruecksetzen()
    {
        Laeuft = false;
        _zeitZaehler = 0f;
        _aktuellerFrameIndex = 0;
        IstFertig = false;
    }
}