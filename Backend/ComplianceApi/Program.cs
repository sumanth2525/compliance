using Microsoft.EntityFrameworkCore;
using ComplianceApi.Data;
using ComplianceApi.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Configure CORS for Angular UI
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAngular", policy =>
    {
        policy.WithOrigins("http://localhost:4200")
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});

// Database contexts
builder.Services.AddDbContext<AlphaDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("AlphaDb")));

// HTTP Client for external API calls
builder.Services.AddHttpClient();

// Register services
builder.Services.AddScoped<IAdverseMediaIngestionService, AdverseMediaIngestionService>();
builder.Services.AddScoped<IDatagenService, DatagenService>();

var app = builder.Build();

// Configure the HTTP request pipeline
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseCors("AllowAngular");
app.UseAuthorization();
app.MapControllers();

app.Run();

