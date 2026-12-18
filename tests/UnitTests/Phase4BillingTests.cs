using HotelManagementApp.BUS;

namespace UnitTests;

public class Phase4BillingTests
{
    private static readonly SurchargeRule[] DefaultSurcharges =
    [
        new(3, 0.25m, new DateOnly(2000, 1, 1))
    ];

    [Fact]
    public void AcceptanceExampleRoomAProduces502500NetAnd562500RoomRevenue()
    {
        var start = new DateOnly(2026, 12, 16);
        var payDate = new DateOnly(2026, 12, 18); // 2 days
        var stays = new[]
        {
            new StayChargeInput(1, "PT1", 1, "101", "A", start, 150000m, [1m, 1m, 1.5m], 40000m, 100000m)
        };

        var calc = BillingCalculator.Calculate(stays, DefaultSurcharges, payDate);

        Assert.Single(calc.Lines);
        var line = calc.Lines[0];
        Assert.Equal(2, line.Days);
        Assert.Equal(0.25m, line.SurchargeRate);
        Assert.Equal(1.5m, line.MaxGuestCoefficient);
        Assert.Equal(281250m, line.AppliedUnitPrice);
        Assert.Equal(562500m, line.RoomAmount);
        Assert.Equal(502500m, calc.NetTotal);
        Assert.Equal(0m, calc.RefundDue);
    }

    [Fact]
    public void AcceptanceExampleCombinedRoomAAndRoomBProduces672500NetAnd732500RoomRevenue()
    {
        var payDate = new DateOnly(2026, 12, 18);
        var stays = new[]
        {
            new StayChargeInput(1, "PT1", 1, "101", "A", new DateOnly(2026, 12, 16), 150000m, [1m, 1m, 1.5m], 40000m, 100000m),
            new StayChargeInput(2, "PT2", 2, "102", "B", payDate, 170000m, [1m, 1m], 0m, 0m)
        };

        var calc = BillingCalculator.Calculate(stays, DefaultSurcharges, payDate);

        Assert.Equal(2, calc.Lines.Length);
        Assert.Equal(1, calc.Lines[1].Days); // Same-day checkout = 1 day
        Assert.Equal(170000m, calc.Lines[1].RoomAmount);
        Assert.Equal(732500m, calc.TotalRoomAmount);
        Assert.Equal(40000m, calc.TotalServiceAmount);
        Assert.Equal(100000m, calc.TotalDepositAmount);
        Assert.Equal(672500m, calc.NetTotal);
    }

    [Fact]
    public void PaymentBeforeStartDateIsRejected()
    {
        var stays = new[]
        {
            new StayChargeInput(1, "PT1", 1, "101", "B", new DateOnly(2026, 12, 18), 170000m, [1m, 1m], 0m, 0m)
        };

        Assert.Throws<ValidationError>(() =>
            BillingCalculator.Calculate(stays, DefaultSurcharges, new DateOnly(2026, 12, 17)));
    }

    [Fact]
    public void FutureSurchargeDoesNotApplyUntilEffectiveDate()
    {
        var rules = new[]
        {
            new SurchargeRule(3, 0.25m, new DateOnly(2000, 1, 1)),
            new SurchargeRule(3, 0.50m, new DateOnly(2026, 12, 19))
        };
        var stay = new StayChargeInput(1, "PT1", 1, "101", "A", new DateOnly(2026, 12, 17), 150000m, [1m, 1m, 1m], 0m, 0m);

        var on18 = BillingCalculator.Calculate([stay], rules, new DateOnly(2026, 12, 18));
        var on19 = BillingCalculator.Calculate([stay], rules, new DateOnly(2026, 12, 19));

        Assert.Equal(0.25m, on18.Lines[0].SurchargeRate);
        Assert.Equal(0.50m, on19.Lines[0].SurchargeRate);
    }

    [Fact]
    public void DepositExceedingChargesReportsRefundDue()
    {
        var today = new DateOnly(2026, 12, 18);
        var stay = new StayChargeInput(1, "PT1", 1, "101", "A", today, 150000m, [1m], 0m, 200000m);

        var calc = BillingCalculator.Calculate([stay], DefaultSurcharges, today);

        Assert.Equal(-50000m, calc.NetTotal);
        Assert.Equal(50000m, calc.RefundDue);
    }
}

