using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Controllers
{
    [Authorize]
    public class RandevuController : Controller
    {
        private readonly AppDbContext _context;
        private readonly UserManager<Kullanici> _userManager;

        public RandevuController(AppDbContext context, UserManager<Kullanici> userManager)
        {
            _context = context;
            _userManager = userManager;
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
            if (kullaniciId == null)
            {
                return Challenge();
            }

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
            if (kullaniciId == null)
            {
                return Challenge();
            }

            if (!TimeSpan.TryParse(model.Saat, out TimeSpan secilenSaat))
            {
                ModelState.AddModelError("Saat", "Geçerli bir saat seçiniz.");
            }

            DateTime randevuTarihi = model.Tarih.Date.Add(secilenSaat);

            if (randevuTarihi <= DateTime.Now)
            {
                ModelState.AddModelError("Tarih", "Geçmiş bir tarih veya saat için randevu alınamaz.");
            }

            var veteriner = await _context.Veterinerler.FindAsync(model.VeterinerId);
            if (veteriner != null && (secilenSaat < veteriner.CalismaBaslangicSaati || secilenSaat >= veteriner.CalismaBitisSaati))
            {
                ModelState.AddModelError("Saat", $"Seçilen hekim yalnızca {veteriner.CalismaBaslangicSaati:hh\\:mm} - {veteriner.CalismaBitisSaati:hh\\:mm} saatleri arasında hizmet vermektedir.");
            }

            bool cakismaVarMi = await _context.Randevular.AnyAsync(r =>
                r.VeterinerId == model.VeterinerId &&
                r.RandevuTarihi == randevuTarihi &&
                r.Durum != RandevuDurumu.IptalEdildi);

            if (cakismaVarMi)
            {
                ModelState.AddModelError("Saat", "Seçilen veteriner hekimin bu tarih ve saatte başka bir randevusu bulunmaktadır.");
            }

            bool hayvanKullaniciyaAitMi = await _context.EvcilHayvanlar
                .AnyAsync(h => h.Id == model.EvcilHayvanId && h.SahipId == kullaniciId);

            if (!hayvanKullaniciyaAitMi)
            {
                return Forbid();
            }

            if (ModelState.IsValid)
            {
                var yeniRandevu = new Randevu
                {
                    EvcilHayvanId = model.EvcilHayvanId,
                    VeterinerId = model.VeterinerId,
                    HizmetId = model.HizmetId,
                    RandevuTarihi = randevuTarihi,
                    SikayetVeNot = model.SikayetVeNot,
                    Durum = RandevuDurumu.Beklemede                };

                _context.Randevular.Add(yeniRandevu);
                await _context.SaveChangesAsync();

                TempData["Mesaj"] = "Randevunuz başarıyla oluşturuldu.";
                return RedirectToAction(nameof(Index));
            }

            await ListeleriDoldurAsync(model, kullaniciId);
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Iptal(int id)
        {
            var kullaniciId = _userManager.GetUserId(User);

            var randevu = await _context.Randevular
                .Include(r => r.EvcilHayvan)
                .FirstOrDefaultAsync(r => r.Id == id && r.EvcilHayvan != null && r.EvcilHayvan.SahipId == kullaniciId);

            if (randevu != null && randevu.Durum == RandevuDurumu.Beklemede)
            {
                randevu.Durum = RandevuDurumu.IptalEdildi;
                await _context.SaveChangesAsync();
                TempData["Mesaj"] = "Randevunuz iptal edildi.";
            }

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

            model.Veterinerler = await _context.Veterinerler
                .Where(v => v.AktifMi)
                .Select(v => new SelectListItem
                {
                    Value = v.Id.ToString(),
                    Text = $"{v.AdSoyad} - {v.UzmanlikAlani} ({v.CalismaBaslangicSaati:hh\\:mm}-{v.CalismaBitisSaati:hh\\:mm})"
                })
                .ToListAsync();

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