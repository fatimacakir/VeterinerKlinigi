using VeterinerKlinigi.DTOs;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Services
{
    public interface IKlinikServisi
    {
        Task<List<HizmetDto>> HizmetleriGetirAsync(string? arama = null, decimal? minUcret = null, decimal? maxUcret = null);
        Task<HizmetDto?> HizmetDetayGetirAsync(int id);

        Task<List<VeterinerDto>> VeterinerleriGetirAsync(string? uzmanlik = null, int? hizmetId = null, bool? sadeceAktif = true);
        Task<VeterinerDto?> VeterinerDetayGetirAsync(int id);
        Task<IslemSonucuDto<MusaitSaatlerDto>> MusaitSaatleriGetirAsync(int veterinerId, int hizmetId, DateTime tarih);

        Task<List<RandevuDto>> RandevulariGetirAsync(
            DateTime? baslangic = null,
            DateTime? bitis = null,
            RandevuDurumu? durum = null,
            int? veterinerId = null,
            string? sahipId = null);

        Task<IslemSonucuDto<RandevuDto>> RandevuOlusturAsync(RandevuOlusturDto dto, string kullaniciId, bool adminMi = false);
        Task<IslemSonucuDto<bool>> RandevuIptalEtAsync(int randevuId, string kullaniciId, bool adminMi = false);

        Task<List<AsiKaydiDto>> YaklasanAsilariGetirAsync(int gunSayisi = 30, string? sahipId = null);
        Task<KlinikOzetDto> KlinikOzetGetirAsync();
    }
}