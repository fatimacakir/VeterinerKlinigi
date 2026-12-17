using System.Text.Json;

namespace VeterinerKlinigi.Mcp
{
    public interface IKlinikMcpSunucusu
    {
        List<McpAracTanimi> AraclariListele();
        Task<McpYanit> IstegiIsleAsync(McpIstek istek);
        Task<McpAracCagriSonucu> AracCalistirAsync(string aracAdi, JsonElement? argumanlar = null, string? sahipId = null);
    }
}