namespace PatternGen.SampleApp;

public sealed class SalariedEmployee : StaffMember
{
    public decimal AnnualSalary { get; set; }

    public override decimal MonthlyPay() => AnnualSalary / 12m;
}
