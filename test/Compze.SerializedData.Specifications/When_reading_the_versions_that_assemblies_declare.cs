using System.Reflection;

[assembly: Compze.SerializedData.SerializedDataVersion(3)]

namespace Compze.SerializedData.Specifications;

///<summary><see cref="SerializedDataVersions.FromAssemblies"/>, of this assembly, which declares version 3, and of
/// <see cref="NoVersionDeclared"/>, which declares none.</summary>
public class When_reading_the_versions_that_assemblies_declare
{
   static readonly Assembly ThisAssembly = typeof(When_reading_the_versions_that_assemblies_declare).Assembly;
   static readonly Assembly NoVersionDeclared = typeof(Uri).Assembly;

   readonly SerializedDataVersions _versions = SerializedDataVersions.FromAssemblies([ThisAssembly, NoVersionDeclared]);

   [XF] public void an_assembly_that_declares_a_version_is_at_that_version() => _versions.GetVersion(ThisAssembly).Must().Be(3);

   [XF] public void an_assembly_that_declares_no_version_is_at_version_0() => _versions.GetVersion(NoVersionDeclared).Must().Be(0);

   [XF] public void only_an_assembly_above_version_0_is_listed_by_its_name() =>
      _versions.ByAssemblyName.Must().SequenceEqual([KeyValuePair.Create("Compze.SerializedData.Specifications", 3)]);

   [XF] public void an_assembly_given_twice_is_listed_once() =>
      SerializedDataVersions.FromAssemblies([ThisAssembly, ThisAssembly]).Must().Be(SerializedDataVersions.FromAssemblies([ThisAssembly]));

   [XF] public void assemblies_of_which_none_declares_a_version_are_at_Zero() =>
      SerializedDataVersions.FromAssemblies([NoVersionDeclared]).Must().Be(SerializedDataVersions.Zero);
}
