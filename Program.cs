var builder = WebApplication.CreateBuilder(args);

// Permite que a aplicação utilize controllers.
builder.Services.AddControllers();

// Permite descobrir e documentar os endpoints.
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

// O Swagger ficará disponível no ambiente de desenvolvimento.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// Redireciona requisições HTTP para HTTPS.
app.UseHttpsRedirection();

// Faz a aplicação reconhecer as rotas dos controllers.
app.MapControllers();

// Inicia a aplicação.
app.Run();
