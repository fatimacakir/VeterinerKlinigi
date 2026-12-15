using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Controllers
{
    [Authorize]
    public class EvcilHayvanController : Controller
    {
        private readonly AppDbContext _context;
        private readonly UserManager<Kullanici> _userManager;
        private readonly IWebHostEnvironment _env;

        public EvcilHayvanController(AppDbContext context, UserManager<Kullanici> userManager, IWebHostEnvironment env)
        {
            _context = context;
            _userManager = userManager;
            _env = env;
        }

        public async Task<IActionResult> Index()
        {
            var kullaniciId = _userManager.GetUserId(User);
            var hayvanlar = await _context.EvcilHayvanlar
                .Include(h => h.AsiKayitlari)
                .Where(h => h.SahipId == kullaniciId)
                .ToListAsync();

            return View(hayvanlar);
        }

        [HttpGet]
        public IActionResult Ekle()
        {
            return View(new EvcilHayvan());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Ekle(EvcilHayvan hayvan, IFormFile? fotoDosyasi)
        {
            var kullaniciId = _userManager.GetUserId(User);
            if (kullaniciId == null) return Challenge();

            hayvan.SahipId = kullaniciId;
            ModelState.Remove("SahipId");

            if (fotoDosyasi != null && fotoDosyasi.Length > 0)
            {
                var kayitYolu = await FotoKaydetAsync(fotoDosyasi);
                if (kayitYolu == null)
                {
                    ModelState.AddModelError("", "Yalnızca JPG, PNG veya WEBP formatında fotoğraf yükleyebilirsiniz.");
                }
                else
                {
                    hayvan.FotoUrl = kayitYolu;
                }
            }

            if (ModelState.IsValid)
            {
                _context.EvcilHayvanlar.Add(hayvan);
                await _context.SaveChangesAsync();
                TempData["Mesaj"] = "Evcil hayvan kaydı oluşturuldu.";
                return RedirectToAction(nameof(Index));
            }

            return View(hayvan);
        }

        [HttpGet]
        public async Task<IActionResult> Duzenle(int id)
        {
            var kullaniciId = _userManager.GetUserId(User);
            var hayvan = await _context.EvcilHayvanlar
                .FirstOrDefaultAsync(h => h.Id == id && h.SahipId == kullaniciId);

            if (hayvan == null)
            {
                return Forbid();
            }

            return View(hayvan);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Duzenle(int id, EvcilHayvan hayvan, IFormFile? fotoDosyasi)
        {
            if (id != hayvan.Id) return NotFound();

            var kullaniciId = _userManager.GetUserId(User);
            var mevcutHayvan = await _context.EvcilHayvanlar
                .FirstOrDefaultAsync(h => h.Id == id && h.SahipId == kullaniciId);

            if (mevcutHayvan == null)
            {
                return Forbid();
            }

            ModelState.Remove("SahipId");

            if (fotoDosyasi != null && fotoDosyasi.Length > 0)
            {
                var kayitYolu = await FotoKaydetAsync(fotoDosyasi);
                if (kayitYolu == null)
                {
                    ModelState.AddModelError("", "Yalnızca JPG, PNG veya WEBP formatında fotoğraf yükleyebilirsiniz.");
                }
                else
                {
                    mevcutHayvan.FotoUrl = kayitYolu;
                }
            }

            if (ModelState.IsValid)
            {
                mevcutHayvan.Ad = hayvan.Ad;
                mevcutHayvan.Tur = hayvan.Tur;
                mevcutHayvan.Irk = hayvan.Irk;
                mevcutHayvan.DogumTarihi = hayvan.DogumTarihi;
                mevcutHayvan.Kilo = hayvan.Kilo;

                await _context.SaveChangesAsync();
                TempData["Mesaj"] = "Evcil hayvan bilgileri güncellendi.";
                return RedirectToAction(nameof(Index));
            }

            hayvan.FotoUrl = mevcutHayvan.FotoUrl;
            return View(hayvan);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Sil(int id)
        {
            var kullaniciId = _userManager.GetUserId(User);
            var hayvan = await _context.EvcilHayvanlar
                .FirstOrDefaultAsync(h => h.Id == id && h.SahipId == kullaniciId);

            if (hayvan == null)
            {
                return Forbid();
            }

            _context.EvcilHayvanlar.Remove(hayvan);
            await _context.SaveChangesAsync();
            TempData["Mesaj"] = "Evcil hayvan kaydı silindi.";
            return RedirectToAction(nameof(Index));
        }

        private async Task<string?> FotoKaydetAsync(IFormFile dosya)
        {
            var izinliUzantilar = new[] { ".jpg", ".jpeg", ".png", ".webp" };
            var uzanti = Path.GetExtension(dosya.FileName).ToLowerInvariant();
            if (!izinliUzantilar.Contains(uzanti))
            {
                return null;
            }

            var klasor = Path.Combine(_env.WebRootPath, "uploads", "hayvanlar");
            Directory.CreateDirectory(klasor);

            var dosyaAdi = $"{Guid.NewGuid()}{uzanti}";
            var tamYol = Path.Combine(klasor, dosyaAdi);

            using (var stream = new FileStream(tamYol, FileMode.Create))
            {
                await dosya.CopyToAsync(stream);
            }

            return $"/uploads/hayvanlar/{dosyaAdi}";
        }
    }
}