using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Models
{
    public class Hizmet
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Hizmet adı zorunludur.")]
        [StringLength(100)]
        public string Ad { get; set; } = string.Empty;

        [StringLength(500)]
        public string? Aciklama { get; set; }

        [Range(0, 100000)]
        public decimal Ucret { get; set; }

        [Range(5, 480)]
        public int SureDakika { get; set; } = 30;

        public ICollection<Randevu> Randevular { get; set; } = new List<Randevu>();
    }
}