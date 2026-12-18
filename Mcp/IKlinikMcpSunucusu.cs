using System.Text.Json;

namespace VeterinerKlinigi.Mcp
{
    public interface IKlinikMcpSunucusu
    {
        List<McpAracTanimi> AraclariListele();
        Task<McpYanit> IstegiIsleAsync(McpIstek istek, string? sahipId = null, bool adminMi = false, bool veterinerMi = false);
        Task<McpAracCagriSonucu> AracCalistirAsync(string aracAdi, JsonElement? argumanlar = null, string? sahipId = null, bool adminMi = false, bool veterinerMi = false);
    }
}