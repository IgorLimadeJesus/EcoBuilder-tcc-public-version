namespace EcoBuilder_api.Objects.DTOs
{
    public class MaterialDTO
    {
        public string Name { get; set; }
        public string Unit { get; set; }
        public decimal Emission_factor { get; set; }
        public string Source { get; set; }
        public decimal Density { get; set; }
        public Guid UserId { get; set; }
    }
}

