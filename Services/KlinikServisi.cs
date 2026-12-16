using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.DTOs;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Services
{
    public class KlinikServisi : IKlinikServisi
    {
        private readonly AppDbContext _context;

        public KlinikServisi(AppDbContext context)
        {
            _context = context;
        }

        public async Task<List<HizmetDto>> HizmetleriGetirAsync(string? arama = null, decimal? minUcret = null, decimal? maxUcret = null)
        {
            var hizmetler = await _context.Hizmetler
                .AsNoTracking()
                .ToListAsync();

            var sorgu = hizmetler.AsEnumerable();

            if (!string.IsNullOrWhiteSpace(arama))
            {
                var metin = arama.Trim();
                sorgu = sorgu.Where(h =>
                    h.Ad.Contains(metin, StringComparison.OrdinalIgnoreCase) ||
                    (h.Aciklama != null && h.Aciklama.Contains(metin, StringComparison.OrdinalIgnoreCase)));
            }

            if (minUcret.HasValue)
            {
                sorgu = sorgu.Where(h => h.Ucret >= minUcret.Value);
            }

            if (maxUcret.HasValue)
            {
                sorgu = sorgu.Where(h => h.Ucret <= maxUcret.Value);
            }

            return sorgu
                .OrderBy(h => h.Ucret)
                .Select(h => new HizmetDto
                {
                    Id = h.Id,
                    Ad = h.Ad,
                    Aciklama = h.Aciklama,
                    Ucret = h.Ucret,
                    SureDakika = h.SureDakika
                })
                .ToList();
        }

        public async Task<HizmetDto?> HizmetDetayGetirAsync(int id)
        {
            var h = await _context.Hizmetler.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
            if (h == null) return null;

            return new HizmetDto
            {
                Id = h.Id,
                Ad = h.Ad,
                Aciklama = h.Aciklama,
                Ucret = h.Ucret,
                SureDakika = h.SureDakika
            };
        }

        public async Task<List<VeterinerDto>> VeterinerleriGetirAsync(string? uzmanlik = null, int? hizmetId = null, bool? sadeceAktif = true)
        {
            var sorgu = _context.Veterinerler
                .AsNoTracking()
                .Include(v => v.VeterinerHizmetler)
                .ThenInclude(vh => vh.Hizmet)
                .AsQueryable();

            if (sadeceAktif == true)
            {
                sorgu = sorgu.Where(v => v.AktifMi);
            }

            if (hizmetId.HasValue)
            {
                sorgu = sorgu.Where(v => v.VeterinerHizmetler.Any(vh => vh.HizmetId == hizmetId.Value));
            }

            var liste = await sorgu.OrderBy(v => v.AdSoyad).ToListAsync();

            if (!string.IsNullOrWhiteSpace(uzmanlik))
            {
                var aranan = uzmanlik.Trim();
                liste = liste.Where(v =>
                    v.UzmanlikAlani.Contains(aranan, StringComparison.OrdinalIgnoreCase) ||
                    v.AdSoyad.Contains(aranan, StringComparison.OrdinalIgnoreCase)).ToList();
            }

            return liste.Select(v => new VeterinerDto
            {
                Id = v.Id,
                AdSoyad = v.AdSoyad,
                UzmanlikAlani = v.UzmanlikAlani,
                CalismaBaslangic = v.CalismaBaslangicSaati.ToString(@"hh\:mm"),
                CalismaBitis = v.CalismaBitisSaati.ToString(@"hh\:mm"),
                AktifMi = v.AktifMi,
                VerdigiHizmetler = v.VeterinerHizmetler
                    .Where(vh => vh.Hizmet != null)
                    .Select(vh => vh.Hizmet!.Ad)
                    .ToList()
            }).ToList();
        }

        public async Task<VeterinerDto?> VeterinerDetayGetirAsync(int id)
        {
            var v = await _context.Veterinerler
                .AsNoTracking()
                .Include(x => x.VeterinerHizmetler)
                .ThenInclude(vh => vh.Hizmet)
                .FirstOrDefaultAsync(x => x.Id == id);

            if (v == null) return null;

            return new VeterinerDto
            {
                Id = v.Id,
                AdSoyad = v.AdSoyad,
                UzmanlikAlani = v.UzmanlikAlani,
                CalismaBaslangic = v.CalismaBaslangicSaati.ToString(@"hh\:mm"),
                CalismaBitis = v.CalismaBitisSaati.ToString(@"hh\:mm"),
                AktifMi = v.AktifMi,
                VerdigiHizmetler = v.VeterinerHizmetler
                    .Where(vh => vh.Hizmet != null)
                    .Select(vh => vh.Hizmet!.Ad)
                    .ToList()
            };
        }

        public async Task<IslemSonucuDto<MusaitSaatlerDto>> MusaitSaatleriGetirAsync(int veterinerId, int hizmetId, DateTime tarih)
        {
            var veteriner = await _context.Veterinerler
                .AsNoTracking()
                .Include(v => v.VeterinerHizmetler)
                .FirstOrDefaultAsync(v => v.Id == veterinerId && v.AktifMi);

            if (veteriner == null)
            {
                return new IslemSonucuDto<MusaitSaatlerDto> { Basarili = false, Mesaj = "Aktif veteriner hekim bulunamadı." };
            }

            var hizmet = await _context.Hizmetler.AsNoTracking().FirstOrDefaultAsync(h => h.Id == hizmetId);
            if (hizmet == null)
            {
                return new IslemSonucuDto<MusaitSaatlerDto> { Basarili = false, Mesaj = "Hizmet bulunamadı." };
            }

            if (!veteriner.VeterinerHizmetler.Any(vh => vh.HizmetId == hizmetId))
            {
                return new IslemSonucuDto<MusaitSaatlerDto> { Basarili = false, Mesaj = "Seçilen veteriner hekim bu hizmeti vermemektedir." };
            }

            DateTime gunBaslangic = tarih.Date;
            DateTime gunBitis = gunBaslangic.AddDays(1);

            var mevcutRandevular = await _context.Randevular
                .AsNoTracking()
                .Include(r => r.Hizmet)
                .Where(r => r.VeterinerId == veterinerId &&
                            r.RandevuTarihi >= gunBaslangic &&
                            r.RandevuTarihi < gunBitis &&
                            r.Durum != RandevuDurumu.IptalEdildi &&
                            r.Durum != RandevuDurumu.Reddedildi)
                .ToListAsync();

            var musaitSaatler = new List<string>();
            var adaySaat = veteriner.CalismaBaslangicSaati;
            var sure = TimeSpan.FromMinutes(hizmet.SureDakika);

            while (adaySaat.Add(sure) <= veteriner.CalismaBitisSaati)
            {
                DateTime adayBaslangic = gunBaslangic.Add(adaySaat);
                DateTime adayBitis = adayBaslangic.Add(sure);

                if (adayBaslangic > DateTime.Now)
                {
                    bool cakismaVarMi = mevcutRandevular.Any(r =>
                    {
                        int mevcutSure = r.Hizmet != null ? r.Hizmet.SureDakika : 30;
                        DateTime mevcutBaslangic = r.RandevuTarihi;
                        DateTime mevcutBitis = r.RandevuTarihi.AddMinutes(mevcutSure);
                        return adayBaslangic < mevcutBitis && adayBitis > mevcutBaslangic;
                    });

                    if (!cakismaVarMi)
                    {
                        musaitSaatler.Add(adaySaat.ToString(@"hh\:mm"));
                    }
                }

                adaySaat = adaySaat.Add(TimeSpan.FromMinutes(30));
            }

            return new IslemSonucuDto<MusaitSaatlerDto>
            {
                Basarili = true,
                Veri = new MusaitSaatlerDto
                {
                    VeterinerId = veteriner.Id,
                    VeterinerAdSoyad = veteriner.AdSoyad,
                    HizmetId = hizmet.Id,
                    HizmetAdi = hizmet.Ad,
                    Tarih = gunBaslangic.ToString("yyyy-MM-dd"),
                    MusaitSaatler = musaitSaatler
                }
            };
        }

        public async Task<List<RandevuDto>> RandevulariGetirAsync(
            DateTime? baslangic = null,
            DateTime? bitis = null,
            RandevuDurumu? durum = null,
            int? veterinerId = null,
            string? sahipId = null)
        {
            var sorgu = _context.Randevular
                .AsNoTracking()
                .Include(r => r.EvcilHayvan)
                .Include(r => r.Veteriner)
                .Include(r => r.Hizmet)
                .AsQueryable();

            if (baslangic.HasValue)
            {
                sorgu = sorgu.Where(r => r.RandevuTarihi >= baslangic.Value.Date);
            }

            if (bitis.HasValue)
            {
                sorgu = sorgu.Where(r => r.RandevuTarihi < bitis.Value.Date.AddDays(1));
            }

            if (durum.HasValue)
            {
                sorgu = sorgu.Where(r => r.Durum == durum.Value);
            }

            if (veterinerId.HasValue)
            {
                sorgu = sorgu.Where(r => r.VeterinerId == veterinerId.Value);
            }

            if (!string.IsNullOrEmpty(sahipId))
            {
                sorgu = sorgu.Where(r => r.EvcilHayvan != null && r.EvcilHayvan.SahipId == sahipId);
            }

            var kullaniciAdlari = await _context.Users
                .AsNoTracking()
                .ToDictionaryAsync(u => u.Id, u => u.AdSoyad);

            var randevular = await sorgu
                .OrderByDescending(r => r.RandevuTarihi)
                .ToListAsync();

            return randevular.Select(r => new RandevuDto
            {
                Id = r.Id,
                EvcilHayvanId = r.EvcilHayvanId,
                EvcilHayvanAdi = r.EvcilHayvan?.Ad ?? string.Empty,
                EvcilHayvanTuru = r.EvcilHayvan?.Tur ?? string.Empty,
                SahipAdSoyad = (r.EvcilHayvan != null && kullaniciAdlari.TryGetValue(r.EvcilHayvan.SahipId, out var ad)) ? ad : string.Empty,
                VeterinerId = r.VeterinerId,
                VeterinerAdSoyad = r.Veteriner?.AdSoyad ?? string.Empty,
                HizmetId = r.HizmetId,
                HizmetAdi = r.Hizmet?.Ad ?? string.Empty,
                HizmetUcreti = r.Hizmet?.Ucret ?? 0,
                SureDakika = r.Hizmet?.SureDakika ?? 30,
                RandevuTarihi = r.RandevuTarihi,
                Durum = r.Durum.ToString(),
                SikayetVeNot = r.SikayetVeNot,
                MuayeneNotu = r.MuayeneNotu
            }).ToList();
        }

        public async Task<IslemSonucuDto<RandevuDto>> RandevuOlusturAsync(RandevuOlusturDto dto, string kullaniciId, bool adminMi = false)
        {
            if (!TimeSpan.TryParse(dto.Saat, out TimeSpan secilenSaat))
            {
                return new IslemSonucuDto<RandevuDto> { Basarili = false, HataAlani = "Saat", Mesaj = "Geçerli bir saat seçiniz." };
            }

            DateTime randevuTarihi = dto.Tarih.Date.Add(secilenSaat);
            if (randevuTarihi <= DateTime.Now)
            {
                return new IslemSonucuDto<RandevuDto> { Basarili = false, HataAlani = "Tarih", Mesaj = "Geçmiş bir tarih veya saat için randevu alınamaz." };
            }

            var hayvan = await _context.EvcilHayvanlar.FindAsync(dto.EvcilHayvanId);
            if (hayvan == null || (!adminMi && hayvan.SahipId != kullaniciId))
            {
                return new IslemSonucuDto<RandevuDto> { Basarili = false, HataAlani = "EvcilHayvanId", Mesaj = "Seçilen evcil hayvan bulunamadı veya bu işlem için yetkiniz yok." };
            }

            var veteriner = await _context.Veterinerler.FirstOrDefaultAsync(v => v.Id == dto.VeterinerId && v.AktifMi);
            if (veteriner == null)
            {
                return new IslemSonucuDto<RandevuDto> { Basarili = false, HataAlani = "VeterinerId", Mesaj = "Seçilen veteriner hekim aktif değil veya bulunamadı." };
            }

            var hizmet = await _context.Hizmetler.FindAsync(dto.HizmetId);
            if (hizmet == null)
            {
                return new IslemSonucuDto<RandevuDto> { Basarili = false, HataAlani = "HizmetId", Mesaj = "Seçilen hizmet bulunamadı." };
            }

            bool hizmetVerebilirMi = await _context.VeterinerHizmetler
                .AnyAsync(vh => vh.VeterinerId == dto.VeterinerId && vh.HizmetId == dto.HizmetId);

            if (!hizmetVerebilirMi)
            {
                return new IslemSonucuDto<RandevuDto> { Basarili = false, HataAlani = "VeterinerId", Mesaj = "Seçilen veteriner hekim bu hizmeti vermemektedir." };
            }

            TimeSpan bitisSaati = secilenSaat.Add(TimeSpan.FromMinutes(hizmet.SureDakika));
            if (secilenSaat < veteriner.CalismaBaslangicSaati || bitisSaati > veteriner.CalismaBitisSaati)
            {
                return new IslemSonucuDto<RandevuDto>
                {
                    Basarili = false,
                    HataAlani = "Saat",
                    Mesaj = $"Seçilen hizmet süresiyle birlikte randevu, hekimin çalışma saatleri ({veteriner.CalismaBaslangicSaati:hh\\:mm} - {veteriner.CalismaBitisSaati:hh\\:mm}) dışına taşmaktadır."
                };
            }

            DateTime yeniBaslangic = randevuTarihi;
            DateTime yeniBitis = randevuTarihi.AddMinutes(hizmet.SureDakika);
            DateTime gunBaslangic = randevuTarihi.Date;
            DateTime gunBitis = gunBaslangic.AddDays(1);

            var gununRandevulari = await _context.Randevular
                .Include(r => r.Hizmet)
                .Where(r => r.VeterinerId == dto.VeterinerId &&
                            r.RandevuTarihi >= gunBaslangic &&
                            r.RandevuTarihi < gunBitis &&
                            r.Durum != RandevuDurumu.IptalEdildi &&
                            r.Durum != RandevuDurumu.Reddedildi)
                .ToListAsync();

            bool cakismaVarMi = gununRandevulari.Any(r =>
            {
                int mevcutSure = r.Hizmet != null ? r.Hizmet.SureDakika : 30;
                DateTime mevcutBaslangic = r.RandevuTarihi;
                DateTime mevcutBitis = r.RandevuTarihi.AddMinutes(mevcutSure);
                return yeniBaslangic < mevcutBitis && yeniBitis > mevcutBaslangic;
            });

            if (cakismaVarMi)
            {
                return new IslemSonucuDto<RandevuDto> { Basarili = false, HataAlani = "Saat", Mesaj = "Seçilen veteriner hekimin bu saat aralığında devam eden başka bir randevusu bulunmaktadır." };
            }

            var yeniRandevu = new Randevu
            {
                EvcilHayvanId = dto.EvcilHayvanId,
                VeterinerId = dto.VeterinerId,
                HizmetId = dto.HizmetId,
                RandevuTarihi = randevuTarihi,
                SikayetVeNot = dto.SikayetVeNot,
                Durum = RandevuDurumu.Beklemede
            };

            _context.Randevular.Add(yeniRandevu);
            await _context.SaveChangesAsync();

            var sahip = await _context.Users.FindAsync(hayvan.SahipId);

            return new IslemSonucuDto<RandevuDto>
            {
                Basarili = true,
                Mesaj = "Randevunuz başarıyla oluşturuldu.",
                Veri = new RandevuDto
                {
                    Id = yeniRandevu.Id,
                    EvcilHayvanId = hayvan.Id,
                    EvcilHayvanAdi = hayvan.Ad,
                    EvcilHayvanTuru = hayvan.Tur,
                    SahipAdSoyad = sahip?.AdSoyad ?? string.Empty,
                    VeterinerId = veteriner.Id,
                    VeterinerAdSoyad = veteriner.AdSoyad,
                    HizmetId = hizmet.Id,
                    HizmetAdi = hizmet.Ad,
                    HizmetUcreti = hizmet.Ucret,
                    SureDakika = hizmet.SureDakika,
                    RandevuTarihi = yeniRandevu.RandevuTarihi,
                    Durum = yeniRandevu.Durum.ToString(),
                    SikayetVeNot = yeniRandevu.SikayetVeNot
                }
            };
        }

        public async Task<IslemSonucuDto<bool>> RandevuIptalEtAsync(int randevuId, string kullaniciId, bool adminMi = false)
        {
            var randevu = await _context.Randevular
                .Include(r => r.EvcilHayvan)
                .FirstOrDefaultAsync(r => r.Id == randevuId);

            if (randevu == null || (!adminMi && (randevu.EvcilHayvan == null || randevu.EvcilHayvan.SahipId != kullaniciId)))
            {
                return new IslemSonucuDto<bool> { Basarili = false, Mesaj = "Randevu bulunamadı veya iptal yetkiniz yok." };
            }

            if (randevu.Durum != RandevuDurumu.Beklemede)
            {
                return new IslemSonucuDto<bool> { Basarili = false, Mesaj = "Sadece beklemedeki randevular iptal edilebilir." };
            }

            randevu.Durum = RandevuDurumu.IptalEdildi;
            await _context.SaveChangesAsync();

            return new IslemSonucuDto<bool> { Basarili = true, Mesaj = "Randevunuz iptal edildi.", Veri = true };
        }

        public async Task<List<AsiKaydiDto>> YaklasanAsilariGetirAsync(int gunSayisi = 30, string? sahipId = null)
        {
            var bugun = DateTime.Today;
            var hedefTarih = bugun.AddDays(gunSayisi);

            var sorgu = _context.AsiKayitlari
                .AsNoTracking()
                .Include(a => a.EvcilHayvan)
                .Where(a => a.SonrakiDozTarihi.HasValue &&
                            a.SonrakiDozTarihi.Value >= bugun &&
                            a.SonrakiDozTarihi.Value <= hedefTarih);

            if (!string.IsNullOrEmpty(sahipId))
            {
                sorgu = sorgu.Where(a => a.EvcilHayvan != null && a.EvcilHayvan.SahipId == sahipId);
            }

            return await sorgu
                .OrderBy(a => a.SonrakiDozTarihi)
                .Select(a => new AsiKaydiDto
                {
                    Id = a.Id,
                    EvcilHayvanId = a.EvcilHayvanId,
                    EvcilHayvanAdi = a.EvcilHayvan != null ? a.EvcilHayvan.Ad : string.Empty,
                    AsiAdi = a.AsiAdi,
                    YapildigiTarih = a.YapildigiTarih,
                    SonrakiDozTarihi = a.SonrakiDozTarihi,
                    Notlar = a.Notlar
                })
                .ToListAsync();
        }

        public async Task<KlinikOzetDto> KlinikOzetGetirAsync()
        {
            var bugun = DateTime.Today;
            var birAySonra = bugun.AddDays(30);

            return new KlinikOzetDto
            {
                ToplamRandevu = await _context.Randevular.CountAsync(),
                BekleyenRandevu = await _context.Randevular.CountAsync(r => r.Durum == RandevuDurumu.Beklemede),
                OnaylananRandevu = await _context.Randevular.CountAsync(r => r.Durum == RandevuDurumu.Onaylandi),
                TamamlananRandevu = await _context.Randevular.CountAsync(r => r.Durum == RandevuDurumu.Tamamlandi),
                AktifVeterinerSayisi = await _context.Veterinerler.CountAsync(v => v.AktifMi),
                HizmetSayisi = await _context.Hizmetler.CountAsync(),
                KayitliEvcilHayvanSayisi = await _context.EvcilHayvanlar.CountAsync(),
                YaklasanAsiSayisi = await _context.AsiKayitlari.CountAsync(a =>
                    a.SonrakiDozTarihi.HasValue &&
                    a.SonrakiDozTarihi.Value >= bugun &&
                    a.SonrakiDozTarihi.Value <= birAySonra)
            };
        }
    }
}