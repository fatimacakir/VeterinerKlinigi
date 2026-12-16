using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.DTOs
{
    public class RandevuDto
    {
        public int Id { get; set; }
        public int EvcilHayvanId { get; set; }
        public string EvcilHayvanAdi { get; set; } = string.Empty;
        public string EvcilHayvanTuru { get; set; } = string.Empty;
        public string SahipAdSoyad { get; set; } = string.Empty;
        public int VeterinerId { get; set; }
        public string VeterinerAdSoyad { get; set; } = string.Empty;
        public int HizmetId { get; set; }
        public string HizmetAdi { get; set; } = string.Empty;
        public decimal HizmetUcreti { get; set; }
        public int SureDakika { get; set; }
        public DateTime RandevuTarihi { get; set; }
        public string Durum { get; set; } = string.Empty;
        public string? SikayetVeNot { get; set; }
        public string? MuayeneNotu { get; set; }
    }

    public class RandevuOlusturDto
    {
        [Required]
        public int EvcilHayvanId { get; set; }

        [Required]
        public int VeterinerId { get; set; }

        [Required]
        public int HizmetId { get; set; }

        [Required]
        public DateTime Tarih { get; set; }

        [Required]
        public string Saat { get; set; } = "09:00";

        [StringLength(500)]
        public string? SikayetVeNot { get; set; }
    }

    public class IslemSonucuDto<T>
    {
        public bool Basarili { get; set; }
        public string? HataAlani { get; set; }
        public string? Mesaj { get; set; }
        public T? Veri { get; set; }
    }
}