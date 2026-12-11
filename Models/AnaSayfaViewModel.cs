namespace VeterinerKlinigi.Models
{
    public class AnaSayfaViewModel
    {
        public List<Veteriner> Veterinerler { get; set; } = new List<Veteriner>();
        public List<Hizmet> Hizmetler { get; set; } = new List<Hizmet>();
    }
}