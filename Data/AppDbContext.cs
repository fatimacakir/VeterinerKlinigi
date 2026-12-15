using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Data
{
    public class AppDbContext : IdentityDbContext<Kullanici>
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }

        public DbSet<EvcilHayvan> EvcilHayvanlar { get; set; }
        public DbSet<Veteriner> Veterinerler { get; set; }
        public DbSet<Hizmet> Hizmetler { get; set; }
        public DbSet<Randevu> Randevular { get; set; }
        public DbSet<AsiKaydi> AsiKayitlari { get; set; }
        public DbSet<VeterinerHizmet> VeterinerHizmetler { get; set; }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            builder.Entity<VeterinerHizmet>()
                .HasKey(vh => new { vh.VeterinerId, vh.HizmetId });

            builder.Entity<VeterinerHizmet>()
                .HasOne(vh => vh.Veteriner)
                .WithMany(v => v.VeterinerHizmetler)
                .HasForeignKey(vh => vh.VeterinerId);

            builder.Entity<VeterinerHizmet>()
                .HasOne(vh => vh.Hizmet)
                .WithMany(h => h.VeterinerHizmetler)
                .HasForeignKey(vh => vh.HizmetId);
        }
    }
}