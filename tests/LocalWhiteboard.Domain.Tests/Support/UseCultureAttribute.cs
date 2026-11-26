using System.Globalization;
using System.Reflection;
using Xunit.Sdk;

namespace LocalWhiteboard.Domain.Tests.Support;

/// <summary>Runs each test under one culture, so text with numbers in it reads the same on every machine.</summary>
/// <param name="name">The culture's name, such as "en-US".</param>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
internal sealed class UseCultureAttribute(string name) : BeforeAfterTestAttribute
{
    private CultureInfo? _before;

    public string Name { get; } = name;

    public override void Before(MethodInfo methodUnderTest)
    {
        _before = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(Name);
    }

    public override void After(MethodInfo methodUnderTest) => CultureInfo.CurrentCulture = _before!;
}
