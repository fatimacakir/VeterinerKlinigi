using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Controllers
{
    public class HesapController : Controller
    {
        private readonly UserManager<Kullanici> _userManager;
        private readonly SignInManager<Kullanici> _signInManager;

        public HesapController(UserManager<Kullanici> userManager, SignInManager<Kullanici> signInManager)
        {
            _userManager = userManager;
            _signInManager = signInManager;
        }

        [HttpGet]
        public IActionResult Kayit()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Kayit(KayitViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var yeniKullanici = new Kullanici
            {
                UserName = model.Email,
                Email = model.Email,
                AdSoyad = model.AdSoyad,
                PhoneNumber = model.Telefon
            };

            var sonuc = await _userManager.CreateAsync(yeniKullanici, model.Sifre);

            if (sonuc.Succeeded)
            {
                await _userManager.AddToRoleAsync(yeniKullanici, "Musteri");
                await _signInManager.SignInAsync(yeniKullanici, isPersistent: false);
                return RedirectToAction("Index", "Home");
            }

            foreach (var hata in sonuc.Errors)
            {
                ModelState.AddModelError(string.Empty, hata.Description);
            }

            return View(model);
        }

        [HttpGet]
        public IActionResult Giris()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Giris(GirisViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var sonuc = await _signInManager.PasswordSignInAsync(
                model.Email,
                model.Sifre,
                model.BeniHatirla,
                lockoutOnFailure: false);

            if (sonuc.Succeeded)
            {
                return RedirectToAction("Index", "Home");
            }

            ModelState.AddModelError(string.Empty, "E-posta adresi veya şifre hatalı.");
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cikis()
        {
            await _signInManager.SignOutAsync();
            return RedirectToAction("Index", "Home");
        }

        public IActionResult ErisimEngellendi()
        {
            return View();
        }
    }
}