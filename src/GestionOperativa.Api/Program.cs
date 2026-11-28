using GestionOperativa.Infrastructure;
using GestionOperativa.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddInfrastructure(builder.Configuration);   // <-- nueva

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();

    using var scope = app.Services.CreateScope();             // <-- nueva
    await DbSeeder.SeedAsync(scope.ServiceProvider);          // <-- nueva
}

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();
app.Run();