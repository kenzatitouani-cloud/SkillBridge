
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace SkillBridge.Models
{
    public class ProjectSkill
    {
        public int ProjectId { get; set; }

        public int SkillId { get; set; }

        [ValidateNever]
        public Project Project { get; set; } = null!;

        [ValidateNever]
        public Skill Skill { get; set; } = null!;
    }
}
