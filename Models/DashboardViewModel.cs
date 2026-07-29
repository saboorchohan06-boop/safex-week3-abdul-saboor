namespace SafexWeek3project.Models
{
    public class DashboardViewModel
    {
        public int TotalVideos { get; set; }
        public int KidsVideos { get; set; }
        public int GeneralVideos { get; set; }
        public int PendingRecommendations { get; set; }
        public int PublishedVideos { get; set; }
        public int DraftVideos { get; set; }
        public int Users { get; set; }
        public int Categories { get; set; }
        public int ActiveCategories { get; set; }
        public int RecentVideos { get; set; }
        public int WeeklyGrowth { get; set; }
        public List<int> WeeklyVideoCounts { get; set; } = new();
    }
}
