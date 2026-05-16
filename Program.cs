using Azure;
using Azure.AI.OpenAI;
using BookStoreAssistant;
using BookStoreAssistant.Books.UseCases.Create;
using BookStoreAssistant.Infrastructure;
using BookStoreAssistant.Infrastructure.Vectors;
using BookStoreAssistant.Workflows;
using BookStoreAssistant.Workflows.Agents;
using Microsoft.EntityFrameworkCore;
using OpenAI.Chat;
using OpenAI.Embeddings;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();

builder.Services.AddOpenApi();
builder.Services.AddSwaggerGen();
var configuration = builder.Configuration;
builder.Services.AddSingleton<AzureOpenAIClient>(_ => new AzureOpenAIClient(
    new Uri(configuration.GetSection("AzureAI:Endpoint").Value ?? throw new InvalidOperationException("AzureAI:Endpoint")),
    new AzureKeyCredential(configuration.GetSection("AzureAI:Key").Value ?? throw new InvalidOperationException("AzureAI:Key"))
));
builder.Services.AddSingleton<ChatClient>(p => p.GetService<AzureOpenAIClient>()!.GetChatClient(
    configuration.GetSection("AzureAI:Deployment").Value ?? throw new InvalidOperationException("AzureAI:Deployment")
));
builder.Services.AddScoped<BookRecommendationAgentBuilder>();
builder.Services.AddScoped<BookOrderAgentBuilder>();
builder.Services.AddScoped<IBookRecommendationService, BookRecommendationService>();
builder.Services.AddScoped<IBookOrderService, BookOrderService>();
builder.Services.AddScoped<OrderBookWorkflowBuilder>();
builder.Services.AddScoped<BookOrderWorkflowRunner>();
builder.Services.AddDbContext<BookAgentDbContext>(options =>
    options.UseNpgsql(configuration.GetConnectionString("DBConnection")));
builder.Services.AddScoped<IConversationStore, DbConversationStore>();
builder.Services.AddSingleton<EmbeddingClient>(p => p.GetService<AzureOpenAIClient>()!.GetEmbeddingClient(
    configuration.GetSection("AzureAI:EmbeddingDeployment").Value
));
builder.Services.AddScoped<IEmbedding, OpenAiEmbedding>();
builder.Services.AddScoped<HttpClient>();
builder.Services.AddScoped<IVectorDbClient>(sp =>
{
    var httpClient = sp.GetRequiredService<HttpClient>();
    return new QdrantClient(httpClient, configuration.GetSection("VectorDb:ApiUrl").Value!);
});
builder.Services.AddScoped<IBookRepository, EfBookRepository>();
builder.Services.AddScoped<IVectorBookRepository, VectorBookRepository>();
builder.Services.AddScoped<CreateBookHandler>();
var app = builder.Build();

await using (var scope = app.Services.CreateAsyncScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<BookAgentDbContext>();
    var vectorDbClient = scope.ServiceProvider.GetRequiredService<IVectorDbClient>();

    await dbContext.Database.MigrateAsync();
    await vectorDbClient.CreateDefaultCollection();
}

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.MapControllers();

app.Run();