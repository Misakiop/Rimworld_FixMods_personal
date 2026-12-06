using System;
using System.Reflection;
using RimWorld;
using Verse;
class Program {
  static void Main() {
    var t = typeof(Pawn_FlightTracker);
    foreach (var m in t.GetMembers(BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance|BindingFlags.DeclaredOnly))
      Console.WriteLine(m.MemberType + " " + m.Name + (m is PropertyInfo p ? " : " + p.PropertyType.Name : m is FieldInfo f ? " : " + f.FieldType.Name : ""));
    foreach (var m in typeof(Pawn).GetMembers(BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance))
      if (m.Name.IndexOf("flight", StringComparison.OrdinalIgnoreCase) >= 0)
        Console.WriteLine("PAWN " + m.MemberType + " " + m.Name + (m is FieldInfo f ? " : " + f.FieldType.FullName : ""));
  }
}
