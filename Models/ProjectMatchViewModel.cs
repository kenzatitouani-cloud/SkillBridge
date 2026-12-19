
using SkillBridge.Models;

namespace SkillBridge.Models
{
    public class ProjectMatchViewModel
    {
        public Project Project { get; set; } = null!;

        public int MatchPercentage { get; set; }

        public List<string> MatchedSkills { get; set; } = new();

        public List<string> MissingSkills { get; set; } = new();
    }
}
