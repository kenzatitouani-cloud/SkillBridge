
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace SkillBridge.Models
{
    public class Skill
    {
        [Key]
        public int SkillId { get; set; }

        [Required]
        [StringLength(100)]
        public string Name { get; set; } = string.Empty;

        [StringLength(100)]
        public string? Category { get; set; }

        // Utilisateurs possédant cette compétence
        public ICollection<UserSkill> UserSkills { get; set; }
            = new List<UserSkill>();

        // Projets nécessitant cette compétence
        public ICollection<ProjectSkill> ProjectSkills { get; set; }
            = new List<ProjectSkill>();
    }
}
