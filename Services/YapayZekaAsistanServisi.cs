using System.Text;
using System.Text.Json;
using VeterinerKlinigi.DTOs;
using VeterinerKlinigi.Mcp;

namespace VeterinerKlinigi.Services
{
    public class YapayZekaAsistanServisi : IYapayZekaAsistanServisi
    {
        private readonly IKlinikMcpSunucusu _mcpSunucusu;
        private readonly IKlinikServisi _klinikServisi;
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IConfiguration _configuration;

        public YapayZekaAsistanServisi(
            IKlinikMcpSunucusu mcpSunucusu,
            IKlinikServisi klinikServisi,
            IHttpClientFactory httpClientFactory,
            IConfiguration configuration)
        {
            _mcpSunucusu = mcpSunucusu;
            _klinikServisi = klinikServisi;
            _httpClientFactory = httpClientFactory;
            _configuration = configuration;
        }

        public async Task<AsistanYanitDto> SoruSorAsync(string soru, string? kullaniciId = null, bool yetkiliMi = false)
        {
            var temizSoru = soru?.Trim() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(temizSoru))
            {
                return new AsistanYanitDto
                {
                    Yanit = "Merhaba! Evcil dostunuzun bakımı, klinik hizmetlerimiz, veteriner hekimlerimiz veya müsait randevu saatleri hakkında soru sorabilirsiniz."
                };
            }

            var kucuk = temizSoru.ToLower(new System.Globalization.CultureInfo("tr-TR"));
            var kullanilanAraclar = new List<string>();
            var baglamVerileri = new StringBuilder();

            bool hizmetSorusu = IceriyorMu(kucuk, "hizmet", "ücret", "ucret", "fiyat", "kaç tl", "kac tl", "muayene", "kısırlaştırma", "kisirlastirma", "diş", "dis");
            bool veterinerSorusu = IceriyorMu(kucuk, "veteriner", "hekim", "doktor", "uzman", "cerrahi", "dahiliye", "kimler");
            bool saatSorusu = IceriyorMu(kucuk, "müsait", "musait", "saat", "randevu", "boş", "bos", "yarın", "yarin");
            bool asiSorusu = IceriyorMu(kucuk, "aşı", "asi", "kuduz", "karma", "takvim");
            bool ozetSorusu = IceriyorMu(kucuk, "özet", "ozet", "istatistik", "kaç randevu", "kac randevu", "durum", "rapor");

            // İlgili MCP araçlarını canlı çalıştır
            if (hizmetSorusu || (!veterinerSorusu && !saatSorusu && !asiSorusu && !ozetSorusu && IceriyorMu(kucuk, "klinik", "neler var")))
            {
                var sonuc = await _mcpSunucusu.AracCalistirAsync("hizmetleri_listele");
                if (sonuc.Basarili)
                {
                    kullanilanAraclar.Add("hizmetleri_listele");
                    baglamVerileri.AppendLine("### Hizmetler (MCP):");
                    baglamVerileri.AppendLine(sonuc.JsonIcerik);
                }
            }

            if (veterinerSorusu)
            {
                var sonuc = await _mcpSunucusu.AracCalistirAsync("veterinerleri_listele");
                if (sonuc.Basarili)
                {
                    kullanilanAraclar.Add("veterinerleri_listele");
                    baglamVerileri.AppendLine("### Veteriner Hekimler (MCP):");
                    baglamVerileri.AppendLine(sonuc.JsonIcerik);
                }
            }

            if (saatSorusu)
            {
                var veterinerler = await _klinikServisi.VeterinerleriGetirAsync(sadeceAktif: true);
                var ilkVetId = veterinerler.FirstOrDefault()?.Id ?? 1;
                var hizmetler = await _klinikServisi.HizmetleriGetirAsync();
                var ilkHizmetId = hizmetler.FirstOrDefault()?.Id ?? 1;

                var argJson = JsonSerializer.SerializeToElement(new
                {
                    veterinerId = ilkVetId,
                    hizmetId = ilkHizmetId,
                    tarih = DateTime.Today.AddDays(1).ToString("yyyy-MM-dd")
                });

                var sonuc = await _mcpSunucusu.AracCalistirAsync("musait_saatleri_getir", argJson);
                if (sonuc.Basarili)
                {
                    kullanilanAraclar.Add("musait_saatleri_getir");
                    baglamVerileri.AppendLine("### Yarınki Örnek Müsait Saatler (MCP):");
                    baglamVerileri.AppendLine(sonuc.JsonIcerik);
                }
            }

            if (asiSorusu && (yetkiliMi || !string.IsNullOrEmpty(kullaniciId)))
            {
                var sonuc = await _mcpSunucusu.AracCalistirAsync(
                    "yaklasan_asilari_getir",
                    null,
                    kullaniciId,
                    adminMi: yetkiliMi,
                    veterinerMi: yetkiliMi);

                if (sonuc.Basarili)
                {
                    kullanilanAraclar.Add("yaklasan_asilari_getir");
                    baglamVerileri.AppendLine("### Yaklaşan Aşılar (MCP):");
                    baglamVerileri.AppendLine(sonuc.JsonIcerik);
                }
            }

            if (ozetSorusu && yetkiliMi)
            {
                var sonuc = await _mcpSunucusu.AracCalistirAsync(
                    "klinik_ozeti_getir",
                    null,
                    kullaniciId,
                    adminMi: yetkiliMi,
                    veterinerMi: yetkiliMi);

                if (sonuc.Basarili)
                {
                    kullanilanAraclar.Add("klinik_ozeti_getir");
                    baglamVerileri.AppendLine("### Klinik Özeti (MCP):");
                    baglamVerileri.AppendLine(sonuc.JsonIcerik);
                }
            }

            // Gemini API anahtarı tanımlıysa gerçek LLM yanıtı üret
            var apiKey = _configuration["Gemini:ApiKey"];
            if (!string.IsNullOrWhiteSpace(apiKey))
            {
                var geminiYanit = await GeminiyeSorAsync(apiKey, temizSoru, baglamVerileri.ToString());
                if (!string.IsNullOrWhiteSpace(geminiYanit))
                {
                    return new AsistanYanitDto
                    {
                        Yanit = geminiYanit,
                        KullanilanMcpAraclari = kullanilanAraclar,
                        KaynakModu = "Gemini API + MCP"
                    };
                }
            }

            // API anahtarı yoksa yerel akıllı asistan + canlı MCP verileriyle yanıt üret
            var yerelYanit = await YerelYanitOlusturAsync(kucuk, kullanilanAraclar, kullaniciId, yetkiliMi);
            return new AsistanYanitDto
            {
                Yanit = yerelYanit,
                KullanilanMcpAraclari = kullanilanAraclar,
                KaynakModu = "Yerel Akıllı Asistan + MCP"
            };
        }

        private async Task<string?> GeminiyeSorAsync(string apiKey, string soru, string mcpBaglami)
        {
            try
            {
                var model = _configuration["Gemini:Model"] ?? "gemini-2.5-flash";
                var url = $"https://generativelanguage.googleapis.com/v1beta/models/{model}:generateContent?key={apiKey}";

                var sistemTalimati =
                    "Sen Veteriner Kliniği Yönetim Sistemi'nin yapay zeka asistanısın. " +
                    "Türkçe, net, empatik ve bilgilendirici yanıtlar ver. " +
                    "Klinik verileri için aşağıda MCP sunucusundan gelen canlı JSON verilerini esas al; veri yoksa uydurma. " +
                    "Sağlık/belirti sorularında kesin tıbbi teşhis koyma, genel ilk bakım bilgisi ver ve gerekirse veteriner muayenesi öner.\n\n" +
                    (string.IsNullOrWhiteSpace(mcpBaglami) ? "MCP Bağlamı: Bu soru için klinik aracı çağrılmadı." : mcpBaglami);

                var payload = new
                {
                    contents = new[]
                    {
                        new
                        {
                            role = "user",
                            parts = new[]
                            {
                                new { text = sistemTalimati + "\n\nKullanıcı Sorusu: " + soru }
                            }
                        }
                    }
                };

                var client = _httpClientFactory.CreateClient();
                client.Timeout = TimeSpan.FromSeconds(20);

                var content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");
                var response = await client.PostAsync(url, content);
                if (!response.IsSuccessStatusCode) return null;

                var json = await response.Content.ReadAsStringAsync();
                using var doc = JsonDocument.Parse(json);

                if (doc.RootElement.TryGetProperty("candidates", out var candidates) && candidates.GetArrayLength() > 0)
                {
                    var text = candidates[0]
                        .GetProperty("content")
                        .GetProperty("parts")[0]
                        .GetProperty("text")
                        .GetString();

                    return text?.Trim();
                }
            }
            catch
            {
                // Bağlantı veya kota hatasında sessizce yerel moda düşer
            }

            return null;
        }

        private async Task<string> YerelYanitOlusturAsync(string kucukSoru, List<string> kullanilanAraclar, string? kullaniciId, bool yetkiliMi)
        {
            var sb = new StringBuilder();

            if (kullanilanAraclar.Contains("hizmetleri_listele"))
            {
                var hizmetler = await _klinikServisi.HizmetleriGetirAsync();
                sb.AppendLine("Kliniğimizde sunulan güncel hizmetler ve ücretler:");
                foreach (var h in hizmetler)
                {
                    sb.AppendLine($"• {h.Ad}: {h.Ucret:N0} TL ({h.SureDakika} dk)");
                }
                sb.AppendLine();
            }

            if (kullanilanAraclar.Contains("veterinerleri_listele"))
            {
                var veterinerler = await _klinikServisi.VeterinerleriGetirAsync(sadeceAktif: true);
                sb.AppendLine("Aktif veteriner hekim kadromuz:");
                foreach (var v in veterinerler)
                {
                    sb.AppendLine($"• {v.AdSoyad} — {v.UzmanlikAlani} (Çalışma: {v.CalismaBaslangic}-{v.CalismaBitis})");
                }
                sb.AppendLine();
            }

            if (kullanilanAraclar.Contains("musait_saatleri_getir"))
            {
                var veterinerler = await _klinikServisi.VeterinerleriGetirAsync(sadeceAktif: true);
                var ilkVet = veterinerler.FirstOrDefault();
                var hizmetler = await _klinikServisi.HizmetleriGetirAsync();
                var ilkHizmet = hizmetler.FirstOrDefault();

                if (ilkVet != null && ilkHizmet != null)
                {
                    var yarin = DateTime.Today.AddDays(1);
                    var musait = await _klinikServisi.MusaitSaatleriGetirAsync(ilkVet.Id, ilkHizmet.Id, yarin);
                    if (musait.Basarili && musait.Veri != null)
                    {
                        var saatler = musait.Veri.MusaitSaatler.Take(8).ToList();
                        sb.AppendLine($"{yarin:dd.MM.yyyy} tarihi için {musait.Veri.VeterinerAdSoyad} ({musait.Veri.HizmetAdi}) örnek müsait saatleri:");
                        sb.AppendLine(saatler.Count > 0 ? string.Join(", ", saatler) : "Bu tarih için uygun saat bulunamadı.");
                        sb.AppendLine("Detaylı randevu almak için üst menüdeki Randevularım > Randevu Al ekranını kullanabilirsiniz.");
                        sb.AppendLine();
                    }
                }
            }

            if (kullanilanAraclar.Contains("yaklasan_asilari_getir"))
            {
                var asilar = await _klinikServisi.YaklasanAsilariGetirAsync(30, yetkiliMi ? null : kullaniciId);
                if (asilar.Count > 0)
                {
                    sb.AppendLine("Önümüzdeki 30 gün içindeki yaklaşan aşı kayıtları:");
                    foreach (var a in asilar)
                    {
                        sb.AppendLine($"• {a.EvcilHayvanAdi} — {a.AsiAdi} (Sonraki doz: {a.SonrakiDozTarihi:dd.MM.yyyy})");
                    }
                }
                else
                {
                    sb.AppendLine("Önümüzdeki 30 gün için kayıtlı yaklaşan aşı bulunmuyor.");
                }
                sb.AppendLine();
            }
            else if (!yetkiliMi && string.IsNullOrEmpty(kullaniciId) && IceriyorMu(kucukSoru, "aşı", "asi", "kuduz", "karma", "takvim"))
            {
                sb.AppendLine("Evcil dostunuza ait yaklaşan aşı kayıtlarını görüntülemek için lütfen giriş yapınız.");
                sb.AppendLine();
            }

            if (kullanilanAraclar.Contains("klinik_ozeti_getir"))
            {
                var ozet = await _klinikServisi.KlinikOzetGetirAsync();
                sb.AppendLine("Kliniğin güncel genel özeti:");
                sb.AppendLine($"• Aktif Veteriner: {ozet.AktifVeterinerSayisi} | Sunulan Hizmet: {ozet.HizmetSayisi}");
                sb.AppendLine($"• Kayıtlı Evcil Hayvan: {ozet.KayitliEvcilHayvanSayisi} | Yaklaşan Aşı (30 gün): {ozet.YaklasanAsiSayisi}");
                sb.AppendLine($"• Randevular: Toplam {ozet.ToplamRandevu} (Bekleyen: {ozet.BekleyenRandevu}, Onaylanan: {ozet.OnaylananRandevu}, Tamamlanan: {ozet.TamamlananRandevu})");
                sb.AppendLine();
            }
            else if (!yetkiliMi && IceriyorMu(kucukSoru, "özet", "ozet", "istatistik", "kaç randevu", "kac randevu", "rapor"))
            {
                sb.AppendLine("Klinik özet istatistiklerini yalnızca Admin ve Veteriner rolleri görüntüleyebilir.");
                sb.AppendLine();
            }

            // Evcil hayvan bakım ve belirti rehberliği
            if (IceriyorMu(kucukSoru, "yemek yemiyor", "iştahsız", "istahsiz", "kusma", "kusuyor", "ishal", "halsiz", "ateş", "ates", "hasta", "ne yapmalıyım", "ne yapmaliyim"))
            {
                sb.AppendLine("Evcil dostunuzda iştahsızlık, halsizlik, kusma veya ishal gibi belirtiler 24 saatten uzun sürüyorsa mutlaka fiziksel muayene gerekir.");
                sb.AppendLine("• Taze suya kesintisiz erişimi olduğundan emin olun.");
                sb.AppendLine("• Kendi başınıza insan ilacı kesinlikle vermeyin.");
                sb.AppendLine("• Şiddetli halsizlik, kanlı kusma/ishal veya solunum güçlüğü varsa vakit kaybetmeden kliniğimize başvurun.");
                sb.AppendLine();
            }
            else if (IceriyorMu(kucukSoru, "mama", "beslenme", "kaç öğün", "kac ogun", "bakım", "bakim", "tüy", "tuy"))
            {
                sb.AppendLine("Temel evcil hayvan bakım önerileri:");
                sb.AppendLine("• Yavru kedi ve köpekler yaşa uygun yüksek proteinli mamalarla günde 3-4 küçük öğün, yetişkinler ise 2 öğün beslenmelidir.");
                sb.AppendLine("• Düzenli iç/dış parazit uygulaması ve yıllık karma/kuduz aşıları ihmal edilmemelidir.");
                sb.AppendLine("• Tüy sağlığı için haftada en az 2-3 kez tarama yapılması önerilir.");
                sb.AppendLine();
            }

            if (sb.Length == 0)
            {
                sb.AppendLine("Size şu konularda canlı klinik verileriyle yardımcı olabilirim:");
                sb.AppendLine("• Hizmet listesi ve ücretler (örn. \"Hizmet ücretleri neler?\")");
                sb.AppendLine("• Veteriner hekimler ve uzmanlık alanları (örn. \"Cerrahi uzmanları kimler?\")");
                sb.AppendLine("• Yarın için müsait randevu saatleri (örn. \"Yarın müsait saatler neler?\")");
                sb.AppendLine("• Yaklaşan aşı takvimi ve klinik özeti");
                sb.AppendLine("• Temel kedi/köpek bakım ve beslenme soruları");
            }

            return sb.ToString().Trim();
        }

        private static bool IceriyorMu(string metin, params string[] kelimeler)
        {
            return kelimeler.Any(k => metin.Contains(k, StringComparison.OrdinalIgnoreCase));
        }
    }
}