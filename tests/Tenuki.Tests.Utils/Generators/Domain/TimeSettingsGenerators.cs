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
}
