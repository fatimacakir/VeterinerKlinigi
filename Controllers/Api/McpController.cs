using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinigi.Mcp;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Controllers.Api
{
    [ApiController]
    [Route("mcp")]
    [Authorize]
    public class McpController : ControllerBase
    {
        private readonly IKlinikMcpSunucusu _mcpSunucusu;
        private readonly UserManager<Kullanici> _userManager;

        public McpController(IKlinikMcpSunucusu mcpSunucusu, UserManager<Kullanici> userManager)
        {
            _mcpSunucusu = mcpSunucusu;
            _userManager = userManager;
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
                yetkilendirme = "Giriş yapmış kullanıcı gerekli",
                araclar = _mcpSunucusu.AraclariListele()
            });
        }

        [HttpPost]
        public async Task<IActionResult> JsonRpc([FromBody] McpIstek istek)
        {
            var kullaniciId = _userManager.GetUserId(User);
            if (kullaniciId == null) return Unauthorized();

            var adminMi = User.IsInRole("Admin");
            var veterinerMi = User.IsInRole("Veteriner");

            var yanit = await _mcpSunucusu.IstegiIsleAsync(istek, kullaniciId, adminMi, veterinerMi);
            return Ok(yanit);
        }
    }
}