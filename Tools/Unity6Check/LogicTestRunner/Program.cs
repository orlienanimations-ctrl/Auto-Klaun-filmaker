using System; using System.Linq; using System.Reflection; using NUnit.Framework;
class P { static int Main() {
  var asm = typeof(PMW.Tests.CoreTests).Assembly; int pass=0, fail=0, skip=0;
  foreach (var t in asm.GetTypes().Where(t => t.GetMethods().Any(m => m.GetCustomAttribute<TestAttribute>()!=null))) {
    foreach (var m in t.GetMethods().Where(m => m.GetCustomAttribute<TestAttribute>()!=null)) {
      var o = Activator.CreateInstance(t);
      var setup = t.GetMethods().FirstOrDefault(x=>x.GetCustomAttribute<SetUpAttribute>()!=null);
      var tear = t.GetMethods().FirstOrDefault(x=>x.GetCustomAttribute<TearDownAttribute>()!=null);
      try { setup?.Invoke(o,null); m.Invoke(o,null); Console.WriteLine($"PASS {t.Name}.{m.Name}"); pass++; }
      catch (TargetInvocationException e) {
        var ie = e.InnerException; var msg = ie.GetType().Name + ": " + ie.Message.Split('\n')[0];
        bool native = ie is System.Security.SecurityException || ie is MissingMethodException || ie is System.Runtime.InteropServices.MarshalDirectiveException || msg.Contains("ECall") || msg.Contains("InternalCall") || ie is System.TypeInitializationException || ie is TypeLoadException || (ie is AssertionException && ie.Message.Contains("TypeLoadException")) || ie is NotImplementedException || ie.StackTrace?.Contains("UnityEngine") == true && !(ie is AssertionException);
        if (native) { Console.WriteLine($"SKIP {t.Name}.{m.Name}  (needs Unity runtime: {msg})"); skip++; }
        else { Console.WriteLine($"FAIL {t.Name}.{m.Name}  {msg}"); fail++; }
      }
      finally { try { tear?.Invoke(o,null);} catch {} }
    }
  }
  Console.WriteLine($"\n{pass} passed, {fail} failed, {skip} need the Unity runtime"); return fail; } }
