using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Models
{
    public enum RandevuDurumu
    {
        Beklemede = 0,
        Onaylandi = 1,
        Reddedildi = 2,
        Tamamlandi = 3,
        IptalEdildi = 4
    }

    public class Randevu
    {
        public int Id { get; set; }

        [Required]
        public int EvcilHayvanId { get; set; }
        public EvcilHayvan? EvcilHayvan { get; set; }

        [Required]
        public int VeterinerId { get; set; }
        public Veteriner? Veteriner { get; set; }

        [Required]
        public int HizmetId { get; set; }
        public Hizmet? Hizmet { get; set; }

        [Required]
        public DateTime RandevuTarihi { get; set; }

        [StringLength(500)]
        public string? SikayetVeNot { get; set; }

        [StringLength(1000)]
        public string? MuayeneNotu { get; set; }

        public RandevuDurumu Durum { get; set; } = RandevuDurumu.Beklemede;
    }
}