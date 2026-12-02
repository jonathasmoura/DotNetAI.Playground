using Microsoft.Data.SqlTypes;
using System;
using System.Collections.Generic;
using System.Text;

namespace ConsignedPayrollAI.Domain.Interfaces
{
	public interface IPayrollLoanRulesRepository
	{
		Task<bool> HasRulesAsync();
		Task AddAsync(PayrollLoanRule rule);
		Task<List<PayrollLoanRule>> GetAllAsync();
		Task<List<PayrollLoanRule>> SearchSimilarAsync(ReadOnlyMemory<float> queryVector, int topK = 2);
		Task<List<PayrollLoanRule>> SearchSimilarApproxAsync(ReadOnlyMemory<float> queryVector, int topK = 2);
		Task<List<PayrollLoanRule>> SearchHybridAsync(ReadOnlyMemory<float> queryVector, string rawQueryText, string? agreementFilter = null, int topK = 2);
		Task SaveChangesAsync();
	}
}
