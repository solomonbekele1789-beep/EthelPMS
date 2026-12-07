namespace NGO.PMS.SharedKernel.Authorization;

/// <summary>
/// Declares that a controller or action requires a specific module to be enabled
/// for the tenant's subscription. Checked by ModuleAccessMiddleware.
/// Usage: [RequireModule("meal")]
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = false, Inherited = true)]
public sealed class RequireModuleAttribute : Attribute
{
    public string ModuleName { get; }

    public RequireModuleAttribute(string moduleName)
    {
        if (string.IsNullOrWhiteSpace(moduleName))
            throw new ArgumentException("Module name must not be empty.", nameof(moduleName));

        ModuleName = moduleName.ToLowerInvariant();
    }
}
