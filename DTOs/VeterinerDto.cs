namespace VeterinerKlinigi.DTOs
{
    public class VeterinerDto
    {
        public int Id { get; set; }
        public string AdSoyad { get; set; } = string.Empty;
        public string UzmanlikAlani { get; set; } = string.Empty;
        public string CalismaBaslangic { get; set; } = string.Empty;
        public string CalismaBitis { get; set; } = string.Empty;
        public bool AktifMi { get; set; }
        public List<string> VerdigiHizmetler { get; set; } = new();
    }

    public class MusaitSaatlerDto
    {
        public int VeterinerId { get; set; }
        public string VeterinerAdSoyad { get; set; } = string.Empty;
        public int HizmetId { get; set; }
        public string HizmetAdi { get; set; } = string.Empty;
        public string Tarih { get; set; } = string.Empty;
        public List<string> MusaitSaatler { get; set; } = new();
    }
}