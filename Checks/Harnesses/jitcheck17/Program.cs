// Static check of the mod's 1.7 assemblies where the game cannot run: the assemblies are loaded the way the game
// loads them (references resolved from the game folder, the Harmony mod and ATS) and every method is JIT-compiled,
// so a type or member that is missing at runtime shows up here. Nothing of the mod or the game is executed.
//   dotnet run -c Release -- <gameDir> <harmonyAssembliesDir> <atsAssembly> <modAssembliesDir> [<agAssembly>]
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;

var gameDir = args[0];
var harmonyDir = args[1];
var atsAssembly = args[2];
var modDir = args[3];
// Animal Genetics's DLL for the integration of it (optional: a tree without the integration passes none).
var agAssembly = args.Length > 4 ? args[4] : "";

// A folder without assemblies is not a pass: nothing was checked.
if (Directory.GetFiles(modDir, "*.dll").Length == 0)
{
    Console.WriteLine($"no assemblies in {modDir}");
    return 1;
}

var context = new GameLoadContext(gameDir, harmonyDir, atsAssembly, modDir, agAssembly);
var failures = new List<string>();
var prepared = 0;
var skipped = 0;

foreach (var dll in Directory.GetFiles(modDir, "*.dll").Order(StringComparer.Ordinal))
{
    var assembly = context.LoadFromAssemblyPath(dll);
    Console.WriteLine($"{Path.GetFileName(dll)}: {assembly.GetName().Version}, references {assembly.GetReferencedAssemblies().Length} assemblies");

    Type?[] types;
    try
    {
        types = assembly.GetTypes();
    }
    catch (ReflectionTypeLoadException ex)
    {
        foreach (var loader in ex.LoaderExceptions!.Where((e, i) => ex.LoaderExceptions.Take(i).All((o) => o.Message != e.Message)))
        {
            failures.Add($"[type load] {loader.GetType().Name}: {loader.Message}");
        }

        types = ex.Types!;
    }

    foreach (var type in types)
    {
        if (type is null || type.ContainsGenericParameters)
        {
            skipped++;
            continue;
        }

        var members = type.GetMembers(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly)
            .OfType<MethodBase>();
        foreach (var method in members)
        {
            MethodBody? body;

            try
            {
                body = method.GetMethodBody();
            }
            catch (FileLoadException ex) when (ex.Message.Contains("UnityEngine", StringComparison.Ordinal))
            {
                // The same stock-.NET limit as in PrepareMethod below, met earlier: reading the body of a method
                // whose types reach an ATS class with a Unity type in its layout.
                Console.WriteLine($"[redirect-body] {type.FullName}.{method.Name}: {ex.Message}");
                skipped++;
                continue;
            }

            if (method.ContainsGenericParameters || body is null)
            {
                skipped++;
                continue;
            }

            try
            {
                RuntimeHelpers.PrepareMethod(method.MethodHandle);
                prepared++;
            }
            catch (Exception ex)
            {
                // The game's runtime redirects old Unity references to UnityStubs; a stock .NET cannot return one
                // loaded assembly under two names, so these methods are compile-checked only.
                if (ex is FileLoadException && ex.Message.Contains("UnityEngine", StringComparison.Ordinal))
                {
                    Console.WriteLine($"[redirect] {type.FullName}.{method.Name}: {ex.Message}");
                    skipped++;
                    continue;
                }

                failures.Add($"[jit] {type.FullName}.{method.Name}: {ex.GetType().Name}: {ex.Message}");
            }
        }
    }
}

foreach (var line in failures.OrderBy((f) => f, StringComparer.Ordinal))
{
    Console.WriteLine(line);
}

Console.WriteLine($"prepared {prepared} methods, skipped {skipped} (generic or without body), failures {failures.Count}");
return failures.Count == 0 ? 0 : 1;

// Resolves references by simple name from the mod's folder, the Harmony mod's folder and the game folder, with the
// redirects the game's runtime applies to old Unity references. Framework assemblies fall back to the runtime.
sealed class GameLoadContext(string gameDir, string harmonyDir, string atsAssembly, string modDir, string agAssembly) : AssemblyLoadContext
{
    private static readonly (string Prefix, string Target)[] RedirectsFromUnity =
    [
        ("UnityEngine", "UnityStubs"),
        ("Unity.", "UnityStubs"),
        ("Assembly-CSharp-firstpass", "UnityStubs"),
    ];

    protected override Assembly? Load(AssemblyName name)
    {
        var simpleName = RedirectsFromUnity.Where((r) => name.Name!.StartsWith(r.Prefix, StringComparison.Ordinal))
            .Select((r) => r.Target)
            .FirstOrDefault() ?? name.Name!;

        foreach (var dir in new[] { modDir, harmonyDir, gameDir })
        {
            var path = Path.Combine(dir, $"{simpleName}.dll");
            if (File.Exists(path))
            {
                return LoadFromAssemblyPath(path);
            }
        }

        if (simpleName == "AnimalTraits" && File.Exists(atsAssembly))
        {
            return LoadFromAssemblyPath(atsAssembly);
        }

        if (simpleName == "AnimalGenetics" && agAssembly.Length > 0 && File.Exists(agAssembly))
        {
            return LoadFromAssemblyPath(agAssembly);
        }

        return null;
    }
}
