using System;
using System.Collections.Generic;
using System.Linq;

namespace ASM;

/// <summary>
/// The mod's service registry: features and integrations register implementations of service contracts; consumers
/// resolve every implementation of a contract and never know the concrete types. Filled from
/// [StaticConstructorOnStartup] classes.
/// </summary>
public static class ServiceRegistry
{
    private static readonly Dictionary<Type, List<object>> services = [];

    /// <summary>Several implementations of one contract coexist.</summary>
    public static void Add<TContract>(TContract implementation) where TContract : class
    {
        var type = typeof(TContract);

        if (services.TryGetValue(type, out var list))
        {
            if (!list.Contains(implementation))
            {
                list.Add(implementation);
            }
        }
        else
        {
            services.Add(type, [implementation]);
        }
    }

    /// <summary>Every registered implementation of the contract, in registration order.</summary>
    public static IReadOnlyList<TContract> GetServices<TContract>() where TContract : class
    {
        return services.TryGetValue(typeof(TContract), out var list) ? [.. list.Cast<TContract>()] : [];
    }
}
