using System.Net.Http.Headers;
using Mes.Api.Erp;
using Mes.Infrastructure;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddDbContext<MesDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("MesDb")));
builder.Services.AddCors(options =>
    options.AddDefaultPolicy(policy => policy
        .WithOrigins("http://localhost:4200")
        .AllowAnyHeader()
        .AllowAnyMethod()));

// The ERP connection is optional: without a token the MES works on its own.
var erpUrl = builder.Configuration["Erp:BaseUrl"];
var erpToken = builder.Configuration["Erp:Token"];

if (!string.IsNullOrWhiteSpace(erpUrl) && !string.IsNullOrWhiteSpace(erpToken))
{
    builder.Services.AddHttpClient<ErpClient>(client =>
    {
        client.BaseAddress = new Uri(erpUrl);
        client.Timeout = TimeSpan.FromSeconds(10);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", erpToken);
        client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
    });
    builder.Services.AddHostedService<ErpSyncWorker>();
}

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();
app.UseCors();
app.UseAuthorization();
app.MapControllers();

app.Run();