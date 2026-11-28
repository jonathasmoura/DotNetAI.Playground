using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Text;

namespace PayrollLoanAI.Application
{
	public class PayrollLoanSkills
	{

		[Description("Calcula o valor máximo da parcela mensal (margem livre) que um cliente pode comprometer com base no salário líquido e nos descontos atuais.")]
		public string CalculateAvailableMargin(
		[Description("Salário ou benefício líquido mensal em reais")] decimal netSalary,
		[Description("Valor total já descontado atualmente em empréstimos consignados")] decimal currentDeductions,
		[Description("Percentual máximo de margem do convênio (ex: 35 para 35%)")] decimal marginPercentage = 35m)
		{
			Console.ForegroundColor = ConsoleColor.Cyan;
			Console.WriteLine($"\n[SKILL] Calculando margem: Salário R$ {netSalary:N2}, Descontos R$ {currentDeductions:N2}, Limite {marginPercentage}%");
			Console.ResetColor();

			decimal grossMargin = netSalary * (marginPercentage / 100m);
			decimal availableMargin = grossMargin - currentDeductions;

			if (availableMargin <= 0)
				return $"Margem esgotada. A margem bruta de {marginPercentage}% é R$ {grossMargin:N2}, mas já existem R$ {currentDeductions:N2} comprometidos.";

			return $"Margem bruta ({marginPercentage}%): R$ {grossMargin:N2}. Margem livre disponível para nova parcela: R$ {availableMargin:N2}.";
		}


		[Description("Simula o valor da parcela mensal de um empréstimo consignado usando a Tabela Price.")]
		public string SimulatePriceLoan(
		   [Description("Valor solicitado pelo cliente em reais")] decimal loanAmount,
		   [Description("Número de parcelas (meses)")] int installments,
		   [Description("Taxa de juros mensal em percentual (ex: 1.66 para 1,66% ao mês)")] decimal monthlyRatePercentage = 1.66m)
		{
			Console.ForegroundColor = ConsoleColor.Cyan;
			Console.WriteLine($"\n[SKILL] Simulando Price: R$ {loanAmount:N2} em {installments}x a {monthlyRatePercentage}% a.m.");
			Console.ResetColor();

			double rate = (double)(monthlyRatePercentage / 100m);
			double pv = (double)loanAmount;
			double factor = Math.Pow(1 + rate, installments);
			double pmt = pv * (rate * factor) / (factor - 1);
			double totalPaid = pmt * installments;

			return $"Simulação para R$ {loanAmount:N2} em {installments}x (taxa {monthlyRatePercentage}% a.m.): Parcela mensal de R$ {pmt:N2} | Total ao final: R$ {totalPaid:N2}.";
		}
	}
}
