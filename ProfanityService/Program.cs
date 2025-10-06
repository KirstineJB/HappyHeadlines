using Microsoft.EntityFrameworkCore;
using ProfanityService.Data;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddDbContext<ProfanityDbContext>(opt =>
    opt.UseSqlServer(builder.Configuration.GetConnectionString("ProfanityDatabase")));

var app = builder.Build();
if (app.Environment.IsDevelopment() || Environment.GetEnvironmentVariable("DOTNET_ENVIRONMENT") == "Docker")
{
    app.UseSwagger(); app.UseSwaggerUI();
}
app.MapControllers();
app.Run();