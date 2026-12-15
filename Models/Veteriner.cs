using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Models
{
    public class Veteriner
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Ad Soyad zorunludur.")]
        [StringLength(100)]
        public string AdSoyad { get; set; } = string.Empty;

        [Required(ErrorMessage = "Uzmanlık alanı zorunludur.")]
        [StringLength(100)]
        public string UzmanlikAlani { get; set; } = string.Empty;

        public TimeSpan CalismaBaslangicSaati { get; set; } = new TimeSpan(9, 0, 0);
        public TimeSpan CalismaBitisSaati { get; set; } = new TimeSpan(18, 0, 0);
        public bool AktifMi { get; set; } = true;

        public string? KullaniciId { get; set; }

        public ICollection<VeterinerHizmet> VeterinerHizmetler { get; set; } = new List<VeterinerHizmet>();
    }
}