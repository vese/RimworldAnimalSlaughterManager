// The mod names a member by its own module of Unity: the enabled flag the dropdown of a row sets around its button
// and label (UnityEngine.IMGUIModule). The stand-in holds all of Unity in its one assembly (UnityEngine.CoreModule,
// with GUI in it), and the loader is told so here for every harness: the initializer runs at the first touch of the
// stand-in, before any window of the mod is drawn. The text anchor the row sets comes from the stand-in of its own
// module (unity-stub-text) and needs no redirect.
using System;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;

namespace Verse
{
    internal static class UnityModules
    {
        [ModuleInitializer]
        internal static void ResolveModules()
        {
            var coreModule = Path.Combine(Path.GetDirectoryName(typeof(IExposable).Assembly.Location)!, "UnityEngine.CoreModule.dll");

            AppDomain.CurrentDomain.AssemblyResolve += (_, args) =>
                new AssemblyName(args.Name).Name is "UnityEngine.IMGUIModule" ? Assembly.LoadFrom(coreModule) : null;
        }
    }
}
