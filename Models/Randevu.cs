using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Models
{
    public enum RandevuDurumu
    {
        Beklemede = 0,
        Onaylandi = 1,
        Tamamlandi = 2,
        IptalEdildi = 3
    }

    public class Randevu
    {
        public int Id { get; set; }

        [Required]
        [DataType(DataType.Date)]
        public DateTime RandevuTarihi { get; set; }

        [Required]
        public TimeSpan RandevuSaati { get; set; }

        public RandevuDurumu Durum { get; set; } = RandevuDurumu.Beklemede;

        [StringLength(500)]
        public string? SikayetVeNot { get; set; }

        [Required]
        public int EvcilHayvanId { get; set; }
        public EvcilHayvan? EvcilHayvan { get; set; }

        [Required]
        public int VeterinerId { get; set; }
        public Veteriner? Veteriner { get; set; }

        [Required]
        public int HizmetId { get; set; }
        public Hizmet? Hizmet { get; set; }
    }
}