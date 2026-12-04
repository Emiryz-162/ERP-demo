namespace ErpDemo.Web.ViewModels;

public class DashboardViewModel
{
    public int MaterialCount { get; set; }
    public int CriticalMaterialCount { get; set; }
    public int OpenOrderCount { get; set; }
    public int OverdueOrderCount { get; set; }
    public int PlannedWorkOrderCount { get; set; }
    public int InProgressWorkOrderCount { get; set; }
    public int TodayMovementCount { get; set; }
}

