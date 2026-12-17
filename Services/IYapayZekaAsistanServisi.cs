namespace VeterinerKlinigi.Services
{
    public class AsistanSoruDto
    {
        public string Soru { get; set; } = string.Empty;
    }

    public class AsistanYanitDto
    {
        public string Yanit { get; set; } = string.Empty;
        public List<string> KullanilanMcpAraclari { get; set; } = new();
        public string KaynakModu { get; set; } = "Yerel Akıllı Asistan + MCP";
    }

    public interface IYapayZekaAsistanServisi
    {
        Task<AsistanYanitDto> SoruSorAsync(string soru, string? kullaniciId = null, bool yetkiliMi = false);
    }
}