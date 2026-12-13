using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;

namespace RitterEule.World;

public class Map
{
    // 22.) Kartendimensionen (read-only, unveränderliche Integer)
    // geometrisches Raster, Größe eines einzelnen Tiles in Pixel & Gesamtgröße der Karte in Tiles
    public int TileWeite { get; }
    public int TileHoehe { get; }
    public int WeiteInTiles { get; }
    public int HoeheInTiles { get; }

    // 23.) Rectangle-Hitboxen für spätere Kollision speichern
    // Inhalt und Verhalten der Welt trennen, Colliders = physische Hindernisse & Layers = visuelle Kachelebene
    public List<Rectangle> Colliders { get; } = new();

    // 25.) weißt Tile- & Kartengröße den Eigenschaften zu für gültige instanziierung der Map vor Tilezeichnung
    public Map(int tileWeite, int tileHoehe, int weiteInTiles, int hoeheInTiles)                                        // Konstruktor
    {
        TileWeite = tileWeite;
        TileHoehe = tileHoehe;
        WeiteInTiles = weiteInTiles;
        HoeheInTiles = hoeheInTiles;
    }
    // 24.) speichert Liste von 2D-int-Arrays, jeder Eintrag ist eine Tile-ID(gid)
    public List<int[,]> Ebenen { get; } = new();

    // 26.) Zeichenlogik: schrittweise durch jede Ebene (layerData), dann Zeile für Zeile (y) und Spalte für Spalte (x) durchgehen
    public void Draw(SpriteBatch zeichenStapel, Texture2D tileset, int tilesetSpalten)
    {
        DrawBereich(zeichenStapel, tileset, tilesetSpalten, 0, Ebenen.Count);
    }

    // Zeichnet nur einen bestimmten Ebenen-Bereich (z. B. vor oder nach dem Spieler)
    public void DrawBereich(SpriteBatch zeichenStapel, Texture2D tileset, int tilesetSpalten, int startIndex, int endIndexExklusive)
    {
        int start = Math.Max(0, startIndex);
        int ende = Math.Min(Ebenen.Count, endIndexExklusive);

        for (int i = start; i < ende; i++)
        {
            var ebenenDaten = Ebenen[i];

            for (int y = 0; y < HoeheInTiles; y++)
            {
                for (int x = 0; x < WeiteInTiles; x++)
                {
                    int gid = ebenenDaten[x, y];                                                                        // gid = Tile-ID, liest gid aus ebenenDaten 
                    if (gid <= 0) continue;                                                                             // Werte kleine roder gleich 0 überspringen (leeres Tile)

                    int tileIndex = gid - 1;                                                                            // 1-basierte gid werden in 0-basierte tileIndex umgerechnet
                    int quelleX = (tileIndex % tilesetSpalten) * TileWeite;                                             // daraus dann Pixelkoordinaten bestimmen
                    int quelleY = (tileIndex / tilesetSpalten) * TileHoehe;
                    
                    // 27.) Position auf de Bildschirm: aus abstrakten Tile-Daten (x,y) und berechneten Koordianten konkrete Rechtecke erzeugen
                    var tilesetAusschnitt = new Rectangle(quelleX, quelleY, TileWeite, TileHoehe);
                    var positionInSpielwelt = new Vector2(x * TileWeite, y * TileHoehe);

                    // 28.) Rendern: zeichnet die jeweiligen Tiles
                    zeichenStapel.Draw(tileset, positionInSpielwelt, tilesetAusschnitt, Color.White);
                }
            }
        }
    }
}