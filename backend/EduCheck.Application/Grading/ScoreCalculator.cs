namespace EduCheck.Application.Grading;

/// <summary>Ball = maksimal ball × (o'tgan testlar og'irligi / jami og'irlik), 2 xonagacha yaxlitlanadi.</summary>
public static class ScoreCalculator
{
    public static decimal Calculate(decimal maxScore, IEnumerable<(decimal Weight, bool Passed)> tests)
    {
        var list = tests.ToList();
        var total = list.Sum(t => t.Weight);
        if (total <= 0)
        {
            return 0;
        }

        var passed = list.Where(t => t.Passed).Sum(t => t.Weight);
        return Math.Round(maxScore * passed / total, 2, MidpointRounding.AwayFromZero);
    }
}
