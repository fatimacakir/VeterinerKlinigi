namespace VeterinerKlinigi.Models
{
    public class AdminPanelViewModel
    {
        public int ToplamRandevu { get; set; }
        public int BekleyenRandevu { get; set; }
        public int OnaylananRandevu { get; set; }
        public int AktifVeterinerSayisi { get; set; }
        public int HizmetSayisi { get; set; }
        public string? SeciliDurum { get; set; }
        public string? AramaMetni { get; set; }

        public List<Randevu> Randevular { get; set; } = new List<Randevu>();
        public Dictionary<string, string> KullaniciAdlari { get; set; } = new Dictionary<string, string>();
    }
}