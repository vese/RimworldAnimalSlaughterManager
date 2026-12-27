// The mod names two members by their own modules of Unity: the text anchor the row of the gravship mode sets
// (UnityEngine.TextRenderingModule) and the enabled flag the dropdown sets around its button
// (UnityEngine.IMGUIModule). The stand-in holds all of Unity in its one assembly (UnityEngine.CoreModule, with
// TextAnchor and GUI in it), and the loader is told so here for every harness: the initializer runs at the first
// touch of the stand-in, before any window of the mod is drawn.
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
                new AssemblyName(args.Name).Name is "UnityEngine.TextRenderingModule" or "UnityEngine.IMGUIModule"
                    ? Assembly.LoadFrom(coreModule)
                    : null;
        }
    }
}
