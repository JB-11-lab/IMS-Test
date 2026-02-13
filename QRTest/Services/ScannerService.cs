using MongoDB.Driver;
using MongoDB.Bson;

namespace QRTest.Services;

public class ScannerService
{
    private readonly IMongoDatabase? _database;
    private readonly IMongoCollection<BsonDocument>? _productCollection;
    private readonly IMongoCollection<BsonDocument>? _lagerCollection;
    private readonly IMongoCollection<BsonDocument>? _lagerpositionCollection;
    private readonly IMongoCollection<BsonDocument>? _userCollection;
    private readonly IMongoCollection<BsonDocument>? _auftragCollection;
    private readonly IMongoCollection<BsonDocument>? _eanCollection;
    private readonly IMongoCollection<BsonDocument>? _blockinhaltCollection;

    public string? LastScannedValue { get; private set; }
    public DateTime? LastScannedAt { get; private set; }
    public event Action? OnChange;

    public async Task<ScanResult> ResolveBarcodeAsync(string code)
    {
        string raw = code.Replace(" ", "").Trim();

        // 1. Ist es direkt eine Produkt-ID?
        var prod = await _productCollection.Find(Builders<BsonDocument>.Filter.Eq("ProductId", raw)).FirstOrDefaultAsync();
        if (prod != null) return new ScanResult(raw, raw, false, true, "Produkt erkannt");

        // 2. Suche in der EAN-Tabelle (ERST DB checken!)
        var eanDoc = await _eanCollection.Find(Builders<BsonDocument>.Filter.Eq("EAN-Code", raw)).FirstOrDefaultAsync();
        if (eanDoc != null)
        {
            string pId = eanDoc.GetValue("ProductId").AsString;
            return new ScanResult(raw, pId, true, true, $"EAN gelöst zu {pId}");
        }

        // 3. Wenn nicht in DB, prüfe ob es ÜBERHAUPT wie ein Barcode aussieht (für Neuanlage)
        // Kriterium: Rein numerisch und typische Länge (EAN-8 bis EAN-14)
        bool isPlausibleBarcode = raw.Length >= 8 && raw.Length <= 14 && raw.All(char.IsDigit);

        if (isPlausibleBarcode)
        {
            return new ScanResult(raw, null, true, false, "EAN unbekannt");
        }

        // 4. Ist es ein Lagerplatz?
        var shelf = await _lagerpositionCollection.Find(Builders<BsonDocument>.Filter.Eq("LagerpositionsId", raw)).FirstOrDefaultAsync();
        if (shelf != null) return new ScanResult(raw, null, false, false, "Lagerplatz erkannt", true);

        return new ScanResult(raw, null, false, false, "Ungültiger Code / Text");
    }

    public async Task<ScanResult?> ResolveMultipleBarcodesAsync(List<string> codes)
    {
        var candidates = new List<ScanResult>();
        foreach (var code in codes)
        {
            var res = await ResolveBarcodeAsync(code);
            // Wenn wir ein bekanntes Produkt finden, nehmen wir das sofort!
            if (res.IsValidProduct) return res;

            // Wenn es wie ein Barcode aussieht, merken wir es uns als Kandidat
            if (res.IsEan) candidates.Add(res);
        }

        // Wir nehmen den ersten plausiblen Barcode-Kandidaten, 
        // aber ignorieren jeglichen anderen Text (wie "YE23")
        return candidates.FirstOrDefault();
    }

    public record ScanResult(string RawCode, string? ProductId, bool IsEan, bool IsValidProduct, string Message, bool IsShelf = false);

    public ScannerService()
    {
        try
        {
            var client = new MongoClient("mongodb://localhost:27017");
            // client.DropDatabase("IMS_Database");

            _database = client.GetDatabase("IMS_Database");
            _productCollection = _database.GetCollection<BsonDocument>("Product");
            _lagerCollection = _database.GetCollection<BsonDocument>("Lager");
            _lagerpositionCollection = _database.GetCollection<BsonDocument>("Lagerposition");
            _userCollection = _database.GetCollection<BsonDocument>("User");
            _auftragCollection = _database.GetCollection<BsonDocument>("Auftrag");
            _eanCollection = _database.GetCollection<BsonDocument>("EAN");
            _blockinhaltCollection = _database.GetCollection<BsonDocument>("Blockinhalt");

            Task.Run(async () => await InitializeERMData());
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[MONGO ERROR]: {ex.Message}");
        }
    }

    private async Task InitializeERMData()
    {
        if (_lagerCollection == null || _productCollection == null || _lagerpositionCollection == null) return;

        // Only initialize if database is empty
        var count = await _productCollection.CountDocumentsAsync(new BsonDocument());
        if (count > 0) return;

        // 1. Lagerorte definieren
        var lagerSetups = new[] {
            new { Id = "L01", Name = "Hochlager", Count = 404 },
            new { Id = "L02", Name = "Zelt", Count = 50 },
            new { Id = "L03", Name = "Garage", Count = 20 }
        };

        foreach (var setup in lagerSetups)
        {
            await _lagerCollection.InsertOneAsync(new BsonDocument {
                { "LagerId", setup.Id },
                { "Lager Name", setup.Name },
                { "Positionen", setup.Count }
            });

            var positions = new List<BsonDocument>();
            if (setup.Id == "L01")
            {
                char[] regale = { 'A', 'B', 'C', 'D', 'E', 'F', 'G', 'H' };
                int totalCount = 0;
                foreach (var regal in regale)
                {
                    for (int ebene = 1; ebene <= 4; ebene++)
                    {
                        for (int pos = 1; pos <= 13; pos++)
                        {
                            if (totalCount >= 404) break;
                            var tag = $"{regal}{ebene}-{pos}";
                            positions.Add(CreatePosDoc(tag, $"Regal {regal}, Ebene {ebene}, Pos {pos}", "L01"));
                            totalCount++;
                        }
                        if (totalCount >= 404) break;
                    }
                    if (totalCount >= 404) break;
                }
            }
            else if (setup.Id == "L02")
            { // Zelt: Z1-1 bis Z5-10
                for (int r = 1; r <= 5; r++)
                {
                    for (int p = 1; p <= 10; p++)
                    {
                        var tag = $"Z{r}-{p}";
                        positions.Add(CreatePosDoc(tag, $"Zelt Reihe {r}, Platz {p}", "L02"));
                    }
                }
            }
            else if (setup.Id == "L03")
            { // Garage: I1-I20
                for (int i = 1; i <= 20; i++)
                {
                    var tag = $"I{i}";
                    positions.Add(CreatePosDoc(tag, $"Garage Platz {i}", "L03"));
                }
            }

            if (positions.Any()) await _lagerpositionCollection.InsertManyAsync(positions);
        }

        // 3. Schema-Produkte
        var products = new List<BsonDocument> {
            new BsonDocument { { "ProductId", "P-001" }, { "ProductName", "Nautilus" }, { "Art", "Bogen" }, { "Lieferant", "" }, { "Kunde", "" }, { "Epal", 1 }, { "Oberfläche", "Recycling" }, { "Grammatur", "250" }, { "Format", "45 x 32 cm (SRA3)" }, { "Laufrichtung", "" }, { "Aktuelle Menge", 14000 }, { "QR-Code-Data", "P-001" }, { "Is Active", true }, { "letzte Inventur", new DateTime(2026, 1, 8) } },
            new BsonDocument { { "ProductId", "P-002" }, { "ProductName", "Kuvertierhüllen" }, { "Art", "Hülle" }, { "Lieferant", "Mayerbestpac" }, { "Kunde", "" }, { "Epal", 1 }, { "Oberfläche", "Offset" }, { "Grammatur", "100" }, { "Hüllen Format", "229 x 324mm (C4)" }, { "Fenster", "Ja" }, { "Eigenschaft", "haftklebend" }, { "Aktuelle Menge", 6500 }, { "QR-Code-Data", "P-002" }, { "Is Active", true }, { "letzte Inventur", new DateTime(2026, 1, 19) } },
            new BsonDocument { { "ProductId", "P-003" }, { "ProductName", "Amber Graphic" }, { "Art", "Bogen" }, { "Lieferant", "Arctic" }, { "Kunde", "" }, { "Epal", 1 }, { "Oberfläche", "Offset" }, { "Grammatur", "80" }, { "Format", "88 x 63 cm" }, { "Aktuelle Menge", 30000 }, { "QR-Code-Data", "P-003" }, { "Is Active", true }, { "letzte Inventur", new DateTime(2026, 1, 8) } },
            new BsonDocument { { "ProductId", "P-004" }, { "ProductName", "Multistar 54M" }, { "Art", "Verpackung" }, { "Lieferant", "Wellstar" }, { "Kunde", "" }, { "Epal", 1 }, { "Verpackungsformat", "165 x 245 x 55 mm" }, { "Aktuelle Menge", 975 }, { "QR-Code-Data", "P-004" }, { "Is Active", true }, { "letzte Inventur", new DateTime(2025, 12, 31) } },
            new BsonDocument { { "ProductId", "P-005" }, { "ProductName", "Nautilus" }, { "Art", "Bogen" }, { "Lieferant", "" }, { "Kunde", "" }, { "Epal", 1 }, { "Oberfläche", "Recycling" }, { "Grammatur", "80" }, { "Format", "45 x 64 cm" }, { "Laufrichtung", "LG / SB" }, { "Aktuelle Menge", 24000 }, { "QR-Code-Data", "P-005" }, { "Is Active", true }, { "letzte Inventur", new DateTime(2026, 1, 9) } },
            new BsonDocument { { "ProductId", "P-006" }, { "ProductName", "Versandhüllen Blanko UnionInvest \"Vollmacht\"" }, { "Art", "Hülle" }, { "Lieferant", "Kaenguruh" }, { "Kunde", "Elanders" }, { "Epal", 1 }, { "Oberfläche", "Offset" }, { "Grammatur", "75" }, { "Hüllen Format", "114 x 229mm (C6/5)" }, { "Fenster", "Ja" }, { "Eigenschaft", "nassklebend" }, { "Aktuelle Menge", 70000 }, { "QR-Code-Data", "P-006" }, { "Is Active", true }, { "letzte Inventur", new DateTime(2025, 12, 31) } },
            new BsonDocument { { "ProductId", "P-007" }, { "ProductName", "Rückantworthüllen UnionInvest \"Vollmacht\"" }, { "Art", "Hülle" }, { "Lieferant", "Kaenguruh" }, { "Kunde", "Elanders" }, { "Epal", 1 }, { "Hüllen Format", "105 x 215mm" }, { "Fenster", "Nein" }, { "Eigenschaft", "nassklebend" }, { "Aktuelle Menge", 111000 }, { "QR-Code-Data", "P-007" }, { "Is Active", true }, { "letzte Inventur", new DateTime(2025, 12, 31) } },
            new BsonDocument { { "ProductId", "P-008" }, { "ProductName", "Multistar 58M" }, { "Art", "Verpackung" }, { "Lieferant", "Wellstar" }, { "Kunde", "" }, { "Epal", 1 }, { "Verpackungsformat", "215 x 302 x 73 mm" }, { "Aktuelle Menge", 1350 }, { "QR-Code-Data", "P-008" }, { "Is Active", true }, { "letzte Inventur", new DateTime(2025, 12, 31) } },
            new BsonDocument { { "ProductId", "P-009" }, { "ProductName", "Akten Steuerberater Vogel" }, { "Art", "Rest" }, { "Lieferant", "" }, { "Kunde", "" }, { "Epal", 1 }, { "Oberfläche", "Offset" }, { "Aktuelle Menge", 0 }, { "QR-Code-Data", "P-009" }, { "Is Active", true }, { "letzte Inventur", new DateTime(2025, 12, 31) } },
            new BsonDocument { { "ProductId", "P-010" }, { "ProductName", "Stihl D2 700-9921-A 7256856" }, { "Art", "SP Ware" }, { "Lieferant", "" }, { "Kunde", "Stihl" }, { "Epal", 1 }, { "Aktuelle Menge", 2400 }, { "QR-Code-Data", "P-010" }, { "Is Active", true }, { "letzte Inventur", new DateTime(2025, 12, 31) } },
            new BsonDocument { { "ProductId", "P-011" }, { "ProductName", "BNP Paribas Cardif Mappe Allgemein" }, { "Art", "Mappe" }, { "Lieferant", "Schweikert" }, { "Kunde", "Cardif" }, { "Epal", 1 }, { "Aktuelle Menge", 8500 }, { "QR-Code-Data", "P-011" }, { "Is Active", true }, { "letzte Inventur", new DateTime(2025, 12, 31) } },
            new BsonDocument { { "ProductId", "P-012" }, { "ProductName", "Garda matt" }, { "Art", "Bogen" }, { "Lieferant", "Berberich" }, { "Kunde", "" }, { "Epal", 1 }, { "Oberfläche", "Matt" }, { "Grammatur", "250" }, { "Format", "70 x 100 cm" }, { "Laufrichtung", "SG / BB" }, { "Aktuelle Menge", 4000 }, { "QR-Code-Data", "P-012" }, { "Is Active", true }, { "letzte Inventur", new DateTime(2025, 12, 31) } },
            new BsonDocument { { "ProductId", "P-013" }, { "ProductName", "Kuvertierhüllen" }, { "Art", "Hülle" }, { "Lieferant", "Mayerbestpac" }, { "Kunde", "" }, { "Epal", 1 }, { "Hüllen Format", "162 x 229mm (C5)" }, { "Fenster", "Ja" }, { "Eigenschaft", "nassklebend" }, { "Aktuelle Menge", 42000 }, { "QR-Code-Data", "P-013" }, { "Is Active", true }, { "letzte Inventur", new DateTime(2025, 12, 31) } },
            new BsonDocument { { "ProductId", "P-014" }, { "ProductName", "Konica Minolta Toner Yellow 29 St." }, { "Art", "Toner" }, { "Lieferant", "" }, { "Kunde", "" }, { "Epal", BsonNull.Value }, { "Aktuelle Menge", 29 }, { "QR-Code-Data", "P-014" }, { "Is Active", true }, { "letzte Inventur", new DateTime(2025, 12, 31) } }
        };
        await _productCollection.InsertManyAsync(products);

        // 4. EAN-Referenzen
        if (_eanCollection != null)
        {
            await _eanCollection.InsertOneAsync(new BsonDocument {
                { "EAN-Code", "9003974461489" },
                { "ProductId", "P-003" },
                { "Label", "Niveus Color YE23" }
            });
        }

        NotifyStateChanged();
        Console.WriteLine("[MONGO]: Initialdaten geladen.");
    }

    private BsonDocument CreatePosDoc(string id, string coord, string refLager) => new BsonDocument {
        { "LagerpositionsId", id }, { "Lagerpositions Name", id }, { "Lagerpositions Koordinaten", coord },
        { "REF Lager", refLager }, { "Kapazität", 100 }, { "Aktuelle Menge", 0 }, { "ProductId", BsonNull.Value }, { "Is Active", true }
    };

    public async Task<string> GetNextProductIdAsync()
    {
        if (_productCollection == null) return "P-001";
        var last = await _productCollection.Find(new BsonDocument())
            .Sort(Builders<BsonDocument>.Sort.Descending("ProductId"))
            .FirstOrDefaultAsync();
        if (last == null) return "P-001";
        var currentIdStr = last.GetValue("ProductId").AsString.Replace("P-", "");
        if (int.TryParse(currentIdStr, out int lastNum)) return $"P-{(lastNum + 1):D3}";
        return "P-001";
    }

    public async Task<BsonDocument?> FindExactDuplicateAsync(BsonDocument candidate)
    {
        if (_productCollection == null) return null;
        var all = await GetProductsAsync();

        var name = candidate.GetValue("ProductName", "").AsString.Replace(" ", "").ToLower();
        var art = candidate.GetValue("Art", "").AsString;

        return all.FirstOrDefault(p =>
        {
            if (p.GetValue("Art", "").AsString != art) return false;
            if (p.GetValue("ProductName", "").AsString.Replace(" ", "").ToLower() != name) return false;

            bool specsMatch = true;
            string[] checkFields = art switch
            {
                "Bogen" => new[] { "Format", "Grammatur", "Laufrichtung", "Oberfläche" },
                "Hülle" => new[] { "Hüllen Format", "Fenster", "Eigenschaft", "Grammatur" },
                "Verpackung" => new[] { "Verpackungsformat", "Boden / Deckel" },
                "Rolle" or "Folie" => new[] { "Rollenbreite", "Grammatur", "Oberfläche" },
                _ => new string[0]
            };

            foreach (var field in checkFields)
            {
                if (p.GetValue(field, "").ToString() != candidate.GetValue(field, "").ToString())
                {
                    specsMatch = false;
                    break;
                }
            }
            return specsMatch;
        });
    }

    public async Task<BsonDocument?> FindSimilarProductAsync(string name)
    {
        if (_productCollection == null) return null;
        var all = await GetProductsAsync();
        var normalizedNew = name.Replace(" ", "").ToLower();

        return all.FirstOrDefault(p =>
        {
            var existingName = p.GetValue("ProductName", "").AsString.Replace(" ", "").ToLower();
            return existingName == normalizedNew ||
                   existingName.Contains(normalizedNew) ||
                   normalizedNew.Contains(existingName);
        });
    }

    public async Task AddProductAsync(BsonDocument data)
    {
        if (_productCollection == null) return;
        var newId = await GetNextProductIdAsync();
        data["ProductId"] = newId;
        data["QR-Code-Data"] = newId;
        await _productCollection.InsertOneAsync(data);
        NotifyStateChanged();
    }

    public async Task UpdateProductFieldAsync(string productId, string fieldName, BsonValue value)
    {
        if (_productCollection == null) return;
        var filter = Builders<BsonDocument>.Filter.Eq("ProductId", productId);
        var update = Builders<BsonDocument>.Update.Set(fieldName, value);
        await _productCollection.UpdateOneAsync(filter, update);
        NotifyStateChanged();
    }

    public async Task<List<BsonDocument>> GetLagerAsync() => _lagerCollection == null ? new() : await _lagerCollection.Find(new BsonDocument()).ToListAsync();
    public async Task<List<BsonDocument>> GetProductsAsync() => _productCollection == null ? new() : await _productCollection.Find(new BsonDocument()).ToListAsync();
    public async Task<List<BsonDocument>> GetShelfPositionsAsync() => _lagerpositionCollection == null ? new() : await _lagerpositionCollection.Find(new BsonDocument()).ToListAsync();

    public async Task<string> UpdateStockAsync(string shelfId, string pId, int delta, string type)
    {
        if (_lagerpositionCollection == null || _productCollection == null) return "Fehler";
        var filter = Builders<BsonDocument>.Filter.Eq("LagerpositionsId", shelfId);
        var pos = await _lagerpositionCollection.Find(filter).FirstOrDefaultAsync();
        if (pos == null) return "Nicht gefunden";

        var existingPId = pos.GetValue("ProductId").IsBsonNull ? null : pos.GetValue("ProductId").AsString;
        if (delta > 0 && existingPId != null && existingPId != pId)
        {
            return $"Platz belegt durch {existingPId}";
        }

        var prodExists = await _productCollection.Find(Builders<BsonDocument>.Filter.Eq("ProductId", pId)).AnyAsync();
        if (!prodExists) return $"Fehler: Produkt {pId} nicht im Stamm!";

        var currentQty = pos.GetValue("Aktuelle Menge").AsInt32;
        var newQty = Math.Max(0, currentQty + delta);
        var update = Builders<BsonDocument>.Update
            .Set("ProductId", newQty <= 0 ? BsonNull.Value : (BsonValue)pId)
            .Set("Aktuelle Menge", newQty);

        await _lagerpositionCollection.UpdateOneAsync(filter, update);
        await SyncProductTotalStockAsync(pId);
        NotifyStateChanged();
        return "Erfolg";
    }

    private async Task SyncProductTotalStockAsync(string pId)
    {
        if (_lagerpositionCollection == null || _productCollection == null) return;
        var positions = await _lagerpositionCollection.Find(Builders<BsonDocument>.Filter.Eq("ProductId", pId)).ToListAsync();
        int total = positions.Sum(p => p.GetValue("Aktuelle Menge").AsInt32);

        await _productCollection.UpdateOneAsync(
            Builders<BsonDocument>.Filter.Eq("ProductId", pId),
            Builders<BsonDocument>.Update.Set("Aktuelle Menge", total)
        );
    }

    public async Task<string> MoveStockAsync(string sourceId, string targetId, int qty)
    {
        if (_lagerpositionCollection == null) return "Fehler: DB nicht bereit";
        var sourceFilter = Builders<BsonDocument>.Filter.Eq("LagerpositionsId", sourceId);
        var targetFilter = Builders<BsonDocument>.Filter.Eq("LagerpositionsId", targetId);

        var sourcePos = await _lagerpositionCollection.Find(sourceFilter).FirstOrDefaultAsync();
        var targetPos = await _lagerpositionCollection.Find(targetFilter).FirstOrDefaultAsync();

        if (sourcePos == null || targetPos == null) return "Platz nicht gefunden";
        if (sourcePos.GetValue("ProductId").IsBsonNull) return "Quellplatz leer";

        var pId = sourcePos.GetValue("ProductId").AsString;
        int currentSourceQty = sourcePos.GetValue("Aktuelle Menge").AsInt32;
        int currentTargetQty = targetPos.GetValue("Aktuelle Menge").AsInt32;

        if (currentSourceQty < qty) return $"Bestand zu niedrig ({currentSourceQty})";

        var targetExistingPId = targetPos.GetValue("ProductId").IsBsonNull ? null : targetPos.GetValue("ProductId").AsString;
        if (targetExistingPId != null && targetExistingPId != pId) return $"Zielplatz {targetId} belegt durch {targetExistingPId}";

        var sourceUpdate = Builders<BsonDocument>.Update
            .Set("Aktuelle Menge", currentSourceQty - qty)
            .Set("ProductId", (currentSourceQty - qty) <= 0 ? BsonNull.Value : (BsonValue)pId);

        var targetUpdate = Builders<BsonDocument>.Update
            .Set("Aktuelle Menge", currentTargetQty + qty)
            .Set("ProductId", pId);

        await _lagerpositionCollection.UpdateOneAsync(sourceFilter, sourceUpdate);
        await _lagerpositionCollection.UpdateOneAsync(targetFilter, targetUpdate);
        await SyncProductTotalStockAsync(pId);
        NotifyStateChanged();
        return "Erfolg";
    }

    public async Task AddEanMappingAsync(string ean, string pId, string label = "")
    {
        if (_eanCollection == null) return;
        var doc = new BsonDocument { { "EAN-Code", ean }, { "ProductId", pId }, { "Label", label } };
        await _eanCollection.InsertOneAsync(doc);
        NotifyStateChanged();
    }

    public async void UpdateValue(string v)
    {
        var result = await ResolveBarcodeAsync(v);
        LastScannedValue = result.ProductId ?? result.RawCode;
        LastScannedAt = DateTime.Now;
        NotifyStateChanged();
    }

    // --- Blockinhalt Methoden ---
    public async Task<List<BsonDocument>> GetBlockinhaltAsync()
    {
        if (_blockinhaltCollection == null) return new();
        return await _blockinhaltCollection.Find(new BsonDocument()).ToListAsync();
    }

    public async Task<string> GetNextBlockinhaltIdAsync()
    {
        if (_blockinhaltCollection == null) return "B-001";
        var last = await _blockinhaltCollection.Find(new BsonDocument())
            .Sort(Builders<BsonDocument>.Sort.Descending("BlockId"))
            .FirstOrDefaultAsync();
        if (last == null) return "B-001";
        var currentIdStr = last.GetValue("BlockId").AsString.Replace("B-", "");
        if (int.TryParse(currentIdStr, out int lastNum)) return $"B-{(lastNum + 1):D3}";
        return "B-001";
    }

    public async Task AddBlockinhaltAsync(BsonDocument data)
    {
        if (_blockinhaltCollection == null) return;
        var newId = await GetNextBlockinhaltIdAsync();
        data["BlockId"] = newId;
        await _blockinhaltCollection.InsertOneAsync(data);
        NotifyStateChanged();
    }

    public async Task UpdateBlockAsync(string blockId, BsonDocument updatedDoc)
    {
        if (_blockinhaltCollection == null) return;
        var filter = Builders<BsonDocument>.Filter.Eq("BlockId", blockId);
        // Wir entfernen die ID aus dem Update, damit MongoDB nicht versucht sie zu überschreiben
        updatedDoc.Remove("_id");
        await _blockinhaltCollection.ReplaceOneAsync(filter, updatedDoc);
        NotifyStateChanged();
    }

    private void NotifyStateChanged() => OnChange?.Invoke();
}
