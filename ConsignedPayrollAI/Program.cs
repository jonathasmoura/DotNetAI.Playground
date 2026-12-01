using ConsignedPayrollAI.Domain.Interfaces;
using ConsignedPayrollAI.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using OllamaSharp;
using PayrollLoanAI.Application;
using PayrollLoanAI.Infrastructure;
using PayrollLoanAI.Services;

var services = new ServiceCollection();

// Infrastructure (SQL Server 2022)
services.AddDbContext<PayrollLoanContext>(options =>
	options.UseSqlServer(@"Server=localhost;Database=DbConsiganoRag;User Id=sa;Password=password_strong;TrustServerCertificate=True"));

services.AddScoped<IPayrollLoanRulesRepository, PayrollLoanRulesRepository>();

// AI / Ollama
var httpClient = new HttpClient
{
	BaseAddress = new Uri("http://localhost:11434"),
	Timeout = TimeSpan.FromMinutes(5)
};

services.AddSingleton<IEmbeddingGenerator<string, Embedding<float>>>(_ =>
	new OllamaApiClient(httpClient, "nomic-embed-text"));

services.AddSingleton<IChatClient>(_ =>
	new ChatClientBuilder(new OllamaApiClient(httpClient, "qwen2.5:1.5b"))
		.UseFunctionInvocation()
		.Build());

// Application
services.AddSingleton<PayrollLoanSkills>();
services.AddScoped<PayrollAgentService>();

var serviceProvider = services.BuildServiceProvider();

// Database Initialization & Seed
using var scope = serviceProvider.CreateScope();
var dbContext = scope.ServiceProvider.GetRequiredService<PayrollLoanContext>();
await dbContext.Database.EnsureCreatedAsync();

var agentService = scope.ServiceProvider.GetRequiredService<PayrollAgentService>();
await agentService.InitializeKnowledgeBaseAsync();

// Prepara o índice vetorial DiskANN para o VECTOR_SEARCH
await dbContext.EnsureDiskAnnIndexAsync();

// Console UI
Console.WriteLine("\n=== Assistente de Crédito Consignado (Clean Architecture) ===");
Console.WriteLine("Digite 'sair' para encerrar.\n");

while (true)
{
	Console.ForegroundColor = ConsoleColor.Green;
	Console.Write("Você: ");
	Console.ResetColor();

	string? question = Console.ReadLine();
	if (string.IsNullOrWhiteSpace(question) || question.Equals("sair", StringComparison.OrdinalIgnoreCase))
		break;

	string answer = await agentService.AnswerAsync(question);
	Console.WriteLine($"\nAgente: {answer}\n");
}