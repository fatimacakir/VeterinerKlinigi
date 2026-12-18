using System.Globalization;
using System.Text.Json;
using VeterinerKlinigi.DTOs;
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
                    Description = "Belirtilen gün sayısı içinde yaklaşan aşı takvimi kayıtlarını listeler. Üyeler yalnızca kendi evcil hayvanlarının kayıtlarını görür.",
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
                    Description = "Klinikteki toplam randevu, aktif veteriner, hizmet, kayıtlı evcil hayvan ve yaklaşan aşı istatistiklerini döndürür (Admin ve Veteriner rolleri için).",
                    InputSchema = new
                    {
                        type = "object",
                        properties = new { }
                    }
                },
                new McpAracTanimi
                {
                    Name = "randevu_olustur",
                    Description = "Seçilen evcil hayvan, veteriner hekim, hizmet, tarih ve saat için 'Beklemede' durumunda yeni randevu oluşturur. Çakışma veya çalışma saati sorunu varsa nedenini açıklar.",
                    InputSchema = new
                    {
                        type = "object",
                        properties = new
                        {
                            evcilHayvanId = new { type = "integer", description = "Randevu alınacak evcil hayvanın ID değeri" },
                            veterinerId = new { type = "integer", description = "Veteriner hekim ID" },
                            hizmetId = new { type = "integer", description = "Hizmet ID" },
                            tarih = new { type = "string", description = "yyyy-MM-dd formatında randevu tarihi" },
                            saat = new { type = "string", description = "HH:mm formatında randevu saati (örnek: 14:30)" },
                            sikayetVeNot = new { type = "string", description = "İsteğe bağlı şikayet veya hekime not" }
                        },
                        required = new[] { "evcilHayvanId", "veterinerId", "hizmetId", "tarih", "saat" }
                    }
                }
            };
        }

        public async Task<McpYanit> IstegiIsleAsync(McpIstek istek, string? sahipId = null, bool adminMi = false, bool veterinerMi = false)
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

                    var sonuc = await AracCalistirAsync(aracAdi, argumanlar, sahipId, adminMi, veterinerMi);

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

        public async Task<McpAracCagriSonucu> AracCalistirAsync(string aracAdi, JsonElement? argumanlar = null, string? sahipId = null, bool adminMi = false, bool veterinerMi = false)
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

                        DateTime tarih = DateTime.Today.AddDays(1);
                        if (!string.IsNullOrWhiteSpace(tarihStr))
                        {
                            if (!DateTime.TryParseExact(tarihStr.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out tarih) &&
                                !DateTime.TryParse(tarihStr, out tarih))
                            {
                                return new McpAracCagriSonucu
                                {
                                    Basarili = false,
                                    AracAdi = aracAdi,
                                    HataMesaji = "Geçerli bir tarih giriniz (örnek: 2026-12-20)."
                                };
                            }
                        }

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
                        if (!adminMi && !veterinerMi && string.IsNullOrWhiteSpace(sahipId))
                        {
                            return new McpAracCagriSonucu
                            {
                                Basarili = false,
                                AracAdi = aracAdi,
                                HataMesaji = "Yaklaşan aşı kayıtlarını görmek için giriş yapmanız gerekmektedir."
                            };
                        }

                        var gunSayisi = IntAl(argumanlar, "gunSayisi") ?? 30;
                        string? sahipFiltresi = (adminMi || veterinerMi) ? null : sahipId;
                        var asilar = await _klinikServisi.YaklasanAsilariGetirAsync(gunSayisi, sahipFiltresi);
                        return BasariliSonuc(aracAdi, asilar);

                    case "klinik_ozeti_getir":
                        if (!adminMi && !veterinerMi)
                        {
                            return new McpAracCagriSonucu
                            {
                                Basarili = false,
                                AracAdi = aracAdi,
                                HataMesaji = "Klinik özet istatistiklerine yalnızca Admin ve Veteriner rolleri erişebilir."
                            };
                        }

                        var ozet = await _klinikServisi.KlinikOzetGetirAsync();
                        return BasariliSonuc(aracAdi, ozet);

                    case "randevu_olustur":
                        if (string.IsNullOrWhiteSpace(sahipId))
                        {
                            return new McpAracCagriSonucu
                            {
                                Basarili = false,
                                AracAdi = aracAdi,
                                HataMesaji = "Randevu oluşturmak için giriş yapmanız (kimlik doğrulama) gerekmektedir."
                            };
                        }

                        var rEvcilHayvanId = IntAl(argumanlar, "evcilHayvanId");
                        var rVeterinerId = IntAl(argumanlar, "veterinerId");
                        var rHizmetId = IntAl(argumanlar, "hizmetId");
                        var rTarihStr = StringAl(argumanlar, "tarih");
                        var rSaat = StringAl(argumanlar, "saat");
                        var rSikayetVeNot = StringAl(argumanlar, "sikayetVeNot");

                        if (!rEvcilHayvanId.HasValue || rEvcilHayvanId.Value <= 0 ||
                            !rVeterinerId.HasValue || rVeterinerId.Value <= 0 ||
                            !rHizmetId.HasValue || rHizmetId.Value <= 0 ||
                            string.IsNullOrWhiteSpace(rTarihStr) ||
                            string.IsNullOrWhiteSpace(rSaat))
                        {
                            return new McpAracCagriSonucu
                            {
                                Basarili = false,
                                AracAdi = aracAdi,
                                HataMesaji = "evcilHayvanId, veterinerId, hizmetId, tarih (yyyy-MM-dd) ve saat (HH:mm) alanları zorunludur."
                            };
                        }

                        if (!DateTime.TryParseExact(rTarihStr.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var rTarih) &&
                            !DateTime.TryParse(rTarihStr, out rTarih))
                        {
                            return new McpAracCagriSonucu
                            {
                                Basarili = false,
                                AracAdi = aracAdi,
                                HataMesaji = "Geçerli bir tarih giriniz (örnek: 2026-12-20)."
                            };
                        }

                        var dto = new RandevuOlusturDto
                        {
                            EvcilHayvanId = rEvcilHayvanId.Value,
                            VeterinerId = rVeterinerId.Value,
                            HizmetId = rHizmetId.Value,
                            Tarih = rTarih,
                            Saat = rSaat.Trim(),
                            SikayetVeNot = rSikayetVeNot
                        };

                        var olusturmaSonucu = await _klinikServisi.RandevuOlusturAsync(dto, sahipId, adminMi);
                        if (!olusturmaSonucu.Basarili)
                        {
                            return new McpAracCagriSonucu
                            {
                                Basarili = false,
                                AracAdi = aracAdi,
                                HataMesaji = olusturmaSonucu.Mesaj ?? "Randevu oluşturulamadı."
                            };
                        }

                        return BasariliSonuc(aracAdi, new
                        {
                            mesaj = olusturmaSonucu.Mesaj,
                            randevu = olusturmaSonucu.Veri
                        });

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