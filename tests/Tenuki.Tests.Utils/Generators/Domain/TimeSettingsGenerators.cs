using FsCheck.Fluent;
using Tenuki.Commons;

namespace Tenuki.Tests.Utils.Generators.Domain;

public static class TimeSettingsGenerators
{
    public static Gen<TimeSettings.Fixed> FixedTime =>
        from mainTime in Gen.Choose(1, 3600)
        select new TimeSettings.Fixed(mainTime);

    public static Gen<TimeSettings.ByoYomi> ByoYomi =>
        from fixedTime in FixedTime
        from byoYomiPeriods in Gen.Choose(1, 10)
        from byoYomiTime in Gen.Choose(1, 60)
        select new TimeSettings.ByoYomi(fixedTime.MainTimeMs, byoYomiPeriods, byoYomiTime);

    public static Gen<TimeSettings> Any =>
        Gen.OneOf(FixedTime.Select(x => (TimeSettings)x), ByoYomi.Select(x => (TimeSettings)x));

    public static Arbitrary<TimeSettings> AnyArbitrary => Arb.From(Any, ShrinkAny);

    private static IEnumerable<long> ShrinkPositiveLong(long value) =>
        ArbMap
            .Default.ArbFor<long>()
            .Shrinker(value - 1)
            .Select(x => x + 1)
            .Where(x => x >= 1 && x < value);

    private static IEnumerable<int> ShrinkPositiveInt(int value) =>
        ArbMap
            .Default.ArbFor<int>()
            .Shrinker(value - 1)
            .Select(x => x + 1)
            .Where(x => x >= 1 && x < value);

    private static IEnumerable<TimeSettings.Fixed> ShrinkFixed(TimeSettings.Fixed timeSettings)
    {
        foreach (var mainTime in ShrinkPositiveLong(timeSettings.MainTimeMs))
        {
            yield return timeSettings with
            {
                MainTimeMs = mainTime,
            };
        }
    }

    private static IEnumerable<TimeSettings.ByoYomi> ShrinkByoYomi(TimeSettings.ByoYomi settings)
    {
        foreach (var mainTime in ShrinkPositiveLong(settings.MainTimeMs))
        {
            yield return settings with
            {
                MainTimeMs = mainTime,
            };
        }

        foreach (var periods in ShrinkPositiveInt(settings.Periods))
        {
            yield return settings with
            {
                Periods = periods,
            };
        }

        foreach (var time in ShrinkPositiveLong(settings.PeriodTimeMs))
        {
            yield return settings with
            {
                PeriodTimeMs = time,
            };
        }
    }

    private static IEnumerable<TimeSettings> ShrinkAny(TimeSettings timeSettings) =>
        timeSettings switch
        {
            TimeSettings.ByoYomi x => ShrinkByoYomi(x),
            TimeSettings.Fixed x => ShrinkFixed(x),
        };
}
