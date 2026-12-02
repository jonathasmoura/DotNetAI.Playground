using ConsignedPayrollAI.Domain;
using ConsignedPayrollAI.Domain.Interfaces;
using Microsoft.Data.SqlTypes;
using Microsoft.Extensions.AI;
using PayrollLoanAI.Application;
using System.Diagnostics;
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
				Temperature = 0.1f, // Reduz criatividade e evita alucinações em regras financeiras
				MaxOutputTokens = 512, // Limita o tamanho da resposta para evitar lentidão na CPU
				FrequencyPenalty = 0.7f, // Impede o loop de repetição ("6. Não há prazo... 7. Não há prazo...")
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
				("IPE/RS", "Governo do RS (IPE / Tesouro Estadual): Servidores ativos e inativos do Rio Grande do Sul possuem margem de até 35% para empréstimo consignado, sujeita à averbação no portal RHE."),
				("INSS", "INSS Espécie 32 (Aposentadoria por Invalidez Permanente): Possui margem consignável de 35% para empréstimo, não exige prazo de reflexão e dispensa representante legal se o titular for capaz."),
				("INSS", "INSS Espécie 87 (BPC/LOAS Idoso): Possui margem consignável de 30% para empréstimo, exige prazo de reflexão obrigatório de 5 dias úteis após a averbação e bloqueia contratação por procurador.")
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
			// 1. Gera o vetor da consulta com prefixo assimétrico
			var questionVector = await _embedder.GenerateVectorAsync($"search_query: {question}");

			// 2. Extração de metadado (Convênio) para pré-filtragem estruturada no SQL
			string? agreementFilter = question.Contains("INSS", StringComparison.OrdinalIgnoreCase) ? "INSS"
				: question.Contains("SIAPE", StringComparison.OrdinalIgnoreCase) ? "SIAPE"
				: question.Contains("IPE", StringComparison.OrdinalIgnoreCase) || question.Contains("RS", StringComparison.OrdinalIgnoreCase) ? "IPE/RS"
				: null;

			// 3. Benchmark comparativo: k-NN vs ANN vs Busca Híbrida (Metadados + Vetor + Léxico)
			var swExact = Stopwatch.StartNew();
			var exactRules = await _repository.SearchSimilarAsync(questionVector, topK: 3);
			swExact.Stop();

			var swApprox = Stopwatch.StartNew();
			var approxRules = await _repository.SearchSimilarApproxAsync(questionVector, topK: 3);
			swApprox.Stop();

			var swHybrid = Stopwatch.StartNew();
			var relevantRules = await _repository.SearchHybridAsync(questionVector, question, agreementFilter, topK: 1);
			swHybrid.Stop();

			Console.ForegroundColor = ConsoleColor.DarkGray;
			Console.WriteLine($"[RAG Debug] VECTOR_DISTANCE (k-NN): {swExact.ElapsedMilliseconds}ms | IDs: {string.Join(", ", exactRules.Select(r => r.Id))}");
			Console.WriteLine($"[RAG Debug] VECTOR_SEARCH   (ANN):  {swApprox.ElapsedMilliseconds}ms | IDs: {string.Join(", ", approxRules.Select(r => r.Id))}");
			Console.WriteLine($"[RAG Debug] HYBRID SEARCH   (Filtro: {agreementFilter ?? "Nenhum"}): {swHybrid.ElapsedMilliseconds}ms | IDs: {string.Join(", ", relevantRules.Select(r => r.Id))}");
			Console.ResetColor();

			string ragContext = relevantRules.Any()
				? string.Join("\n- ", relevantRules.Select(r => r.Description))
				: "Nenhuma regra específica encontrada na base.";

			// 4. Guardrails estritos para evitar contaminação de contexto e alucinações
			var systemMessage = new ChatMessage(ChatRole.System, $"""
				Você é um assistente estrito de crédito consignado.
				REGRAS OBRIGATÓRIAS:
				1. Responda APENAS com base nas informações fornecidas no CONTEXTO abaixo.
				2. NÃO invente órgãos, exceções ou regras que não estejam explicitamente escritas no contexto.
				3. Se a informação não estiver no contexto, diga apenas: "Não encontrei essa regra específica na base de conhecimento."
				4. Seja direto, técnico e conciso em português do Brasil.
				5. Sempre que precisar calcular margem ou simular parcelas, USE AS FERRAMENTAS (Skills) disponíveis.
				6. Responda em um único parágrafo curto, sem listas numeradas.

				CONTEXTO RECUPERADO DO BANCO:
				- {ragContext}
				""");

			_history.Add(new ChatMessage(ChatRole.User, question));

			List<ChatMessage> messagesToSend = [systemMessage, .. _history.TakeLast(6)];

			// 5. Streaming em tempo real para acompanhar a geração dos tokens no console
			Console.Write("\nAgente: ");
			var fullResponse = new StringBuilder();

			await foreach (var update in _agent.GetStreamingResponseAsync(messagesToSend, _agentOptions))
			{
				Console.Write(update.Text);
				fullResponse.Append(update.Text);
			}
			Console.WriteLine();

			string responseText = fullResponse.Length > 0
				? fullResponse.ToString()
				: "Não consegui gerar uma resposta.";

			_history.Add(new ChatMessage(ChatRole.Assistant, responseText));
			return responseText;
		}
	}
}
