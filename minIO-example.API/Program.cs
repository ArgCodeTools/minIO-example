using Minio;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();

// Add Swagger/OpenAPI
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new Microsoft.OpenApi.Models.OpenApiInfo
    {
        Title = "MinIO Example API",
        Version = "v1",
        Description = "API para demostrar operaciones con MinIO - Upload y Download de archivos"
    });
    
    var xmlFilename = $"{System.Reflection.Assembly.GetExecutingAssembly().GetName().Name}.xml";
    c.IncludeXmlComments(Path.Combine(AppContext.BaseDirectory, xmlFilename));
});

// Add Minio using configuration
var minioConfig = builder.Configuration.GetSection("MinIO");
string endpoint = minioConfig["Endpoint"] ?? "localhost:9000";
string accessKey = minioConfig["AccessKey"] ?? "minioadmin";
string secretKey = minioConfig["SecretKey"] ?? "minioadmin";
bool useSSL = minioConfig.GetValue<bool>("UseSSL");

builder.Services.AddMinio(configureClient => configureClient
    .WithEndpoint(endpoint)
    .WithCredentials(accessKey, secretKey)
    .WithSSL(useSSL)
    .Build());

var app = builder.Build();

// Configure the HTTP request pipeline
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// Enable HTTPS redirection
app.UseHttpsRedirection();

app.MapControllers();

app.Run();
