using Microsoft.AspNetCore.Mvc;
using VeterinerKlinigi.Services;

namespace VeterinerKlinigi.Controllers.Api
{
    [ApiController]
    [Route("api/veterinerler")]
    public class VeterinerApiController : ControllerBase
    {
        private readonly IKlinikServisi _klinikServisi;

        public VeterinerApiController(IKlinikServisi klinikServisi)
        {
            _klinikServisi = klinikServisi;
        }

        [HttpGet]
        public async Task<IActionResult> Listele([FromQuery] string? uzmanlik, [FromQuery] int? hizmetId, [FromQuery] bool? sadeceAktif = true)
        {
            var veterinerler = await _klinikServisi.VeterinerleriGetirAsync(uzmanlik, hizmetId, sadeceAktif);
            return Ok(veterinerler);
        }

        [HttpGet("{id:int}")]
        public async Task<IActionResult> Detay(int id)
        {
            var veteriner = await _klinikServisi.VeterinerDetayGetirAsync(id);
            if (veteriner == null) return NotFound(new { mesaj = "Veteriner hekim bulunamadı." });
            return Ok(veteriner);
        }

        [HttpGet("{id:int}/musait-saatler")]
        public async Task<IActionResult> MusaitSaatler(int id, [FromQuery] int hizmetId, [FromQuery] DateTime? tarih)
        {
            var hedefTarih = tarih ?? DateTime.Today.AddDays(1);
            var sonuc = await _klinikServisi.MusaitSaatleriGetirAsync(id, hizmetId, hedefTarih);
            if (!sonuc.Basarili) return BadRequest(new { mesaj = sonuc.Mesaj });
            return Ok(sonuc.Veri);
        }
    }
}