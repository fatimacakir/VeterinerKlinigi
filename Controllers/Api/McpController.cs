using Microsoft.AspNetCore.Mvc;
using VeterinerKlinigi.Mcp;

namespace VeterinerKlinigi.Controllers.Api
{
    [ApiController]
    [Route("mcp")]
    public class McpController : ControllerBase
    {
        private readonly IKlinikMcpSunucusu _mcpSunucusu;

        public McpController(IKlinikMcpSunucusu mcpSunucusu)
        {
            _mcpSunucusu = mcpSunucusu;
        }

        [HttpGet]
        [HttpGet("araclar")]
        public IActionResult BilgiVeAraclar()
        {
            return Ok(new
            {
                sunucu = "VeterinerKlinigi-MCP",
                protokol = "MCP / JSON-RPC 2.0",
                ucNokta = "/mcp (POST)",
                araclar = _mcpSunucusu.AraclariListele()
            });
        }

        [HttpPost]
        public async Task<IActionResult> JsonRpc([FromBody] McpIstek istek)
        {
            var yanit = await _mcpSunucusu.IstegiIsleAsync(istek);
            return Ok(yanit);
        }
    }
}