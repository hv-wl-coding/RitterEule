using Microsoft.Xna.Framework;

namespace RitterEule.Figuren;

// 29. neue Klasse für die zentrierte Kamerabewegung
public class Kamera
{
    // Eigenschaften für das Sichtfeld definieren & Eigenschaften der Gesamtmap nutzen
    // Sichtwelt- & Weltmaße einmalig nach Initialisierung speichern (kein versehentliches Überschreiben nach Konstruktor)
    // Bildausschnitt von gesamter Welt trennen
    private readonly int _sichtfeldBreite;
    private readonly int _sichtfeldHoehe;
    private readonly int _weltBreite;
    private readonly int _weltHoehe;

    // 30.) Position der oberen linken Ecke des sichtbaren Kamerabereichs in Weltkoordinaten
    // nicht die Mitte des Bildschirms
    public Vector2 Position { get; private set; }                                                                       // öffentliche Kameraposition, Auto-Property mit öffentlichem Lesezugriff und privatem Schreibzugriff

    /*
     // 31.) Translationsmatrix: Kamera an entgegengesetzter Position verschieben
    // Kamera-Matrix: Verschiebung, Skalierung, Viewport-Zentrum
    // Kameraoffset negieren damit sich Welt in Gegenrichtung bewegt
    Matrix transformations =
    Matrix.CreateTranslation(new Vector3(-position.X, -position.Y, 0f)) *
    Matrix.CreateScale(new Vector3(zoom, zoom, 1f)) *
    Matrix.CreateTranslation(new Vector3(viewport.Width / 2f, viewport.Height / 2f, 0f));   
     */
    public Matrix TransformationsMatrix =>                                                                              // berechnete Property
        Matrix.CreateTranslation(new Vector3(-Position.X, -Position.Y, 0f));                                            // Verschiebungsmatrix (Kamera nach rechts (+x) = Welt nach links (-x) / CreateTranslation rechnet auf jede Koordinate (x,y,z) beim Zeichnen einen Versatz/Verschiebung drauf
        // Vector3 mit 3. Dimension
        
    // 32.) Konstruktor: beim Erzeugen der Kamera festlegen wie groß sichtbares Fenster und begehbare welt sind (für Kameragrenzen)
    public Kamera(int sichtfeldBreite, int sichtfeldHoehe, int weltBreite, int weltHoehe)
    {
        _sichtfeldBreite = sichtfeldBreite;
        _sichtfeldHoehe = sichtfeldHoehe;
        _weltBreite = weltBreite;
        _weltHoehe = weltHoehe;
    }

    // 33.) Zentriert die Kamera auf einen Zielpunkt in Weltkoordinaten (z. B. Mitte der Eule)
    public void ZentrierenAuf(Vector2 zielPunkt)                                                                        // zielPunkte = Mittelpunkt der Eile in der Welt
    {
        // in float rechnen durch "/ 2f" anstatt "/ 2"
        float gewuenschtX = zielPunkt.X - _sichtfeldBreite / 2f;                                                        // exakte Bildschirmmitte = halbe Sichtfeldbreite- bzw. höhe abziehen (für obere linke Ecke des Lamerafensters)
        float gewuenschtY = zielPunkt.Y - _sichtfeldHoehe / 2f;

        // 34.) Falls die Welt schmaler/niedriger als das Fenster ist, mittig halten; sonst auf Weltgrenzen klemmen
        // maximale Werte bis zud er die Kamera geschoben werden darf (ohne leere Fläche außerhalb der Map)
        float maxX = _weltBreite - _sichtfeldBreite;
        float maxY = _weltHoehe - _sichtfeldHoehe;

        // 35.) ternärer Operator
        // Normalfall: "maxX > 0" Welt ist größer als Sichtfeld, Eule kann sauber bis Kartenrand laufen, Kamera stoppt da
        // Sonderfall: "maxX <= 0" ist die Welt kleiner als das Fenster wird die Karte mittig im Sichtfeld zentriert (später für Innenräume)
        float finalX = maxX > 0 ? MathHelper.Clamp(gewuenschtX, 0f, maxX) : maxX / 2f;
        float finalY = maxY > 0 ? MathHelper.Clamp(gewuenschtY, 0f, maxY) : maxY / 2f;

        // 36.) Kamerazustand aktualisieren
        // Berechnung abschließen und neue Kameraposition für den nächsten Frame & TransformationsMatrix gültig machen
        Position = new Vector2(finalX, finalY);                                                                         // neues Vector2-Struct wird Position zugewiesen
    }
}