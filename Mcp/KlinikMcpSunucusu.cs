using System.Text.Json;
using VeterinerKlinigi.Services;

namespace VeterinerKlinigi.Mcp
{
    public class KlinikMcpSunucusu : IKlinikMcpSunucusu
    {
        private readonly IKlinikServisi _klinikServisi;
        private static readonly JsonSerializerOptions JsonAyarlari = new()
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            WriteIndented = true
        };

        public KlinikMcpSunucusu(IKlinikServisi klinikServisi)
        {
            _klinikServisi = klinikServisi;
        }

        public List<McpAracTanimi> AraclariListele()
        {
            return new List<McpAracTanimi>
            {
                new McpAracTanimi
                {
                    Name = "hizmetleri_listele",
                    Description = "Klinikte sunulan veteriner hizmetlerini, sürelerini ve ücretlerini listeler. İsteğe bağlı arama ve ücret filtresi uygulanabilir.",
                    InputSchema = new
                    {
                        type = "object",
                        properties = new
                        {
                            arama = new { type = "string", description = "Hizmet adı veya açıklamasında aranacak kelime" },
                            minUcret = new { type = "number", description = "Minimum ücret (TL)" },
                            maxUcret = new { type = "number", description = "Maksimum ücret (TL)" }
                        }
                    }
                },
                new McpAracTanimi
                {
                    Name = "veterinerleri_listele",
                    Description = "Klinikteki aktif veteriner hekimleri, uzmanlık alanlarını, çalışma saatlerini ve verdikleri hizmetleri listeler.",
                    InputSchema = new
                    {
                        type = "object",
                        properties = new
                        {
                            uzmanlik = new { type = "string", description = "Uzmanlık alanı veya hekim adı filtresi" },
                            hizmetId = new { type = "integer", description = "Belirli bir hizmeti veren hekimler için hizmet ID" }
                        }
                    }
                },
                new McpAracTanimi
                {
                    Name = "musait_saatleri_getir",
                    Description = "Belirli bir veteriner hekim, hizmet ve tarih için uygun randevu saatlerini hesaplar.",
                    InputSchema = new
                    {
                        type = "object",
                        properties = new
                        {
                            veterinerId = new { type = "integer", description = "Veteriner hekim ID (varsayılan: 1)" },
                            hizmetId = new { type = "integer", description = "Hizmet ID (varsayılan: 1)" },
                            tarih = new { type = "string", description = "yyyy-MM-dd formatında tarih (varsayılan: yarın)" }
                        }
                    }
                },
                new McpAracTanimi
                {
                    Name = "yaklasan_asilari_getir",
                    Description = "Belirtilen gün sayısı içinde yaklaşan aşı takvimi kayıtlarını listeler.",
                    InputSchema = new
                    {
                        type = "object",
                        properties = new
                        {
                            gunSayisi = new { type = "integer", description = "Kaç gün sonrasına kadar kontrol edileceği (varsayılan: 30)" }
                        }
                    }
                },
                new McpAracTanimi
                {
                    Name = "klinik_ozeti_getir",
                    Description = "Klinikteki toplam randevu, aktif veteriner, hizmet, kayıtlı evcil hayvan ve yaklaşan aşı istatistiklerini döndürür.",
                    InputSchema = new
                    {
                        type = "object",
                        properties = new { }
                    }
                }
            };
        }

        public async Task<McpYanit> IstegiIsleAsync(McpIstek istek)
        {
            if (string.IsNullOrWhiteSpace(istek.Method))
            {
                return HataOlustur(istek.Id, -32600, "Geçersiz JSON-RPC isteği: method alanı zorunludur.");
            }

            switch (istek.Method)
            {
                case "initialize":
                    return new McpYanit
                    {
                        Id = istek.Id,
                        Result = new
                        {
                            protocolVersion = "2024-11-05",
                            serverInfo = new
                            {
                                name = "VeterinerKlinigi-MCP",
                                version = "1.0.0"
                            },
                            capabilities = new
                            {
                                tools = new { listChanged = false }
                            }
                        }
                    };

                case "ping":
                    return new McpYanit { Id = istek.Id, Result = new { } };

                case "tools/list":
                    return new McpYanit
                    {
                        Id = istek.Id,
                        Result = new { tools = AraclariListele() }
                    };

                case "tools/call":
                    if (!istek.Params.HasValue || istek.Params.Value.ValueKind != JsonValueKind.Object)
                    {
                        return HataOlustur(istek.Id, -32602, "tools/call için params nesnesi gereklidir.");
                    }

                    if (!istek.Params.Value.TryGetProperty("name", out var nameProp) || string.IsNullOrWhiteSpace(nameProp.GetString()))
                    {
                        return HataOlustur(istek.Id, -32602, "Çalıştırılacak araç adı (name) belirtilmedi.");
                    }

                    var aracAdi = nameProp.GetString()!;
                    JsonElement? argumanlar = istek.Params.Value.TryGetProperty("arguments", out var argsProp)
                        ? argsProp
                        : null;

                    var sonuc = await AracCalistirAsync(aracAdi, argumanlar);

                    return new McpYanit
                    {
                        Id = istek.Id,
                        Result = new
                        {
                            content = new[]
                            {
                                new
                                {
                                    type = "text",
                                    text = sonuc.Basarili ? sonuc.JsonIcerik : (sonuc.HataMesaji ?? "Araç çalıştırılamadı.")
                                }
                            },
                            isError = !sonuc.Basarili
                        }
                    };

                default:
                    return HataOlustur(istek.Id, -32601, $"Desteklenmeyen MCP metodu: {istek.Method}");
            }
        }

        public async Task<McpAracCagriSonucu> AracCalistirAsync(string aracAdi, JsonElement? argumanlar = null, string? sahipId = null)
        {
            try
            {
                switch (aracAdi)
                {
                    case "hizmetleri_listele":
                        var arama = StringAl(argumanlar, "arama");
                        var minUcret = DecimalAl(argumanlar, "minUcret");
                        var maxUcret = DecimalAl(argumanlar, "maxUcret");
                        var hizmetler = await _klinikServisi.HizmetleriGetirAsync(arama, minUcret, maxUcret);
                        return BasariliSonuc(aracAdi, hizmetler);

                    case "veterinerleri_listele":
                        var uzmanlik = StringAl(argumanlar, "uzmanlik");
                        var hizmetId = IntAl(argumanlar, "hizmetId");
                        var veterinerler = await _klinikServisi.VeterinerleriGetirAsync(uzmanlik, hizmetId, true);
                        return BasariliSonuc(aracAdi, veterinerler);

                    case "musait_saatleri_getir":
                        var vetId = IntAl(argumanlar, "veterinerId") ?? 1;
                        var hizId = IntAl(argumanlar, "hizmetId") ?? 1;
                        var tarihStr = StringAl(argumanlar, "tarih");
                        DateTime tarih = DateTime.TryParse(tarihStr, out var parsed) ? parsed : DateTime.Today.AddDays(1);

                        var saatSonuc = await _klinikServisi.MusaitSaatleriGetirAsync(vetId, hizId, tarih);
                        if (!saatSonuc.Basarili)
                        {
                            return new McpAracCagriSonucu
                            {
                                Basarili = false,
                                AracAdi = aracAdi,
                                HataMesaji = saatSonuc.Mesaj
                            };
                        }
                        return BasariliSonuc(aracAdi, saatSonuc.Veri);

                    case "yaklasan_asilari_getir":
                        var gunSayisi = IntAl(argumanlar, "gunSayisi") ?? 30;
                        var asilar = await _klinikServisi.YaklasanAsilariGetirAsync(gunSayisi, sahipId);
                        return BasariliSonuc(aracAdi, asilar);

                    case "klinik_ozeti_getir":
                        var ozet = await _klinikServisi.KlinikOzetGetirAsync();
                        return BasariliSonuc(aracAdi, ozet);

                    default:
                        return new McpAracCagriSonucu
                        {
                            Basarili = false,
                            AracAdi = aracAdi,
                            HataMesaji = $"Bilinmeyen MCP aracı: {aracAdi}"
                        };
                }
            }
            catch (Exception ex)
            {
                return new McpAracCagriSonucu
                {
                    Basarili = false,
                    AracAdi = aracAdi,
                    HataMesaji = $"Araç çalıştırılırken hata oluştu: {ex.Message}"
                };
            }
        }

        private static McpAracCagriSonucu BasariliSonuc(string aracAdi, object? veri)
        {
            return new McpAracCagriSonucu
            {
                Basarili = true,
                AracAdi = aracAdi,
                JsonIcerik = JsonSerializer.Serialize(veri, JsonAyarlari)
            };
        }

        private static McpYanit HataOlustur(object? id, int kod, string mesaj)
        {
            return new McpYanit
            {
                Id = id,
                Error = new McpHata { Code = kod, Message = mesaj }
            };
        }

        private static string? StringAl(JsonElement? element, string ad)
        {
            if (element.HasValue && element.Value.ValueKind == JsonValueKind.Object &&
                element.Value.TryGetProperty(ad, out var prop) && prop.ValueKind == JsonValueKind.String)
            {
                return prop.GetString();
            }
            return null;
        }

        private static int? IntAl(JsonElement? element, string ad)
        {
            if (element.HasValue && element.Value.ValueKind == JsonValueKind.Object &&
                element.Value.TryGetProperty(ad, out var prop))
            {
                if (prop.ValueKind == JsonValueKind.Number && prop.TryGetInt32(out var val)) return val;
                if (prop.ValueKind == JsonValueKind.String && int.TryParse(prop.GetString(), out var strVal)) return strVal;
            }
            return null;
        }

        private static decimal? DecimalAl(JsonElement? element, string ad)
        {
            if (element.HasValue && element.Value.ValueKind == JsonValueKind.Object &&
                element.Value.TryGetProperty(ad, out var prop))
            {
                if (prop.ValueKind == JsonValueKind.Number && prop.TryGetDecimal(out var val)) return val;
                if (prop.ValueKind == JsonValueKind.String && decimal.TryParse(prop.GetString(), out var strVal)) return strVal;
            }
            return null;
        }
    }
}