using Microsoft.EntityFrameworkCore;
using YurtDestek.Core.Interfaces;
using YurtDestek.Data.Context;
using YurtDestek.Data.Repositories;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();

// PostgreSQL baglantisi
var connectionString =
    builder.Configuration.GetConnectionString(
        "YurtDestekConnection")
    ?? throw new InvalidOperationException(
        "Veritabani baglanti bilgisi bulunamadi.");

builder.Services.AddDbContext<YurtDestekDbContext>(
    options => options.UseNpgsql(connectionString));

// Generic Repository
builder.Services.AddScoped(
    typeof(IRepository<>),
    typeof(Repository<>));

var app = builder.Build();

app.UseHttpsRedirection();

app.MapControllers();

app.Run();