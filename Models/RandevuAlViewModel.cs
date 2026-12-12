using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace VeterinerKlinigi.Models
{
    public class RandevuAlViewModel
    {
        [Required(ErrorMessage = "Lütfen evcil hayvanınızı seçiniz.")]
        public int EvcilHayvanId { get; set; }

        [Required(ErrorMessage = "Lütfen bir veteriner hekim seçiniz.")]
        public int VeterinerId { get; set; }

        [Required(ErrorMessage = "Lütfen almak istediğiniz hizmeti seçiniz.")]
        public int HizmetId { get; set; }

        [Required(ErrorMessage = "Lütfen randevu tarihini seçiniz.")]
        [DataType(DataType.Date)]
        public DateTime Tarih { get; set; } = DateTime.Today.AddDays(1);

        [Required(ErrorMessage = "Lütfen randevu saatini seçiniz.")]
        public string Saat { get; set; } = string.Empty;

        [StringLength(500, ErrorMessage = "Not alanı en fazla 500 karakter olabilir.")]
        public string? SikayetVeNot { get; set; }

        public List<SelectListItem> EvcilHayvanlar { get; set; } = new List<SelectListItem>();
        public List<SelectListItem> Veterinerler { get; set; } = new List<SelectListItem>();
        public List<SelectListItem> Hizmetler { get; set; } = new List<SelectListItem>();
    }
}