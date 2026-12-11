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

        public EvcilHayvanController(AppDbContext context, UserManager<Kullanici> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        public async Task<IActionResult> Index()
        {
            var kullaniciId = _userManager.GetUserId(User);
            var hayvanlar = await _context.EvcilHayvanlar
                .Where(h => h.SahipId == kullaniciId)
                .ToListAsync();

            return View(hayvanlar);
        }

        [HttpGet]
        public IActionResult Ekle()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Ekle(EvcilHayvan evcilHayvan)
        {
            var kullaniciId = _userManager.GetUserId(User);
            if (kullaniciId == null)
            {
                return Challenge();
            }

            evcilHayvan.SahipId = kullaniciId;
            ModelState.Remove("SahipId");

            if (ModelState.IsValid)
            {
                _context.EvcilHayvanlar.Add(evcilHayvan);
                await _context.SaveChangesAsync();
                TempData["Mesaj"] = "Evcil hayvan kaydı başarıyla eklendi.";
                return RedirectToAction(nameof(Index));
            }

            return View(evcilHayvan);
        }

        [HttpGet]
        public async Task<IActionResult> Duzenle(int id)
        {
            var kullaniciId = _userManager.GetUserId(User);
            var hayvan = await _context.EvcilHayvanlar
                .FirstOrDefaultAsync(h => h.Id == id && h.SahipId == kullaniciId);

            if (hayvan == null)
            {
                return NotFound();
            }

            return View(hayvan);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Duzenle(int id, EvcilHayvan evcilHayvan)
        {
            if (id != evcilHayvan.Id)
            {
                return NotFound();
            }

            var kullaniciId = _userManager.GetUserId(User);
            var mevcutHayvan = await _context.EvcilHayvanlar
                .FirstOrDefaultAsync(h => h.Id == id && h.SahipId == kullaniciId);

            if (mevcutHayvan == null)
            {
                return NotFound();
            }

            ModelState.Remove("SahipId");

            if (ModelState.IsValid)
            {
                mevcutHayvan.Ad = evcilHayvan.Ad;
                mevcutHayvan.Tur = evcilHayvan.Tur;
                mevcutHayvan.Irk = evcilHayvan.Irk;
                mevcutHayvan.DogumTarihi = evcilHayvan.DogumTarihi;
                mevcutHayvan.AsiVeMuayeneNotlari = evcilHayvan.AsiVeMuayeneNotlari;

                await _context.SaveChangesAsync();
                TempData["Mesaj"] = "Evcil hayvan bilgileri güncellendi.";
                return RedirectToAction(nameof(Index));
            }

            return View(evcilHayvan);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Sil(int id)
        {
            var kullaniciId = _userManager.GetUserId(User);
            var hayvan = await _context.EvcilHayvanlar
                .FirstOrDefaultAsync(h => h.Id == id && h.SahipId == kullaniciId);

            if (hayvan != null)
            {
                _context.EvcilHayvanlar.Remove(hayvan);
                await _context.SaveChangesAsync();
                TempData["Mesaj"] = "Evcil hayvan kaydı silindi.";
            }

            return RedirectToAction(nameof(Index));
        }
    }
}