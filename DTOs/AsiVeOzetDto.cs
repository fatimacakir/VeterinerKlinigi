namespace VeterinerKlinigi.DTOs
{
    public class AsiKaydiDto
    {
        public int Id { get; set; }
        public int EvcilHayvanId { get; set; }
        public string EvcilHayvanAdi { get; set; } = string.Empty;
        public string AsiAdi { get; set; } = string.Empty;
        public DateTime YapildigiTarih { get; set; }
        public DateTime? SonrakiDozTarihi { get; set; }
        public string? Notlar { get; set; }
    }

    public class KlinikOzetDto
    {
        public int ToplamRandevu { get; set; }
        public int BekleyenRandevu { get; set; }
        public int OnaylananRandevu { get; set; }
        public int TamamlananRandevu { get; set; }
        public int AktifVeterinerSayisi { get; set; }
        public int HizmetSayisi { get; set; }
        public int KayitliEvcilHayvanSayisi { get; set; }
        public int YaklasanAsiSayisi { get; set; }
    }
}