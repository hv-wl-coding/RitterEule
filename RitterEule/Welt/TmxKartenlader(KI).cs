using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using RitterEule.World;

namespace RitterEule.World;

// liest Tilemap aus .tmx-Datei ein & baut daraus Map-Objekt für alle Ebenen (generiert für diese automatisch Kollisions-Hitboxen)
// Sonderlogik für z.B. Brücken, Treppen/Böden damit diese nicht blockieren

// 64.) Architektur & Grundkonfiguration: vor Laden der Datei 3 Regeln festgelegt
public static class TmxLoader
{
    // a) BegehbareBodenLayer für Sand, Gras, Brücken und Treppen (diese Tiles sind begehbar & überschreiben WasserGid an der stelle)
    private static readonly HashSet<string> BegehbareBodenLayer = new(StringComparer.OrdinalIgnoreCase)
    {
        "Sand",
        "Grass",
        "Bridge - vertical",
        "Bridge - horizontal",
        "Stairs"
    };

    // b) BaumColliderLayer für Trees back & Trees front (Kollision nur im unteren Bereich des Baumes)
    private static readonly HashSet<string> BaumColliderLayer = new(StringComparer.OrdinalIgnoreCase)
    {
        "Trees back",
        "Trees front"
    };
    
    // c) feste Tile-ID (188) für Wasser
    private const int WasserGid = 188;

    // 65.) Datei öffnen und Kartendaten auslesen
    public static Map Load(string relativePath)
    {
        string fullPath = Path.Combine(AppContext.BaseDirectory, relativePath);                                         // holt Ausgabeverzeichnis der Datei
        XDocument doc = XDocument.Load(fullPath);                                                                       // parst XML-Struktur
        XElement mapElem = doc.Root!;                                                                                   // greift auf Wurzelelement zu

        // 66.) Breite & Höhe der Karte in Tiles & Pixelgröße der einzelnen Tiles lesen
        int width = int.Parse(mapElem.Attribute("width")!.Value);
        int height = int.Parse(mapElem.Attribute("height")!.Value);
        int tileWidth = int.Parse(mapElem.Attribute("tilewidth")!.Value);
        int tileHeight = int.Parse(mapElem.Attribute("tileheight")!.Value);

        // Zielobjekt "map" erzeugen
        var map = new Map(tileWidth, tileHeight, width, height);

        // 67.) Hilfsstrukturen initialisieren
        bool[,] hatBegehbarenBoden = new bool[width, height];                                                           // zweidimensionales Bool-Array merkt sich pro koordinatenpaar ob dort begehbarer Boden (gid > 0) ist
        int[,]? backgroundDaten = null;                                                                                 // speichert Tile-ID-Matrix um Wasser im zweiten Durchlauf gezielt zu prüfen

        // erster Durchlauf: alle Layer einlesen, begehbaren Boden markieren & Collider-Layer sammeln
        foreach (XElement layerElem in doc.Descendants("layer"))
        {
            string layerName = (string?)layerElem.Attribute("name") ?? string.Empty;                                 // Layername
            bool istColliderLayer = IstColliderLayer(layerElem) || BaumColliderLayer.Contains(layerName);               // hat der Layer eine collider = true Eigenschaft oder zum BaumLayer gehört
            bool istBodenLayer = BegehbareBodenLayer.Contains(layerName);                                               // wenn zum BodenLayer gehört
            bool nurUntererSockel =                                                                                     // nur unterer Teil von Gebäuden und Bäumen blockiert
                layerName.Equals("Buildings", StringComparison.OrdinalIgnoreCase) ||
                BaumColliderLayer.Contains(layerName);

            // 68.) Tile-IDs im <data>-Tag stehen als kommagetrennter Text (CSV) mit Zeilenumbrüchen
            // teilt String bei Kommas & Whitespace, entfernt leere Einträge und wandelt GID in int um
            var layerData = new int[width, height];
            string csv = layerElem.Element("data")!.Value;

            int[] gids = csv
                .Split(new[] { ',', '\r', '\n', ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(s => s.Trim())
                .Where(s => !string.IsNullOrWhiteSpace(s))
                .Select(int.Parse)
                .ToArray();

            // 69.) rechnet 1D-CSv-Index in 2D-Koordinaten um
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    int gid = gids[y * width + x];
                    layerData[x, y] = gid;

                    if (gid > 0 && istBodenLayer)
                    {
                        hatBegehbarenBoden[x, y] = true;
                    }

                    if (istColliderLayer && gid > 0)
                    {
                        map.Colliders.Add(
                            Kollision.ErstelleTileHitbox(x, y, tileWidth, tileHeight, nurUntererSockel)
                        );
                    }
                }
            }
            
            // 70.) erkennt Hintergrund-Layer für späteren Wasser check
            // fügt jede gelesene Ebene map.Ebene hinzu (für Renderreihenfolge)
            if (layerName.Equals("Background", StringComparison.OrdinalIgnoreCase))
            {
                backgroundDaten = layerData;
            }

            map.Ebenen.Add(layerData);
        }

        // 71.) Layerreihenfolge in TMX garantiert nicht das z.B. Bridge nach BAckground verarbeitet wird
        // zweiter Durchlauf: Wasser (gid 188) im Background nur dort blockieren, wo kein begehbarer Boden liegt
        if (backgroundDaten != null)
        {
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    if (backgroundDaten[x, y] == WasserGid && !hatBegehbarenBoden[x, y])                                // wenn das zutrifft kann Figur Wasser überqueren
                    {
                        map.Colliders.Add(
                            Kollision.ErstelleTileHitbox(x, y, tileWidth, tileHeight)
                        );
                    }
                }
            }
        }

        return map;
    }

    // 72.) Hilfsmethode: sucht in Tiled unter <layer><properties><property name="collider" value="..." /></properties></layer> nach collider Attribut
    // true wenn Property existiert und als Boolean geparst werden kann und true ergibt
    private static bool IstColliderLayer(XElement layerElem)
    {
        XElement? propElem = layerElem
            .Element("properties")?
            .Elements("property")
            .FirstOrDefault(p => (string?)p.Attribute("name") == "collider");

        if (propElem == null)
            return false;

        string? wert = (string?)propElem.Attribute("value");
        return bool.TryParse(wert, out bool ergebnis) && ergebnis;
    }
}