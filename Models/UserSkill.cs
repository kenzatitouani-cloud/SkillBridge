
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using System.ComponentModel.DataAnnotations;

namespace SkillBridge.Models
{
    public class UserSkill
    {
        public int UserId { get; set; }

        public int SkillId { get; set; }

        [Required]
        public string Level { get; set; } = "Beginner";

        [ValidateNever]
        public User User { get; set; } = null!;

        [ValidateNever]
        public Skill Skill { get; set; } = null!;
    }
}
