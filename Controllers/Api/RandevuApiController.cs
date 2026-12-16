using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.DTOs;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.Services;

namespace VeterinerKlinigi.Controllers.Api
{
    [ApiController]
    [Route("api/randevular")]
    [Authorize]
    public class RandevuApiController : ControllerBase
    {
        private readonly IKlinikServisi _klinikServisi;
        private readonly UserManager<Kullanici> _userManager;
        private readonly AppDbContext _context;

        public RandevuApiController(IKlinikServisi klinikServisi, UserManager<Kullanici> userManager, AppDbContext context)
        {
            _klinikServisi = klinikServisi;
            _userManager = userManager;
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> Listele(
            [FromQuery] DateTime? baslangic,
            [FromQuery] DateTime? bitis,
            [FromQuery] RandevuDurumu? durum,
            [FromQuery] int? veterinerId)
        {
            var kullaniciId = _userManager.GetUserId(User);
            if (kullaniciId == null) return Unauthorized();

            if (User.IsInRole("Admin"))
            {
                var tumRandevular = await _klinikServisi.RandevulariGetirAsync(baslangic, bitis, durum, veterinerId);
                return Ok(tumRandevular);
            }

            if (User.IsInRole("Veteriner"))
            {
                var vet = await _context.Veterinerler.FirstOrDefaultAsync(v => v.KullaniciId == kullaniciId);
                if (vet == null) return Ok(new List<RandevuDto>());

                var vetRandevulari = await _klinikServisi.RandevulariGetirAsync(baslangic, bitis, durum, vet.Id);
                return Ok(vetRandevulari);
            }

            var uyeRandevulari = await _klinikServisi.RandevulariGetirAsync(baslangic, bitis, durum, veterinerId, kullaniciId);
            return Ok(uyeRandevulari);
        }

        [HttpPost]
        public async Task<IActionResult> Olustur([FromBody] RandevuOlusturDto dto)
        {
            var kullaniciId = _userManager.GetUserId(User);
            if (kullaniciId == null) return Unauthorized();

            var sonuc = await _klinikServisi.RandevuOlusturAsync(dto, kullaniciId, User.IsInRole("Admin"));
            if (!sonuc.Basarili) return BadRequest(new { alan = sonuc.HataAlani, mesaj = sonuc.Mesaj });

            return CreatedAtAction(nameof(Listele), new { id = sonuc.Veri?.Id }, sonuc.Veri);
        }

        [HttpPut("{id:int}/iptal")]
        public async Task<IActionResult> Iptal(int id)
        {
            var kullaniciId = _userManager.GetUserId(User);
            if (kullaniciId == null) return Unauthorized();

            var sonuc = await _klinikServisi.RandevuIptalEtAsync(id, kullaniciId, User.IsInRole("Admin"));
            if (!sonuc.Basarili) return BadRequest(new { mesaj = sonuc.Mesaj });

            return Ok(new { mesaj = sonuc.Mesaj });
        }

        [HttpGet("yaklasan-asilar")]
        public async Task<IActionResult> YaklasanAsilar([FromQuery] int gun = 30)
        {
            var kullaniciId = _userManager.GetUserId(User);
            string? sahipFiltresi = (User.IsInRole("Admin") || User.IsInRole("Veteriner")) ? null : kullaniciId;

            var asilar = await _klinikServisi.YaklasanAsilariGetirAsync(gun, sahipFiltresi);
            return Ok(asilar);
        }

        [HttpGet("ozet")]
        [Authorize(Roles = "Admin,Veteriner")]
        public async Task<IActionResult> KlinikOzet()
        {
            var ozet = await _klinikServisi.KlinikOzetGetirAsync();
            return Ok(ozet);
        }
    }
}