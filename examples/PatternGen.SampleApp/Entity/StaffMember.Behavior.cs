using System;

namespace PatternGen.SampleApp;

public partial class StaffMember
{
    public string Describe()
    {
        return FormattableString.Invariant($"{Name} earns {MonthlyPay():0.00} per month");
    }
}
