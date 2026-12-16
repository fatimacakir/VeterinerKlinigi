using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.DTOs;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.Services;

namespace VeterinerKlinigi.Controllers
{
    [Authorize]
    public class RandevuController : Controller
    {
        private readonly AppDbContext _context;
        private readonly UserManager<Kullanici> _userManager;
        private readonly IKlinikServisi _klinikServisi;

        public RandevuController(AppDbContext context, UserManager<Kullanici> userManager, IKlinikServisi klinikServisi)
        {
            _context = context;
            _userManager = userManager;
            _klinikServisi = klinikServisi;
        }

        public async Task<IActionResult> Index()
        {
            var kullaniciId = _userManager.GetUserId(User);

            var randevular = await _context.Randevular
                .Include(r => r.EvcilHayvan)
                .Include(r => r.Veteriner)
                .Include(r => r.Hizmet)
                .Where(r => r.EvcilHayvan != null && r.EvcilHayvan.SahipId == kullaniciId)
                .OrderByDescending(r => r.RandevuTarihi)
                .ToListAsync();

            return View(randevular);
        }

        [HttpGet]
        public async Task<IActionResult> Al()
        {
            var kullaniciId = _userManager.GetUserId(User);
            if (kullaniciId == null) return Challenge();

            var hayvanVarMi = await _context.EvcilHayvanlar.AnyAsync(h => h.SahipId == kullaniciId);
            if (!hayvanVarMi)
            {
                TempData["Uyari"] = "Randevu alabilmek için önce en az bir evcil hayvan kaydı oluşturmalısınız.";
                return RedirectToAction("Ekle", "EvcilHayvan");
            }

            var model = new RandevuAlViewModel();
            await ListeleriDoldurAsync(model, kullaniciId);
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Al(RandevuAlViewModel model)
        {
            var kullaniciId = _userManager.GetUserId(User);
            if (kullaniciId == null) return Challenge();

            if (ModelState.IsValid)
            {
                var dto = new RandevuOlusturDto
                {
                    EvcilHayvanId = model.EvcilHayvanId,
                    VeterinerId = model.VeterinerId,
                    HizmetId = model.HizmetId,
                    Tarih = model.Tarih,
                    Saat = model.Saat,
                    SikayetVeNot = model.SikayetVeNot
                };

                var sonuc = await _klinikServisi.RandevuOlusturAsync(dto, kullaniciId);
                if (sonuc.Basarili)
                {
                    TempData["Mesaj"] = sonuc.Mesaj;
                    return RedirectToAction(nameof(Index));
                }

                ModelState.AddModelError(sonuc.HataAlani ?? string.Empty, sonuc.Mesaj ?? "Randevu oluşturulamadı.");
            }

            await ListeleriDoldurAsync(model, kullaniciId);
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Iptal(int id)
        {
            var kullaniciId = _userManager.GetUserId(User);
            if (kullaniciId == null) return Challenge();

            var sonuc = await _klinikServisi.RandevuIptalEtAsync(id, kullaniciId);
            TempData[sonuc.Basarili ? "Mesaj" : "Hata"] = sonuc.Mesaj;

            return RedirectToAction(nameof(Index));
        }

        private async Task ListeleriDoldurAsync(RandevuAlViewModel model, string kullaniciId)
        {
            model.EvcilHayvanlar = await _context.EvcilHayvanlar
                .Where(h => h.SahipId == kullaniciId)
                .Select(h => new SelectListItem
                {
                    Value = h.Id.ToString(),
                    Text = $"{h.Ad} ({h.Tur})"
                })
                .ToListAsync();

            var aktifVeterinerler = await _context.Veterinerler
                .Include(v => v.VeterinerHizmetler)
                .ThenInclude(vh => vh.Hizmet)
                .Where(v => v.AktifMi)
                .ToListAsync();

            model.Veterinerler = aktifVeterinerler.Select(v =>
            {
                var hizmetAdlari = string.Join(", ", v.VeterinerHizmetler.Where(vh => vh.Hizmet != null).Select(vh => vh.Hizmet!.Ad));
                return new SelectListItem
                {
                    Value = v.Id.ToString(),
                    Text = $"{v.AdSoyad} - {v.UzmanlikAlani} [{hizmetAdlari}] ({v.CalismaBaslangicSaati:hh\\:mm}-{v.CalismaBitisSaati:hh\\:mm})"
                };
            }).ToList();

            model.Hizmetler = await _context.Hizmetler
                .Select(h => new SelectListItem
                {
                    Value = h.Id.ToString(),
                    Text = $"{h.Ad} ({h.Ucret:C0} - {h.SureDakika} dk)"
                })
                .ToListAsync();
        }
    }
}