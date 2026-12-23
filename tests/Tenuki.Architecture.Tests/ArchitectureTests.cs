using ArchUnitNET.Domain;
using ArchUnitNET.Fluent.Slices;
using ArchUnitNET.xUnitV3;
using Tenuki.Protocol;
using Tenuki.Server.SignalR;
using Xunit;
using static ArchUnitNET.Fluent.ArchRuleDefinition;

namespace Tenuki.Architecture.Tests;

public sealed partial class ArchitectureTests
{
    [Fact]
    public void No_Cycles_Allowed() =>
        SliceRuleDefinition
            .Slices()
            .Matching("(**)")
            .Should()
            .BeFreeOfCycles()
            .Check(ArchitectureFixture.Architecture);

    [Fact]
    public void Async_Functions_Must_Be_Suffixed_With_Async()
    {
        MethodMembers()
            .That()
            .HaveReturnType(typeof(Task), typeof(Task<>), typeof(ValueTask), typeof(ValueTask<>))
            .And()
            .AreNotDeclaredIn(typeof(ITenukiClient), typeof(TenukiHub)) // exempted types
            .Should()
            .HaveNameMatching(@"^[^(]+Async\(.*\)$")
            .Check(ArchitectureFixture.Architecture);
    }

    [Fact]
    public void Http_Actions_Are_All_Prefixed_With_Http_Verb()
    {
        var actionTypes = Types().That().ResideInNamespace("Tenuki.Server.Http.Actions");
        MethodMembers()
            .That()
            .AreDeclaredIn(actionTypes)
            .And()
            .ArePublic()
            .Should()
            .HaveNameMatching(@"^(Get|Post|Put|Delete|Patch)[A-Z][^(]*\(.*\)$")
            .Check(ArchitectureFixture.Architecture);
    }

    [Fact]
    public void SignalR_Api_Must_Not_Have_Functions_Suffixed_With_Async()
    {
        var exemptedDueToNotBeingPartOfApi = MethodMembers()
            .That()
            .AreDeclaredIn(typeof(TenukiHub))
            .And()
            .HaveNameContaining(nameof(TenukiHub.OnConnectedAsync))
            .Or()
            .HaveNameContaining(nameof(TenukiHub.OnDisconnectedAsync));

        MethodMembers()
            .That()
            .AreNot(exemptedDueToNotBeingPartOfApi)
            .And()
            .AreDeclaredIn(typeof(ITenukiClient), typeof(TenukiHub))
            .Should()
            .NotHaveNameMatching(@"^[^(]+Async\(.*\)$")
            .Check(ArchitectureFixture.Architecture);
    }

    [Fact]
    public void All_Types_Should_Be_Sealed_Unless_Abstract()
    {
        Classes()
            .That()
            .AreNot(Classes().That().AreAbstract())
            .And()
            .AreNot(typeof(Program))
            .Should()
            .BeSealed()
            .Check(ArchitectureFixture.Architecture);
    }

    [Fact]
    public void Models_Should_Have_Minimum_Required_Accessibility()
    {
        var condition = new RequirePublicAccessibilityCondition(
            architecture =>
                TransportContractDiscovery.Discover(
                    architecture,
                    IsTransportMethod,
                    IsProductionType
                ),
            IsProductionType
        );

        Types()
            .That()
            .AreNot(typeof(Program))
            .Should()
            .FollowCustomCondition(condition)
            .Check(ArchitectureFixture.Architecture);
    }

    [Fact]
    public void Shared_Types_Should_Only_Be_Shared_When_Necessary()
    {
        var condition = new MinimumRequiredSharingCondition(
            architecture =>
                TransportContractDiscovery.Discover(
                    architecture,
                    IsTransportMethod,
                    IsProductionType
                ),
            IsProductionType
        );

        Types()
            .That()
            .AreNot(typeof(ObjectExtensions)) // General utility.
            .And()
            .ResideInAssembly(
                ArchitectureFixture.CommonsProject.Assembly,
                ArchitectureFixture.UtilsProject.Assembly
            )
            .Should()
            .FollowCustomCondition(condition)
            .Check(ArchitectureFixture.Architecture);
    }

    [Theory]
    [MemberData(nameof(ProductionProjects))]
    public void All_Project_References_Should_Be_Used(Project project)
    {
        var declared = project.GetDeclaredProjectReferences();
        var used = project.GetUsedProjectReferences();

        var unused = declared.Except(used).ToArray();

        Assert.True(
            unused.Length == 0,
            string.Join(
                Environment.NewLine,
                unused.Select(reference =>
                    $"{project}: Remove unused project reference '{reference}'."
                )
            )
        );
    }

    private static bool IsProductionType(IType type) =>
        ArchitectureFixture.ProductionProjects.Any(x =>
            x.Assembly.FullName == type.Assembly.FullName
        );

    private static bool IsTransportMethod(MethodMember method)
    {
        if (method.Visibility != Visibility.Public)
        {
            return false;
        }

        if (method.MethodForm == MethodForm.Constructor)
        {
            return false;
        }

        if (method.DeclaringType.FullName == typeof(ITenukiClient).FullName)
        {
            return true;
        }

        if (method.DeclaringType.FullName == typeof(TenukiHub).FullName)
        {
            return !method.Name.StartsWith(
                    $"{nameof(TenukiHub.OnConnectedAsync)}(",
                    StringComparison.Ordinal
                )
                && !method.Name.StartsWith(
                    $"{nameof(TenukiHub.OnDisconnectedAsync)}(",
                    StringComparison.Ordinal
                );
        }

        return method.DeclaringType.Namespace.FullName.StartsWith(
            "Tenuki.Server.Http.Actions",
            StringComparison.Ordinal
        );
    }

    public static TheoryData<Project> ProductionProjects =>
        [with(ArchitectureFixture.ProductionProjects)];
}
