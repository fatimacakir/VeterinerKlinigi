using Microsoft.AspNetCore.Mvc;
using VeterinerKlinigi.Services;

namespace VeterinerKlinigi.Controllers.Api
{
    [ApiController]
    [Route("api/hizmetler")]
    public class HizmetApiController : ControllerBase
    {
        private readonly IKlinikServisi _klinikServisi;

        public HizmetApiController(IKlinikServisi klinikServisi)
        {
            _klinikServisi = klinikServisi;
        }

        [HttpGet]
        public async Task<IActionResult> Listele([FromQuery] string? arama, [FromQuery] decimal? minUcret, [FromQuery] decimal? maxUcret)
        {
            var hizmetler = await _klinikServisi.HizmetleriGetirAsync(arama, minUcret, maxUcret);
            return Ok(hizmetler);
        }

        [HttpGet("{id:int}")]
        public async Task<IActionResult> Detay(int id)
        {
            var hizmet = await _klinikServisi.HizmetDetayGetirAsync(id);
            if (hizmet == null) return NotFound(new { mesaj = "Hizmet bulunamadı." });
            return Ok(hizmet);
        }
    }
}