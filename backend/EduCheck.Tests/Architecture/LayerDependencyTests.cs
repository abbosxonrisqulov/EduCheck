using System.Reflection;

namespace EduCheck.Tests.Architecture;

/// <summary>Clean Architecture qoidalari: ichki qatlamlar tashqi qatlamlarga bog'lanmaydi.</summary>
public sealed class LayerDependencyTests
{
    private static readonly Assembly Domain = typeof(EduCheck.Domain.Common.BaseEntity).Assembly;
    private static readonly Assembly Application = typeof(EduCheck.Application.DependencyInjection).Assembly;

    private static IEnumerable<string> References(Assembly assembly) =>
        assembly.GetReferencedAssemblies().Select(a => a.Name ?? string.Empty);

    [Fact]
    public void Domain_DoesNotDependOnOtherLayersOrFrameworks()
    {
        var refs = References(Domain).ToList();
        Assert.DoesNotContain(refs, r => r.StartsWith("EduCheck.") );
        Assert.DoesNotContain(refs, r => r.StartsWith("Microsoft.AspNetCore") || r.StartsWith("Microsoft.EntityFrameworkCore"));
    }

    [Fact]
    public void Application_DoesNotDependOnInfrastructureOrApi()
    {
        var refs = References(Application).ToList();
        Assert.DoesNotContain("EduCheck.Infrastructure", refs);
        Assert.DoesNotContain("EduCheck.API", refs);
        Assert.DoesNotContain(refs, r => r.StartsWith("Microsoft.EntityFrameworkCore") || r.StartsWith("Microsoft.AspNetCore"));
    }
}
