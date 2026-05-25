using HouseholdCleaning.Api.BackgroundServices;
using HouseholdCleaning.Api.Filters;
using HouseholdCleaning.Api.Services;
using SqlSugar;
using Swashbuckle.AspNetCore.SwaggerGen;
using Swashbuckle.AspNetCore.SwaggerUI;

var builder = WebApplication.CreateBuilder(args);

// ==================== SqlSugar ====================
builder.Services.AddSingleton<ISqlSugarClient>(sp =>
{
    var config = builder.Configuration.GetConnectionString("Default");
    var client = new SqlSugarClient(new ConnectionConfig()
    {
        ConnectionString = config,
        DbType = DbType.MySql,
        IsAutoCloseConnection = true,
        InitKeyType = InitKeyType.Attribute
    });
    return client;
});

// ==================== Services ====================
builder.Services.AddScoped<RoomService>();
builder.Services.AddScoped<ScheduleService>();
builder.Services.AddScoped<ScheduleRequestService>();
builder.Services.AddScoped<VacationPauseService>();
builder.Services.AddScoped<ConfigChangeService>();
builder.Services.AddScoped<TemplateService>();
builder.Services.AddScoped<NotificationService>();
builder.Services.AddScoped<StatisticsService>();

// ==================== HttpClient ====================
builder.Services.AddHttpClient();

// ==================== Controllers + Filters ====================
builder.Services.AddControllers(options =>
{
    options.Filters.Add<GlobalExceptionFilter>();
    options.Filters.Add<AuthFilter>();
});

// ==================== CORS ====================
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

// ==================== Swagger ====================
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// ==================== Background Service ====================
builder.Services.AddHostedService<ScheduleGeneratorService>();

var app = builder.Build();

// ==================== Middleware Pipeline ====================
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors();

app.MapControllers();

app.Run();
