using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace VeterinerKlinigi.Models
{
    public class EvcilHayvan
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Evcil hayvan adı zorunludur.")]
        [StringLength(50)]
        public string Ad { get; set; } = string.Empty;

        [Required(ErrorMessage = "Tür bilgisi zorunludur.")]
        [StringLength(50)]
        public string Tur { get; set; } = string.Empty;

        [Required(ErrorMessage = "Irk bilgisi zorunludur.")]
        [StringLength(50)]
        public string Irk { get; set; } = string.Empty;

        [Required(ErrorMessage = "Doğum tarihi zorunludur.")]
        [DataType(DataType.Date)]
        public DateTime DogumTarihi { get; set; } = DateTime.Today.AddYears(-1);

        [Required(ErrorMessage = "Kilo bilgisi zorunludur.")]
        [Range(0.1, 500, ErrorMessage = "Kilo 0.1 ile 500 kg arasında olmalıdır.")]
        public double Kilo { get; set; } = 1.0;

        [StringLength(250)]
        public string? FotoUrl { get; set; }

        [Required]
        public string SahipId { get; set; } = string.Empty;

        [ForeignKey("SahipId")]
        public Kullanici? Sahip { get; set; }

        public ICollection<AsiKaydi> AsiKayitlari { get; set; } = new List<AsiKaydi>();
    }
}