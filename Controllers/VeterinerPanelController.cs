using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Controllers
{
    [Authorize(Roles = "Veteriner")]
    public class VeterinerPanelController : Controller
    {
        private readonly AppDbContext _context;
        private readonly UserManager<Kullanici> _userManager;

        public VeterinerPanelController(AppDbContext context, UserManager<Kullanici> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        private async Task<Veteriner?> AktifVeterinerGetirAsync()
        {
            var kullaniciId = _userManager.GetUserId(User);
            return await _context.Veterinerler.FirstOrDefaultAsync(v => v.KullaniciId == kullaniciId);
        }

        public async Task<IActionResult> Index()
        {
            var veteriner = await AktifVeterinerGetirAsync();
            if (veteriner == null)
            {
                TempData["Hata"] = "Hesabınıza tanımlı bir veteriner hekim profili bulunamadı.";
                return View(new List<Randevu>());
            }

            ViewBag.Veteriner = veteriner;
            ViewBag.KullaniciAdlari = await _context.Users.ToDictionaryAsync(u => u.Id, u => u.AdSoyad);

            var randevular = await _context.Randevular
                .Include(r => r.EvcilHayvan)
                .Include(r => r.Hizmet)
                .Where(r => r.VeterinerId == veteriner.Id)
                .OrderByDescending(r => r.RandevuTarihi)
                .ToListAsync();

            return View(randevular);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DurumGuncelle(int id, RandevuDurumu yeniDurum)
        {
            var veteriner = await AktifVeterinerGetirAsync();
            if (veteriner == null) return Forbid();

            var randevu = await _context.Randevular
                .FirstOrDefaultAsync(r => r.Id == id && r.VeterinerId == veteriner.Id);

            if (randevu == null) return Forbid();

            if (yeniDurum == RandevuDurumu.Onaylandi || yeniDurum == RandevuDurumu.Reddedildi)
            {
                randevu.Durum = yeniDurum;
                await _context.SaveChangesAsync();
                TempData["Mesaj"] = yeniDurum == RandevuDurumu.Onaylandi ? "Randevu onaylandı." : "Randevu reddedildi.";
            }

            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> MuayeneTamamla(int id)
        {
            var veteriner = await AktifVeterinerGetirAsync();
            if (veteriner == null) return Forbid();

            var randevu = await _context.Randevular
                .Include(r => r.EvcilHayvan)
                .Include(r => r.Hizmet)
                .FirstOrDefaultAsync(r => r.Id == id && r.VeterinerId == veteriner.Id);

            if (randevu == null) return Forbid();

            return View(randevu);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MuayeneTamamla(int id, string? muayeneNotu)
        {
            var veteriner = await AktifVeterinerGetirAsync();
            if (veteriner == null) return Forbid();

            var randevu = await _context.Randevular
                .FirstOrDefaultAsync(r => r.Id == id && r.VeterinerId == veteriner.Id);

            if (randevu == null) return Forbid();

            randevu.MuayeneNotu = muayeneNotu;
            randevu.Durum = RandevuDurumu.Tamamlandi;
            await _context.SaveChangesAsync();

            TempData["Mesaj"] = "Muayene notu kaydedildi ve randevu tamamlandı.";
            return RedirectToAction(nameof(Index));
        }
    }
}