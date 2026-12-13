using ETLWebApi;
using ETLWebApi.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Standard configuration pipeline: appsettings.json, appsettings.{Environment}.json,
// user secrets and environment variables (e.g. ConnectionStrings__DefaultConnection).
builder.Services.AddDbContext<ETLDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.Configure<EtlOptions>(builder.Configuration.GetSection(EtlOptions.SectionName));
builder.Services.AddScoped<IETLDataService, ETLDataService>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.MapControllers();

app.Run();

// Exposed for WebApplicationFactory-based tests.
public partial class Program { }
