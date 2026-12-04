using ErpDemo.Web.Data;
using Microsoft.AspNetCore.Localization;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllersWithViews(options =>
{
    options.ModelBindingMessageProvider.SetAttemptedValueIsInvalidAccessor(
        (value, field) => $"{field} alanı için geçerli bir değer giriniz.");
    options.ModelBindingMessageProvider.SetValueMustBeANumberAccessor(
        field => $"{field} alanına bir sayı giriniz.");
    options.ModelBindingMessageProvider.SetValueMustNotBeNullAccessor(
        _ => "Bu alan zorunludur.");
});
builder.Services.AddDbContext<ErpDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("ErpDb")));
builder.Services.AddScoped<ErpDemo.Web.Services.OrderNumberGenerator>();
builder.Services.AddScoped<ErpDemo.Web.Services.MaterialRequirementService>();
builder.Services.AddScoped<ErpDemo.Web.Services.InventoryService>();
builder.Services.AddScoped<ErpDemo.Web.Services.WorkOrderService>();
builder.Services.AddScoped<ErpDemo.Web.Services.ProductionService>();
builder.Services.AddScoped<ErpDemo.Web.Services.SalesOrderService>();
builder.Services.AddScoped<ErpDemo.Web.Services.OrderImportService>();
builder.Services.AddScoped<ErpDemo.Web.Services.CsvExporter>();
builder.Services.AddScoped<ErpDemo.Web.Services.ReportService>();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new Microsoft.OpenApi.Models.OpenApiInfo
    {
        Title = "ERP-demo API", Version = "v1",
        Description = "MES benzeri üretim bildirimi ve iş emri durumu entegrasyonu."
    });
    options.IncludeXmlComments(Path.Combine(AppContext.BaseDirectory, "ErpDemo.Web.xml"));
});
builder.Services.Configure<RequestLocalizationOptions>(options =>
{
    options.SetDefaultCulture("tr-TR")
        .AddSupportedCultures("tr-TR")
        .AddSupportedUICultures("tr-TR");
    // Demo her istekte Türkçe sayı ve tarih biçimini kullanır.
    options.RequestCultureProviders.Clear();
});

var app = builder.Build();
app.UseSwagger();
app.UseSwaggerUI(options => options.SwaggerEndpoint("/swagger/v1/swagger.json", "ERP-demo API v1"));
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}
// Önce şema güncellenir, ardından yalnızca boş tabloya örnek kayıtlar eklenir.
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ErpDbContext>();
    db.Database.Migrate();
    await SeedData.InitializeAsync(db);
}
app.UseRequestLocalization();
app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseAuthorization();
app.MapControllers();
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");
app.Run();

