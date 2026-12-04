using ErpDemo.Web.Controllers;
using ErpDemo.Web.Data;
using ErpDemo.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace ErpDemo.Tests;

public class HomeControllerTests
{
    [Fact]
    public async Task DashboardCountsMaterialsAndCriticalStock()
    {
        await using var db = TestDatabase.Create();
        SeedData.Initialize(db);

        var result = Assert.IsType<ViewResult>(await new HomeController(db).Index());
        var model = Assert.IsType<DashboardViewModel>(result.Model);
        Assert.Equal(15, model.MaterialCount);
        Assert.Equal(3, model.CriticalMaterialCount);
        Assert.Equal(3, model.OpenOrderCount);
        Assert.Equal(2, model.OverdueOrderCount);
    }
}

