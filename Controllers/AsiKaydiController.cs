using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Controllers
{
    [Authorize]
    public class AsiKaydiController : Controller
    {
        private readonly AppDbContext _context;
        private readonly UserManager<Kullanici> _userManager;

        public AsiKaydiController(AppDbContext context, UserManager<Kullanici> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        private async Task<EvcilHayvan?> YetkiliHayvaniGetirAsync(int hayvanId)
        {
            var kullaniciId = _userManager.GetUserId(User);
            var hayvan = await _context.EvcilHayvanlar
                .Include(h => h.AsiKayitlari)
                .FirstOrDefaultAsync(h => h.Id == hayvanId);

            if (hayvan == null) return null;

            bool yetkiliMi = User.IsInRole("Admin") || User.IsInRole("Veteriner") || hayvan.SahipId == kullaniciId;
            return yetkiliMi ? hayvan : null;
        }

        public async Task<IActionResult> Index(int hayvanId)
        {
            var hayvan = await YetkiliHayvaniGetirAsync(hayvanId);
            if (hayvan == null)
            {
                return Forbid();
            }

            ViewBag.Hayvan = hayvan;
            var kayitlar = hayvan.AsiKayitlari
                .OrderByDescending(a => a.YapildigiTarih)
                .ToList();

            return View(kayitlar);
        }

        [HttpGet]
        public async Task<IActionResult> Ekle(int hayvanId)
        {
            var hayvan = await YetkiliHayvaniGetirAsync(hayvanId);
            if (hayvan == null)
            {
                return Forbid();
            }

            ViewBag.Hayvan = hayvan;
            return View(new AsiKaydi { EvcilHayvanId = hayvanId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Ekle(AsiKaydi kayit)
        {
            var hayvan = await YetkiliHayvaniGetirAsync(kayit.EvcilHayvanId);
            if (hayvan == null)
            {
                return Forbid();
            }

            if (kayit.SonrakiDozTarihi.HasValue && kayit.SonrakiDozTarihi.Value.Date < kayit.YapildigiTarih.Date)
            {
                ModelState.AddModelError("SonrakiDozTarihi", "Sonraki doz tarihi yapıldığı tarihten önce olamaz.");
            }

            if (ModelState.IsValid)
            {
                _context.AsiKayitlari.Add(kayit);
                await _context.SaveChangesAsync();
                TempData["Mesaj"] = "Aşı kaydı eklendi.";
                return RedirectToAction(nameof(Index), new { hayvanId = kayit.EvcilHayvanId });
            }

            ViewBag.Hayvan = hayvan;
            return View(kayit);
        }

        [HttpGet]
        public async Task<IActionResult> Duzenle(int id)
        {
            var kayit = await _context.AsiKayitlari.FindAsync(id);
            if (kayit == null) return NotFound();

            var hayvan = await YetkiliHayvaniGetirAsync(kayit.EvcilHayvanId);
            if (hayvan == null)
            {
                return Forbid();
            }

            ViewBag.Hayvan = hayvan;
            return View(kayit);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Duzenle(int id, AsiKaydi kayit)
        {
            if (id != kayit.Id) return NotFound();

            var mevcutKayit = await _context.AsiKayitlari.FindAsync(id);
            if (mevcutKayit == null) return NotFound();

            var hayvan = await YetkiliHayvaniGetirAsync(mevcutKayit.EvcilHayvanId);
            if (hayvan == null)
            {
                return Forbid();
            }

            if (kayit.SonrakiDozTarihi.HasValue && kayit.SonrakiDozTarihi.Value.Date < kayit.YapildigiTarih.Date)
            {
                ModelState.AddModelError("SonrakiDozTarihi", "Sonraki doz tarihi yapıldığı tarihten önce olamaz.");
            }

            if (ModelState.IsValid)
            {
                mevcutKayit.AsiAdi = kayit.AsiAdi;
                mevcutKayit.YapildigiTarih = kayit.YapildigiTarih;
                mevcutKayit.SonrakiDozTarihi = kayit.SonrakiDozTarihi;
                mevcutKayit.Notlar = kayit.Notlar;

                await _context.SaveChangesAsync();
                TempData["Mesaj"] = "Aşı kaydı güncellendi.";
                return RedirectToAction(nameof(Index), new { hayvanId = mevcutKayit.EvcilHayvanId });
            }

            ViewBag.Hayvan = hayvan;
            return View(kayit);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Sil(int id)
        {
            var kayit = await _context.AsiKayitlari.FindAsync(id);
            if (kayit == null) return NotFound();

            var hayvan = await YetkiliHayvaniGetirAsync(kayit.EvcilHayvanId);
            if (hayvan == null)
            {
                return Forbid();
            }

            int hayvanId = kayit.EvcilHayvanId;
            _context.AsiKayitlari.Remove(kayit);
            await _context.SaveChangesAsync();
            TempData["Mesaj"] = "Aşı kaydı silindi.";

            return RedirectToAction(nameof(Index), new { hayvanId });
        }
    }
}