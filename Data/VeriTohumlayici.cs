using Microsoft.AspNetCore.Identity;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Data
{
    public static class VeriTohumlayici
    {
        public static async Task VerileriYukleAsync(IServiceProvider serviceProvider)
        {
            var roleManager = serviceProvider.GetRequiredService<RoleManager<IdentityRole>>();
            var userManager = serviceProvider.GetRequiredService<UserManager<Kullanici>>();
            var context = serviceProvider.GetRequiredService<AppDbContext>();

            // 1. Rolleri Olustur
            string[] roller = { "Admin", "Musteri" };
            foreach (var rol in roller)
            {
                if (!await roleManager.RoleExistsAsync(rol))
                {
                    await roleManager.CreateAsync(new IdentityRole(rol));
                }
            }

            // 2. Varsayilan Admin Hesabi Olustur
            string adminEmail = "admin@veteriner.com";
            var adminKullanici = await userManager.FindByEmailAsync(adminEmail);
            if (adminKullanici == null)
            {
                var yeniAdmin = new Kullanici
                {
                    UserName = adminEmail,
                    Email = adminEmail,
                    AdSoyad = "Klinik Yöneticisi",
                    EmailConfirmed = true
                };

                var sonuc = await userManager.CreateAsync(yeniAdmin, "Admin123");
                if (sonuc.Succeeded)
                {
                    await userManager.AddToRoleAsync(yeniAdmin, "Admin");
                }
            }

            // 3. Ornek Veteriner Hekimleri Ekle
            if (!context.Veterinerler.Any())
            {
                context.Veterinerler.AddRange(
                    new Veteriner
                    {
                        AdSoyad = "Vet. Hek. Ahmet Yılmaz",
                        UzmanlikAlani = "İç Hastalıkları ve Genel Muayene",
                        CalismaBaslangicSaati = new TimeSpan(9, 0, 0),
                        CalismaBitisSaati = new TimeSpan(18, 0, 0),
                        AktifMi = true
                    },
                    new Veteriner
                    {
                        AdSoyad = "Vet. Hek. Zeynep Kaya",
                        UzmanlikAlani = "Cerrahi ve Ortopedi",
                        CalismaBaslangicSaati = new TimeSpan(10, 0, 0),
                        CalismaBitisSaati = new TimeSpan(19, 0, 0),
                        AktifMi = true
                    },
                    new Veteriner
                    {
                        AdSoyad = "Vet. Hek. Mehmet Demir",
                        UzmanlikAlani = "Aşılama ve Koruyucu Hekimlik",
                        CalismaBaslangicSaati = new TimeSpan(9, 0, 0),
                        CalismaBitisSaati = new TimeSpan(17, 0, 0),
                        AktifMi = true
                    }
                );
                await context.SaveChangesAsync();
            }

            // 4. Ornek Klinik Hizmetlerini Ekle
            if (!context.Hizmetler.Any())
            {
                context.Hizmetler.AddRange(
                    new Hizmet
                    {
                        Ad = "Genel Muayene",
                        Aciklama = "Evcil dostunuzun detaylı fiziksel kontrolü ve sağlık değerlendirmesi.",
                        Ucret = 600,
                        SureDakika = 30
                    },
                    new Hizmet
                    {
                        Ad = "Karma ve Kuduz Aşısı",
                        Aciklama = "Yıllık periyodik koruyucu aşılama ve aşı karnesi kaydı.",
                        Ucret = 850,
                        SureDakika = 20
                    },
                    new Hizmet
                    {
                        Ad = "Diş Taşı Temizliği",
                        Aciklama = "Ultrasonik cihaz ile ağız ve diş sağlığı bakımı.",
                        Ucret = 1500,
                        SureDakika = 45
                    },
                    new Hizmet
                    {
                        Ad = "Kısırlaştırma Operasyonu",
                        Aciklama = "Tam donanımlı ameliyathanede güvenli cerrahi operasyon.",
                        Ucret = 3500,
                        SureDakika = 90
                    }
                );
                await context.SaveChangesAsync();
            }
        }
    }
}