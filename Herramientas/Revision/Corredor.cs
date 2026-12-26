using System;
using System.IO;
using System.Reflection;

/// <summary>Corre los métodos [Test] sin el editor. Los que llaman a código nativo de Unity se reportan como omitidos.</summary>
public static class Corredor
{
    public static int Main(string[] args)
    {
        string folder = Path.GetDirectoryName(Path.GetFullPath(args[0]));
        AppDomain.CurrentDomain.AssemblyResolve += delegate (object s, ResolveEventArgs e)
        {
            string path = Path.Combine(folder, new AssemblyName(e.Name).Name + ".dll");
            return File.Exists(path) ? Assembly.LoadFrom(path) : null;
        };
        int ok = 0, bad = 0, skipped = 0;
        foreach (Type type in Assembly.LoadFrom(Path.GetFullPath(args[0])).GetTypes())
        {
            foreach (MethodInfo method in type.GetMethods())
            {
                bool test = false;
                foreach (object a in method.GetCustomAttributes(false)) test |= a.GetType().Name == "TestAttribute";
                if (!test) continue;
                string name = type.Name + "." + method.Name;
                try
                {
                    method.Invoke(Activator.CreateInstance(type), null);
                    ok++;
                    Console.WriteLine("PASA     " + name);
                }
                catch (TargetInvocationException error)
                {
                    Exception inner = error.InnerException;
                    while (inner is TypeInitializationException && inner.InnerException != null) inner = inner.InnerException;
                    bool native = inner is System.Security.SecurityException || inner is MissingMethodException || inner is EntryPointNotFoundException || inner is DllNotFoundException;
                    if (native) { skipped++; Console.WriteLine("OMITIDA  " + name + " (necesita Unity)"); }
                    else { bad++; Console.WriteLine("FALLA    " + name + ": " + inner); }
                }
            }
        }
        Console.WriteLine(ok + " pasan, " + bad + " fallan, " + skipped + " omitidas");
        return bad == 0 && ok > 0 ? 0 : 1;
    }
}
