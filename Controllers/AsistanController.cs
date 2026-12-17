using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.Services;

namespace VeterinerKlinigi.Controllers
{
    public class AsistanController : Controller
    {
        private readonly IYapayZekaAsistanServisi _asistanServisi;
        private readonly UserManager<Kullanici> _userManager;

        public AsistanController(IYapayZekaAsistanServisi asistanServisi, UserManager<Kullanici> userManager)
        {
            _asistanServisi = asistanServisi;
            _userManager = userManager;
        }

        [HttpGet]
        public IActionResult Index()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Sor([FromBody] AsistanSoruDto dto)
        {
            if (dto == null || string.IsNullOrWhiteSpace(dto.Soru))
            {
                return BadRequest(new { mesaj = "Lütfen bir soru yazınız." });
            }

            var kullaniciId = _userManager.GetUserId(User);
            bool yetkiliMi = User.IsInRole("Admin") || User.IsInRole("Veteriner");

            var sonuc = await _asistanServisi.SoruSorAsync(dto.Soru, kullaniciId, yetkiliMi);
            return Ok(sonuc);
        }
    }
}