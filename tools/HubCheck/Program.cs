using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security;

namespace HubCheck
{
    /// <summary>
    /// HubCheck PULSAR BIN64 REPO BRANCH OUT   reads the list REPO (owner/name or a file URL) with the installed Pulsar's code (made for 2.5.1), as
    /// at the start of Space Engineers 1: every plugin is downloaded, compiled against the game and loaded, but not started. What Pulsar
    /// writes goes to OUT, its own folder stays as it is. Ends with 0 when all is well, 3 when a plugin is at fault.
    /// </summary>
    static class Program
    {
        const BindingFlags Any = BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
#if NETFRAMEWORK
        const string Edition = "Legacy", Launcher = "Legacy.exe";
#else
        const string Edition = "Interim", Launcher = "Interim.dll";
#endif
        static Assembly _shared, _launcher;

        static int Main(string[] args)
        {
            if (args.Length != 5) { Console.Error.WriteLine("HubCheck PULSAR BIN64 REPO BRANCH OUT"); return 2; }
            try
            {
                string[] folders = { Path.Combine(args[0], "Libraries", Edition), args[1] };
                AppDomain.CurrentDomain.AssemblyResolve += (_, e) =>
                {
                    string file = folders.Select(f => Path.Combine(f, new AssemblyName(e.Name).Name + ".dll")).FirstOrDefault(File.Exists);
                    return file == null ? null : Assembly.LoadFrom(file);
                };
                return Check(args[0], args[1], args[2], args[3], Path.GetFullPath(args[4]));
            }
            catch (Exception e) { Console.Error.WriteLine(e); return 1; }
        }

        static object Static(string type, string method, params object[] args) => _shared.GetType(type, true).GetMethod(method, Any).Invoke(null, args);
        static object Get(object o, string name) => o.GetType().GetProperty(name, Any).GetValue(o);

        static int Check(string pulsar, string game, string repo, string branch, string to)
        {
            string data = Path.Combine(to, Edition), libraries = Path.Combine(pulsar, "Libraries", Edition);
            Directory.CreateDirectory(data);
            File.WriteAllText(Path.Combine(data, "sources.xml"), "<SourcesConfig><RemoteHubSources><RemoteHub><Name>Test</Name><Enabled>true</Enabled><Repo>"
                + SecurityElement.Escape(repo) + "</Repo><Branch>" + SecurityElement.Escape(branch) + "</Branch><Trusted>true</Trusted></RemoteHub></RemoteHubSources></SourcesConfig>");
            _shared = Assembly.LoadFrom(Path.Combine(libraries, "Pulsar.Shared.dll"));
            _launcher = Assembly.LoadFrom(Path.Combine(pulsar, Launcher));
            Static("Pulsar.Shared.LogFile", "Init", data);
            Static("Pulsar.Shared.Arguments.Parser", "Initialize", new string[0], false);
            // an error is then only logged; Pulsar would show a dialog
            Type flags = _shared.GetType("Pulsar.Shared.Arguments.Flags", true);
            flags.GetProperty("CheckAllPlugins", Any).SetValue(flags.GetProperty("Current", Any).GetValue(null), true);

            object references = ((IEnumerable)_launcher.GetType("Pulsar.Legacy.References", true).GetMethod("GetReferences", Any).Invoke(null, new object[] { game })).Cast<string>().ToArray();
            string[] symbols = ((IEnumerable)Static("Pulsar.Shared.Tools", "GetCompilationSymbols", true)).Cast<string>().ToArray();
            using var compiler = (IDisposable)Activator.CreateInstance(_shared.GetType("Pulsar.Compiler.CompilerFactory", true),
                Path.Combine(pulsar, "Libraries", "Compiler", "Compiler.exe"), references, game, libraries, Path.Combine(data, "compiler.log"), symbols, null);
            Static("Pulsar.Shared.Tools", "Init", null, compiler);
            Static("Pulsar.Shared.Config.ConfigManager", "EarlyInit", data);
            Static("Pulsar.Shared.Config.ConfigManager", "Init", game, data, new Version(1, 0), null);

            object list = Get(_shared.GetType("Pulsar.Shared.Config.ConfigManager").GetProperty("Instance", Any).GetValue(null), "List");
            object[] plugins = ((IEnumerable)list).Cast<object>().ToArray();
            Console.WriteLine("Pulsar {0} {1} lists {2} plugins of {3} at {4}", _launcher.GetName().Version, Edition, plugins.Length, repo, branch);
            bool good = plugins.Length > 0;
            foreach (object plugin in plugins)
            {
                object[] load = { null };
                bool ok = (bool)plugin.GetType().GetMethod("TryLoadAssembly", Any).Invoke(plugin, load);
                string did = "failed, see the log";
                if (ok)
                {
                    // throws when the game lacks something that the plugin's types need
                    Type[] types = ((Assembly)load[0]).GetTypes();
                    int entries = types.Count(t => !t.IsAbstract && t.GetInterfaces().Any(i => i.FullName == "VRage.Plugins.IPlugin"));
                    ok = entries == 1;
                    did = $"downloaded, compiled and loaded, {types.Length} types, {entries} of them a plugin";
                }
                good &= ok;
                Console.WriteLine("{0} {1} \"{2}\" at {3}: {4}", ok ? "ok    " : "WRONG ", Get(plugin, "Id"), Get(plugin, "FriendlyName"), Get(plugin, "Commit"), did);
            }
            Console.WriteLine("---- Pulsar's log\n" + File.ReadAllText(Path.Combine(data, "info.log")));
            return good ? 0 : 3;
        }
    }
}
