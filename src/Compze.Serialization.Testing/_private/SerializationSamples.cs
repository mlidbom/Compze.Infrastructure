using System.Reflection;
using System.Text.Json;
using Compze.Abstractions;
using Compze.Internals.Contracts;
using Compze.Internals.Serialization;
using Compze.Internals.Serialization._internal;
using Compze.SerializedData;
using Compze.TypeIdentifiers;
using static Compze.Internals.Contracts.Contract;

namespace Compze.Serialization.Testing._private;

sealed class SerializationSamples : ISerializationSamples
{
   readonly DirectoryInfo _folder;
   readonly ITypeMap _typeMap;
   readonly IReadOnlyCollection<Assembly> _storedClassAssemblies;
   readonly Func<Type, bool> _requireSampleOf;
   readonly BuildDataVersions _buildDataVersions;
   readonly ICompzeSerializer _serializer;
   readonly Dictionary<SerializedDataVersions, SampleReader> _readersByVersion = [];
   readonly List<ListedValue> _listed = [];
   readonly Dictionary<string, Type> _listedTypes = new(StringComparer.Ordinal);

   internal static SerializationSamples FromTypeMappings(DirectoryInfo folder,
                                                         Func<TypeMapBuilder, TypeMapBuilder> declareTypes,
                                                         Func<Type, bool> requireSampleOf,
                                                         Func<TypeMapBuilder, TypeMapBuilder> declareForeignTypes)
   {
      var typeMap = CreateTypeMap(types => declareForeignTypes(declareTypes(types)));
      return new SerializationSamples(folder, typeMap, [..typeMap.Assemblies.Except(CreateTypeMap(declareForeignTypes).Assemblies)], requireSampleOf);
   }

   internal static SerializationSamples FromAssemblies(DirectoryInfo folder, IReadOnlyCollection<Assembly> storedClassAssemblies, Func<Type, bool> requireSampleOf) =>
      new(folder, CreateTypeMap(types => types), storedClassAssemblies, requireSampleOf);

   ///<summary>The type map of the types <paramref name="declareTypes"/> declares, and of <see cref="EntityId"/>'s assembly.</summary>
   static ITypeMap CreateTypeMap(Func<TypeMapBuilder, TypeMapBuilder> declareTypes) => declareTypes(new TypeMapBuilder()).MapTypesFromAssemblyContaining<EntityId>().Build();

   SerializationSamples(DirectoryInfo folder, ITypeMap typeMap, IReadOnlyCollection<Assembly> storedClassAssemblies, Func<Type, bool> requireSampleOf)
   {
      _folder = folder;
      _typeMap = typeMap;
      _storedClassAssemblies = storedClassAssemblies;
      _requireSampleOf = requireSampleOf;
      _buildDataVersions = new BuildDataVersions(typeMap);
      _serializer = ICompzeSerializer.For(typeMap);
   }

   public ISerializationSamples Sample(object value)
   {
      Argument.NotNull(value);
      var type = value.GetType();
      return List(value, type, storedClass: type, GetTypeId(type), type.GetFileName());
   }

   public ISerializationSamples Sample<TStored>(TStored value, Type storedAs) where TStored : notnull
   {
      Argument.NotNull(value);
      Argument.NotNull(storedAs);
      return List(value, typeof(TStored), storedClass: storedAs, GetTypeId(storedAs), storedAs.GetFileName());
   }

   public ISerializationSamples Sample<TStored>(TStored value, string storedAs) where TStored : notnull
   {
      Argument.NotNull(value);
      Argument.NotNullEmptyOrWhitespace(storedAs);
      Argument.Assert(!StoredIdentity.IsTypeId(storedAs), $"A value is listed stored as {storedAs}, which has a comma in it, as a type id has: give it a name without one.");
      return List(value, typeof(TStored), storedClass: typeof(TStored), storedAs, storedAs);
   }

   SerializationSamples List(object value, Type storedType, Type storedClass, string storedAs, string fileName)
   {
      Argument.Assert(!_listedTypes.TryGetValue(storedAs, out var listedType) || listedType == storedType,
                      $"Values of two types are listed as stored as {storedAs}: {listedType?.FullName} and {storedType.FullName}.");
      _listedTypes[storedAs] = storedType;
      _listed.Add(new ListedValue(storedClass, fileName, _private.Sample.Create(storedAs, storedType.GetReadableName(), _buildDataVersions.Versions, _serializer.Serialize(value, storedType))));
      return this;
   }

   string GetTypeId(Type type)
   {
      //A closed generic type has no mapping of its own: where what it is made of has none, ITypeMap.GetId names what is missing.
      Argument.Assert(type.IsConstructedGenericType || _typeMap.TryGetId(type, out _),
                      $"A value is listed to be known by the TypeId of {type.FullName}, and the type map has none for it. Map it in its assembly's type mapper, "
                    + $"map.Map<{type.Name}>(\"<a GUID of its own>\"), and declare the assembly where the samples are created: "
                    + $"types => types.MapTypesFromAssemblyContaining<{type.Name}>(). Or list the value by a name: Sample(value, storedAs: \"<a name>\").");
      return _typeMap.GetId(type).CanonicalString;
   }

   public void AssertEachReadsBack()
   {
      var stored = LoadSamples();
      var newlyStored = StoreSamplesOfNewShapes(stored);

      var findings = new Findings(_folder);
      var readBack = stored.Concat(newlyStored).Where(it => ReadBack(it, findings)).ToList();
      foreach(var unlisted in GetUnlistedClasses()) findings.ReportUnlistedClass(unlisted);
      foreach(var (member, listed) in GetMembersWithoutSampleValues(readBack)) findings.ReportMissingSampleValue(member, listed);
      foreach(var sample in newlyStored) findings.ReportNewSample(sample);
      findings.AssertNoFindings();
   }

   IReadOnlyList<Sample> LoadSamples() =>
      _folder.Exists
         ? [.._folder.EnumerateFiles("*.json", SearchOption.AllDirectories).OrderBy(it => it.FullName, StringComparer.Ordinal).Select(file => _private.Sample.Load(file, _folder))]
         : [];

   ///<summary>Stores a sample of each value listed whose shape no sample of its type has, the first where several listed have one shape.</summary>
   IReadOnlyList<Sample> StoreSamplesOfNewShapes(IEnumerable<Sample> stored)
   {
      var coveredShapes = stored.Select(it => it.CoverageKey).ToHashSet(StringComparer.Ordinal);
      return [.._listed.Where(it => coveredShapes.Add(it.Sample.CoverageKey)).Select(it => it.Sample.StoreIn(_folder, it.FileName))];
   }

   ///<summary>Whether <paramref name="sample"/> can be read, reporting to <paramref name="findings"/> why it can't, and what reading it back loses.</summary>
   bool ReadBack(Sample sample, Findings findings)
   {
      if(_buildDataVersions.GetVersionErrors(sample.SerializedDataVersions) is { Count: > 0 } versionErrors)
      {
         foreach(var versionError in versionErrors) findings.ReportUnsupportedVersion(sample, versionError);
         return false;
      }

      if(FindType(sample) is not {} type)
      {
         findings.ReportUnknownType(sample);
         return false;
      }

      try
      {
         foreach(var loss in GetReader(sample).DescribeLosses(type, sample.Json)) findings.ReportLoss(sample, loss);
         return true;
      }
      catch(JsonException invalidJson)
      {
         findings.ReportReadFailure(sample, invalidJson);
         return false;
      }
      catch(InvalidOperationException unmappedTypeId)
      {
         findings.ReportReadFailure(sample, unmappedTypeId);
         return false;
      }
   }

   ///<summary>The type <paramref name="sample"/> is read as: that of the values listed stored as it, or else the type its type id maps to.</summary>
   Type? FindType(Sample sample) =>
      _listedTypes.TryGetValue(sample.StoredAs, out var listedType)                                   ? listedType
      : StoredIdentity.IsTypeId(sample.StoredAs) && _typeMap.TryGetId(sample.StoredAs, out var typeId) ? typeId.Type
                                                                                                         : null;

   SampleReader GetReader(Sample sample)
   {
      if(!_readersByVersion.TryGetValue(sample.SerializedDataVersions, out var reader))
         _readersByVersion.Add(sample.SerializedDataVersions, reader = new SampleReader(sample.SerializedDataVersions, _typeMap, _serializer));
      return reader;
   }

   IEnumerable<Type> GetUnlistedClasses() =>
      StoredClasses.GetConcreteClasses(_storedClassAssemblies)
                   .Where(_requireSampleOf)
                   .Except(_listed.Select(it => it.StoredClass))
                   .OrderBy(it => it.FullName, StringComparer.Ordinal);

   ///<summary>Each member of the values listed that holds a value in no sample, those the listed values make included, with the first value<br/>
   /// listed that has it.</summary>
   IEnumerable<(StoredMember Member, ListedValue Listed)> GetMembersWithoutSampleValues(IEnumerable<Sample> readBack)
   {
      var populatedMembers = readBack.Concat(_listed.Select(it => it.Sample)).SelectMany(GetMembers).Where(it => it.HasValue).Select(it => it.FullName).ToHashSet(StringComparer.Ordinal);
      return _listed.SelectMany(listed => GetMembers(listed.Sample).Select(member => (Member: member, Listed: listed)))
                    .Where(it => !populatedMembers.Contains(it.Member.FullName) && !IsInheritedFromForeignAssembly(it.Member))
                    .DistinctBy(it => it.Member.FullName)
                    .OrderBy(it => it.Member.FullName, StringComparer.Ordinal);
   }

   ///<summary>Whether <paramref name="member"/> is inherited from a class of an assembly that isn't the consumer's: that class's author guards it, and the<br/>
   /// consumer may be unable to set it, as with the taggregate's id in a tevent that no taggregate has published.</summary>
   bool IsInheritedFromForeignAssembly(StoredMember member) => member.DeclaringType != member.Type && !_storedClassAssemblies.Contains(member.DeclaringType.Assembly);

   IReadOnlyList<StoredMember> GetMembers(Sample sample) => GetReader(sample).GetStoredMembers(FindType(sample)!, sample.Json);
}
