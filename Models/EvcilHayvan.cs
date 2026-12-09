using System.ComponentModel.DataAnnotations;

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

        [StringLength(50)]
        public string? Irk { get; set; }

        [DataType(DataType.Date)]
        public DateTime? DogumTarihi { get; set; }

        [StringLength(1000)]
        public string? AsiVeMuayeneNotlari { get; set; }

        [Required]
        public string SahipId { get; set; } = string.Empty;
        public Kullanici? Sahip { get; set; }

        public ICollection<Randevu> Randevular { get; set; } = new List<Randevu>();
    }
}