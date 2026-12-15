using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        private readonly AppDbContext _context;

        public AdminController(AppDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index(string? durum, string? arama)
        {
            var sorgu = _context.Randevular
                .Include(r => r.EvcilHayvan)
                .Include(r => r.Veteriner)
                .Include(r => r.Hizmet)
                .AsQueryable();

            if (!string.IsNullOrEmpty(durum) && Enum.TryParse<RandevuDurumu>(durum, out var parsedDurum))
            {
                sorgu = sorgu.Where(r => r.Durum == parsedDurum);
            }

            var kullaniciAdlari = await _context.Users
                .ToDictionaryAsync(u => u.Id, u => u.AdSoyad);

            var randevular = await sorgu
                .OrderByDescending(r => r.RandevuTarihi)
                .ToListAsync();

            if (!string.IsNullOrWhiteSpace(arama))
            {
                var aranan = arama.Trim();
                randevular = randevular.Where(r =>
                    (r.EvcilHayvan != null && r.EvcilHayvan.Ad.Contains(aranan, StringComparison.OrdinalIgnoreCase)) ||
                    (r.Veteriner != null && r.Veteriner.AdSoyad.Contains(aranan, StringComparison.OrdinalIgnoreCase)) ||
                    (r.Hizmet != null && r.Hizmet.Ad.Contains(aranan, StringComparison.OrdinalIgnoreCase)) ||
                    (r.EvcilHayvan != null && kullaniciAdlari.TryGetValue(r.EvcilHayvan.SahipId, out var sahip) && sahip.Contains(aranan, StringComparison.OrdinalIgnoreCase))
                ).ToList();
            }

            var model = new AdminPanelViewModel
            {
                ToplamRandevu = await _context.Randevular.CountAsync(),
                BekleyenRandevu = await _context.Randevular.CountAsync(r => r.Durum == RandevuDurumu.Beklemede),
                OnaylananRandevu = await _context.Randevular.CountAsync(r => r.Durum == RandevuDurumu.Onaylandi),
                AktifVeterinerSayisi = await _context.Veterinerler.CountAsync(v => v.AktifMi),
                HizmetSayisi = await _context.Hizmetler.CountAsync(),
                SeciliDurum = durum,
                AramaMetni = arama,
                Randevular = randevular,
                KullaniciAdlari = kullaniciAdlari
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RandevuDurumGuncelle(int id, RandevuDurumu yeniDurum)
        {
            var randevu = await _context.Randevular.FindAsync(id);
            if (randevu != null)
            {
                randevu.Durum = yeniDurum;
                await _context.SaveChangesAsync();
                TempData["Mesaj"] = "Randevu durumu güncellendi.";
            }

            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Veterinerler()
        {
            var veterinerler = await _context.Veterinerler.ToListAsync();
            return View(veterinerler);
        }

        [HttpGet]
        public async Task<IActionResult> VeterinerEkle()
        {
            ViewBag.TumHizmetler = await _context.Hizmetler.ToListAsync();
            var model = new Veteriner
            {
                CalismaBaslangicSaati = new TimeSpan(9, 0, 0),
                CalismaBitisSaati = new TimeSpan(18, 0, 0),
                AktifMi = true
            };
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> VeterinerEkle(Veteriner veteriner, int[] seciliHizmetler)
        {
            if (veteriner.CalismaBitisSaati <= veteriner.CalismaBaslangicSaati)
            {
                ModelState.AddModelError("CalismaBitisSaati", "Bitiş saati başlangıç saatinden sonra olmalıdır.");
            }

            if (ModelState.IsValid)
            {
                _context.Veterinerler.Add(veteriner);
                await _context.SaveChangesAsync();

                foreach (var hizmetId in seciliHizmetler)
                {
                    _context.VeterinerHizmetler.Add(new VeterinerHizmet
                    {
                        VeterinerId = veteriner.Id,
                        HizmetId = hizmetId
                    });
                }
                await _context.SaveChangesAsync();

                TempData["Mesaj"] = "Yeni veteriner hekim eklendi.";
                return RedirectToAction(nameof(Veterinerler));
            }

            ViewBag.TumHizmetler = await _context.Hizmetler.ToListAsync();
            return View(veteriner);
        }

        [HttpGet]
        public async Task<IActionResult> VeterinerDuzenle(int id)
        {
            var veteriner = await _context.Veterinerler
                .Include(v => v.VeterinerHizmetler)
                .FirstOrDefaultAsync(v => v.Id == id);

            if (veteriner == null)
            {
                return NotFound();
            }

            ViewBag.TumHizmetler = await _context.Hizmetler.ToListAsync();
            ViewBag.SeciliHizmetIds = veteriner.VeterinerHizmetler.Select(vh => vh.HizmetId).ToList();
            return View(veteriner);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> VeterinerDuzenle(int id, Veteriner veteriner, int[] seciliHizmetler)
        {
            if (id != veteriner.Id)
            {
                return NotFound();
            }

            if (veteriner.CalismaBitisSaati <= veteriner.CalismaBaslangicSaati)
            {
                ModelState.AddModelError("CalismaBitisSaati", "Bitiş saati başlangıç saatinden sonra olmalıdır.");
            }

            if (ModelState.IsValid)
            {
                var mevcutVet = await _context.Veterinerler
                    .Include(v => v.VeterinerHizmetler)
                    .FirstOrDefaultAsync(v => v.Id == id);

                if (mevcutVet == null) return NotFound();

                mevcutVet.AdSoyad = veteriner.AdSoyad;
                mevcutVet.UzmanlikAlani = veteriner.UzmanlikAlani;
                mevcutVet.CalismaBaslangicSaati = veteriner.CalismaBaslangicSaati;
                mevcutVet.CalismaBitisSaati = veteriner.CalismaBitisSaati;
                mevcutVet.AktifMi = veteriner.AktifMi;

                _context.VeterinerHizmetler.RemoveRange(mevcutVet.VeterinerHizmetler);
                foreach (var hizmetId in seciliHizmetler)
                {
                    _context.VeterinerHizmetler.Add(new VeterinerHizmet
                    {
                        VeterinerId = mevcutVet.Id,
                        HizmetId = hizmetId
                    });
                }

                await _context.SaveChangesAsync();
                TempData["Mesaj"] = "Veteriner hekim bilgileri güncellendi.";
                return RedirectToAction(nameof(Veterinerler));
            }

            ViewBag.TumHizmetler = await _context.Hizmetler.ToListAsync();
            ViewBag.SeciliHizmetIds = seciliHizmetler.ToList();
            return View(veteriner);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> VeterinerDurumDegistir(int id)
        {
            var veteriner = await _context.Veterinerler.FindAsync(id);
            if (veteriner != null)
            {
                veteriner.AktifMi = !veteriner.AktifMi;
                await _context.SaveChangesAsync();
                TempData["Mesaj"] = $"{veteriner.AdSoyad} için aktiflik durumu güncellendi.";
            }

            return RedirectToAction(nameof(Veterinerler));
        }

        public async Task<IActionResult> Hizmetler()
        {
            var hizmetler = await _context.Hizmetler.ToListAsync();
            return View(hizmetler);
        }

        [HttpGet]
        public IActionResult HizmetEkle()
        {
            var model = new Hizmet
            {
                SureDakika = 30
            };
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> HizmetEkle(Hizmet hizmet)
        {
            if (ModelState.IsValid)
            {
                _context.Hizmetler.Add(hizmet);
                await _context.SaveChangesAsync();
                TempData["Mesaj"] = "Yeni klinik hizmeti eklendi.";
                return RedirectToAction(nameof(Hizmetler));
            }

            return View(hizmet);
        }

        [HttpGet]
        public async Task<IActionResult> HizmetDuzenle(int id)
        {
            var hizmet = await _context.Hizmetler.FindAsync(id);
            if (hizmet == null)
            {
                return NotFound();
            }

            return View(hizmet);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> HizmetDuzenle(int id, Hizmet hizmet)
        {
            if (id != hizmet.Id)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                _context.Update(hizmet);
                await _context.SaveChangesAsync();
                TempData["Mesaj"] = "Hizmet bilgileri güncellendi.";
                return RedirectToAction(nameof(Hizmetler));
            }

            return View(hizmet);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> HizmetSil(int id)
        {
            bool randevudaKullaniliyorMu = await _context.Randevular.AnyAsync(r => r.HizmetId == id);
            if (randevudaKullaniliyorMu)
            {
                TempData["Hata"] = "Bu hizmete ait randevu kayıtları bulunduğu için silinemez.";
                return RedirectToAction(nameof(Hizmetler));
            }

            var hizmet = await _context.Hizmetler.FindAsync(id);
            if (hizmet != null)
            {
                _context.Hizmetler.Remove(hizmet);
                await _context.SaveChangesAsync();
                TempData["Mesaj"] = "Hizmet kaydı silindi.";
            }

            return RedirectToAction(nameof(Hizmetler));
        }
    }
}