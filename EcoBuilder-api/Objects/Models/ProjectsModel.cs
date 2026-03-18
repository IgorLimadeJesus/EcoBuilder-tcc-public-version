using System.ComponentModel.DataAnnotations.Schema;

namespace EcoBuilder_api.Objects.Models
{
    [Table("projects")]
    public class ProjectsModel
    {
        [Column("id")]
        public int Id { get; set; }
        [Column("name")]
        public string Name { get; set; }
        [Column("description")]
        public string Description { get; set; }
        [Column("construction_area")]
        public Decimal Construction_area { get; set; }
        [Column("location")]
        public string Location { get; set; }
        [Column("created_at")]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        [Column("updated_at")]
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
        [Column("user_id")]
        public Guid UserId { get; set; }
        public UserModel User { get; set; }
    }
}