using ConsignedPayrollAI.Domain;
using ConsignedPayrollAI.Domain.Interfaces;
using Microsoft.Data.SqlTypes;
using Microsoft.Extensions.AI;
using PayrollLoanAI.Application;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Numerics.Tensors;
using System.Text;

namespace PayrollLoanAI.Services
{
	public class PayrollAgentService
	{
		private readonly IPayrollLoanRulesRepository _repository;
		private readonly IEmbeddingGenerator<string, Embedding<float>> _embedder;
		private readonly IChatClient _agent;
		private readonly ChatOptions _agentOptions;
		private readonly List<ChatMessage> _history = [];

		public PayrollAgentService(
			IPayrollLoanRulesRepository repository,
			IEmbeddingGenerator<string, Embedding<float>> embedder,
			IChatClient agent,
			PayrollLoanSkills skills)
		{
			_repository = repository;
			_embedder = embedder;
			_agent = agent;

			_agentOptions = new ChatOptions
			{
				Tools =
				[
					AIFunctionFactory.Create(skills.CalculateAvailableMargin),
				AIFunctionFactory.Create(skills.SimulatePriceLoan)
				]
			};
		}

		public async Task InitializeKnowledgeBaseAsync()
		{
			if (await _repository.HasRulesAsync()) return;

			Console.WriteLine("Indexando regras de convênios no SQL Server...");
			var initialRules = new (string Agreement, string Description)[]
			{
		("INSS", "INSS: A margem consignável total é de 45%, sendo 35% exclusivos para empréstimo pessoal consignado, 5% para cartão de crédito consignado e 5% para cartão benefício."),
		("INSS", "INSS: O prazo máximo para pagamento de empréstimo consignado é de 84 meses. A idade máxima do tomador na data da contratação somada ao prazo não pode ultrapassar 80 anos."),
		("INSS", "INSS: Benefícios de Prestação Continuada (BPC/LOAS - espécie 87 e 88) possuem margem de 35% (30% empréstimo e 5% cartão) e exigem prazo de reflexão de 5 dias úteis após a averbação."),
		("SIAPE", "SIAPE (Servidores Federais): A margem consignável é de 45%, dividida em 35% para empréstimos/financiamentos, 5% para cartão consignado e 5% para cartão benefício, com prazo máximo de até 96 meses."),
		("IPE/RS", "Governo do RS (IPE / Tesouro Estadual): Servidores ativos e inativos do Rio Grande do Sul possuem margem de até 35% para empréstimo consignado, sujeita à averbação no portal RHE.")
			};

			foreach (var item in initialRules)
			{
				// Aplica o prefixo de tarefa do nomic-embed-text para documentos
				var vector = await _embedder.GenerateVectorAsync($"search_document: {item.Description}");
				await _repository.AddAsync(new PayrollLoanRule
				{
					Agreement = item.Agreement,
					Description = item.Description,
					Vector = new SqlVector<float>(vector)
				});
			}

			await _repository.SaveChangesAsync();
		}

		public async Task<string> AnswerAsync(string question)
		{
			// Aplica o prefixo de tarefa do nomic-embed-text para consultas
			var questionVector = await _embedder.GenerateVectorAsync($"search_query: {question}");

			// Comparativo em tempo real: Exato (VECTOR_DISTANCE) vs Aproximado (VECTOR_SEARCH + DiskANN)
			var swExact = Stopwatch.StartNew();
			var exactRules = await _repository.SearchSimilarAsync(questionVector, topK: 3);
			swExact.Stop();

			var swApprox = Stopwatch.StartNew();
			var relevantRules = await _repository.SearchSimilarApproxAsync(questionVector, topK: 3);
			swApprox.Stop();

			Console.ForegroundColor = ConsoleColor.DarkGray;
			Console.WriteLine($"[RAG Debug] VECTOR_DISTANCE: {swExact.ElapsedMilliseconds}ms (IDs: {string.Join(", ", exactRules.Select(r => r.Id))})");
			Console.WriteLine($"[RAG Debug] VECTOR_SEARCH:   {swApprox.ElapsedMilliseconds}ms (IDs: {string.Join(", ", relevantRules.Select(r => r.Id))})");
			Console.ResetColor();

			string ragContext = relevantRules.Any()
				? string.Join("\n- ", relevantRules.Select(r => r.Description))
				: "Nenhuma regra específica encontrada na base.";

			var systemMessage = new ChatMessage(ChatRole.System, $"""
        Você é um especialista em crédito consignado (INSS, SIAPE e Estaduais).
        Responda de forma clara, objetiva e em português do Brasil.
        Sempre que precisar calcular margem ou simular parcelas, USE AS FERRAMENTAS (Skills) disponíveis. Nunca faça contas de cabeça.
        Baseie suas respostas sobre regras nas informações recuperadas abaixo:
        - {ragContext}
        """);

			_history.Add(new ChatMessage(ChatRole.User, question));

			List<ChatMessage> messagesToSend = [systemMessage, .. _history.TakeLast(6)];

			var response = await _agent.GetResponseAsync(messagesToSend, _agentOptions);
			string responseText = response.Text ?? "Não consegui gerar uma resposta.";

			_history.Add(new ChatMessage(ChatRole.Assistant, responseText));
			return responseText;
		}

	}
}
