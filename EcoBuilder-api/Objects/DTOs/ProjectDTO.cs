namespace EcoBuilder_api.Objects.DTOs
{
    public class ProjectDTO
    {
        public string Name { get; set; }
        public string Description { get; set; }
        public Decimal Construction_area { get; set; }
        public string Location { get; set; }
        public Guid UserId { get; set; }
    }
}