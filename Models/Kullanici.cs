using Microsoft.AspNetCore.Identity;

namespace VeterinerKlinigi.Models
{
    public class Kullanici : IdentityUser
    {
        public string AdSoyad { get; set; } = string.Empty;
    }
}