
using System.Collections.Generic;

namespace SkillBridge.Models
{
    public class AnalyticsViewModel
    {
        // Indicateurs principaux
        public int TotalProjects { get; set; }
        public int OpenProjects { get; set; }
        public int CompletedProjects { get; set; }
        public int TotalApplications { get; set; }
        public int TotalUsers { get; set; }
        public int ActiveUsers { get; set; }
        public int TotalTeams { get; set; }
        public int TotalTasks { get; set; }

        // Candidatures
        public int PendingApplications { get; set; }
        public int AcceptedApplications { get; set; }
        public int RejectedApplications { get; set; }

        // Tâches
        public int TodoTasks { get; set; }
        public int InProgressTasks { get; set; }
        public int DoneTasks { get; set; }

        // Listes pour les graphiques
        public List<AnalyticsItemViewModel> ApplicationStats { get; set; } = new();
        public List<AnalyticsItemViewModel> TaskStats { get; set; } = new();
        public List<AnalyticsItemViewModel> PopularSkills { get; set; } = new();
        public List<AnalyticsItemViewModel> MonthlyProjects { get; set; } = new();
    }

    public class AnalyticsItemViewModel
    {
        public string Label { get; set; } = string.Empty;
        public int Value { get; set; }
    }
}

