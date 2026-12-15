using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Data
{
    public static class SeedData
    {
        public static async Task VerileriYukleAsync(IServiceProvider serviceProvider)
        {
            using var scope = serviceProvider.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<Kullanici>>();
            var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();

            await context.Database.MigrateAsync();

            // 1. Roller (Admin, Veteriner, Uye)
            string[] roller = { "Admin", "Veteriner", "Uye" };
            foreach (var rol in roller)
            {
                if (!await roleManager.RoleExistsAsync(rol))
                {
                    await roleManager.CreateAsync(new IdentityRole(rol));
                }
            }

            // 2. Kurumsal Admin Hesabı (ogrencinumarasi@sakarya.edu.tr / sau)
            string adminEmail = "b241210089@sakarya.edu.tr";
            var adminKullanici = await userManager.FindByEmailAsync(adminEmail);
            if (adminKullanici == null)
            {
                adminKullanici = new Kullanici
                {
                    UserName = adminEmail,
                    Email = adminEmail,
                    AdSoyad = "Klinik Yöneticisi",
                    EmailConfirmed = true
                };
                var sonuc = await userManager.CreateAsync(adminKullanici, "sau");
                if (sonuc.Succeeded)
                {
                    await userManager.AddToRoleAsync(adminKullanici, "Admin");
                }
            }

            // 3. Veteriner Hekim Kullanıcı Hesapları
            string vet1Email = "ahmet@veteriner.com";
            var vet1User = await userManager.FindByEmailAsync(vet1Email);
            if (vet1User == null)
            {
                vet1User = new Kullanici
                {
                    UserName = vet1Email,
                    Email = vet1Email,
                    AdSoyad = "Vet. Hek. Ahmet Yılmaz",
                    EmailConfirmed = true
                };
                if ((await userManager.CreateAsync(vet1User, "sau")).Succeeded)
                {
                    await userManager.AddToRoleAsync(vet1User, "Veteriner");
                }
            }

            string vet2Email = "ayse@veteriner.com";
            var vet2User = await userManager.FindByEmailAsync(vet2Email);
            if (vet2User == null)
            {
                vet2User = new Kullanici
                {
                    UserName = vet2Email,
                    Email = vet2Email,
                    AdSoyad = "Vet. Hek. Ayşe Demir",
                    EmailConfirmed = true
                };
                if ((await userManager.CreateAsync(vet2User, "sau")).Succeeded)
                {
                    await userManager.AddToRoleAsync(vet2User, "Veteriner");
                }
            }

            // 4. Örnek Üye (Hayvan Sahibi) Hesabı
            string uyeEmail = "uye@veteriner.com";
            var uyeUser = await userManager.FindByEmailAsync(uyeEmail);
            if (uyeUser == null)
            {
                uyeUser = new Kullanici
                {
                    UserName = uyeEmail,
                    Email = uyeEmail,
                    AdSoyad = "Mehmet Kaya",
                    EmailConfirmed = true
                };
                if ((await userManager.CreateAsync(uyeUser, "sau")).Succeeded)
                {
                    await userManager.AddToRoleAsync(uyeUser, "Uye");
                }
            }

            // 5. Klinik Hizmetleri
            if (!await context.Hizmetler.AnyAsync())
            {
                context.Hizmetler.AddRange(
                    new Hizmet { Ad = "Genel Muayene", Aciklama = "Kapsamlı fiziksel muayene ve sağlık kontrolü", Ucret = 600, SureDakika = 30 },
                    new Hizmet { Ad = "Karma Aşı Uygulaması", Aciklama = "Yıllık koruyucu karma aşı ve karnesine işlenmesi", Ucret = 850, SureDakika = 20 },
                    new Hizmet { Ad = "Kuduz Aşısı", Aciklama = "Yasal zorunlu yıllık kuduz aşısı", Ucret = 500, SureDakika = 15 },
                    new Hizmet { Ad = "Diş Taşı Temizliği", Aciklama = "Ultrasonik cihaz ile ağız ve diş bakımı", Ucret = 1800, SureDakika = 45 },
                    new Hizmet { Ad = "Cerrahi Operasyon / Kısırlaştırma", Aciklama = "Ameliyathane ortamında cerrahi müdahale", Ucret = 3500, SureDakika = 90 },
                    new Hizmet { Ad = "Tıraş ve Bakım", Aciklama = "Tüy kesimi, tırnak bakımı ve kulak temizliği", Ucret = 750, SureDakika = 40 }
                );
                await context.SaveChangesAsync();
            }

            // 6. Veteriner Hekim Kayıtları ve Hizmet Eşleştirmeleri
            if (!await context.Veterinerler.AnyAsync())
            {
                var vet1 = new Veteriner
                {
                    AdSoyad = "Vet. Hek. Ahmet Yılmaz",
                    UzmanlikAlani = "Cerrahi ve Diş Sağlığı",
                    CalismaBaslangicSaati = new TimeSpan(9, 0, 0),
                    CalismaBitisSaati = new TimeSpan(18, 0, 0),
                    AktifMi = true,
                    KullaniciId = vet1User.Id
                };

                var vet2 = new Veteriner
                {
                    AdSoyad = "Vet. Hek. Ayşe Demir",
                    UzmanlikAlani = "İç Hastalıkları, Aşı ve Koruyucu Hekimlik",
                    CalismaBaslangicSaati = new TimeSpan(10, 0, 0),
                    CalismaBitisSaati = new TimeSpan(19, 0, 0),
                    AktifMi = true,
                    KullaniciId = vet2User.Id
                };

                context.Veterinerler.AddRange(vet1, vet2);
                await context.SaveChangesAsync();

                var tumHizmetler = await context.Hizmetler.ToListAsync();
                foreach (var h in tumHizmetler)
                {
                    context.VeterinerHizmetler.Add(new VeterinerHizmet { VeterinerId = vet1.Id, HizmetId = h.Id });
                    if (!h.Ad.Contains("Cerrahi"))
                    {
                        context.VeterinerHizmetler.Add(new VeterinerHizmet { VeterinerId = vet2.Id, HizmetId = h.Id });
                    }
                }
                await context.SaveChangesAsync();
            }
            else
            {
                var v1 = await context.Veterinerler.FirstOrDefaultAsync(v => v.AdSoyad.Contains("Ahmet"));
                if (v1 != null && string.IsNullOrEmpty(v1.KullaniciId)) v1.KullaniciId = vet1User.Id;

                var v2 = await context.Veterinerler.FirstOrDefaultAsync(v => v.AdSoyad.Contains("Ayşe"));
                if (v2 != null && string.IsNullOrEmpty(v2.KullaniciId)) v2.KullaniciId = vet2User.Id;

                if (!await context.VeterinerHizmetler.AnyAsync())
                {
                    var vets = await context.Veterinerler.ToListAsync();
                    var hizmetler = await context.Hizmetler.ToListAsync();
                    foreach (var v in vets)
                    {
                        foreach (var h in hizmetler)
                        {
                            context.VeterinerHizmetler.Add(new VeterinerHizmet { VeterinerId = v.Id, HizmetId = h.Id });
                        }
                    }
                }
                await context.SaveChangesAsync();
            }
        }
    }
}