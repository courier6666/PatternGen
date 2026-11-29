namespace PatternGen.SampleApp;

public sealed class Contractor : StaffMember
{
    public decimal HourlyRate { get; set; }

    public int HoursPerMonth { get; set; }

    public override decimal MonthlyPay() => HourlyRate * HoursPerMonth;
}
