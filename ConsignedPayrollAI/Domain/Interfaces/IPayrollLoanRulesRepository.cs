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
		Task SaveChangesAsync();
	}
}
