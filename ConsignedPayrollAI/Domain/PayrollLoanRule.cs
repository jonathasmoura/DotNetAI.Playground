using System;
using System.Collections.Generic;
using System.Text;

namespace ConsignedPayrollAI.Domain
{
	public class PayrollLoanRule
	{
		public int Id { get; set; }
		public string Agreement { get; set; } = string.Empty;

		public string Description { get; set; } = string.Empty;

		public float[] Vector { get; set; } = [];
	}
}
