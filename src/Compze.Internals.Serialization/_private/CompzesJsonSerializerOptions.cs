using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using Compze.SerializedData;
using Compze.Threading.ResourceAccess;
using Compze.TypeIdentifiers;

namespace Compze.Internals.Serialization._private;

///<summary>The <see cref="JsonSerializerOptions"/> every one of Compze's System.Text.Json serializers writes and reads a consumer's types<br/>
/// with: indented, text escaped only where JSON requires it and at line breaks, polymorphism through the type map, and domain types as they are.</summary>
///<remarks>System.Text.Json builds a type's contract once in each options instance, and Compze's serializer compiles the setters of its<br/>
/// private members as it does: in a container that writes and reads a few values, most of the time its serializers take. So the options<br/>
/// are built once for each type map and set of rules, versions and handling of unknown members, and every serializer of every container<br/>
/// with them shares them.<br/>
/// <see cref="TypeMapBuilder.Build"/> gives one type map for equal declarations, so containers that declare the same share their options.</remarks>
///<remarks>The options are kept for as long as their type map is: a type map nothing uses any longer is collected, with its options and the<br/>
/// contracts built in them, so that an assembly loaded to be unloaded again, such as a plugin's, can be.</remarks>
static class CompzesJsonSerializerOptions
{
   static readonly ConditionalWeakTable<ITypeMap, IThreadShared<List<OptionsWithTheirRules>>> BuiltForEachTypeMap = new();

   ///<summary>The options for <paramref name="typeMap"/>'s types, with <paramref name="rulesOfTheSerializer"/> applied to each contract among<br/>
   /// the rules every serializer has: after those that leave properties out, before those that bind what is left.</summary>
   ///<remarks>Built once for each type map and sequence of rules: a rule is the same as another when it is the same method of the same object.</remarks>
   internal static JsonSerializerOptions For(ITypeMap typeMap, params Action<JsonTypeInfo>[] rulesOfTheSerializer) =>
      WithRules(typeMap, new SerializerRules(rulesOfTheSerializer, readAt: null, refusesUnknownMembers: true));

   internal static JsonSerializerOptions SkippingUnknownMembers(ITypeMap typeMap) => WithRules(typeMap, new SerializerRules([], readAt: null, refusesUnknownMembers: false));

   ///<summary>As <see cref="For"/>, reading and writing each type as it was serialized at <paramref name="versions"/>: see<br/>
   /// <see cref="HonourSerializedDataDeclarations"/>.</summary>
   internal static JsonSerializerOptions At(SerializedDataVersions versions, ITypeMap typeMap, params Action<JsonTypeInfo>[] rulesOfTheSerializer) =>
      WithRules(typeMap, new SerializerRules(rulesOfTheSerializer, versions, refusesUnknownMembers: true));

   internal static JsonSerializerOptions SkippingUnknownMembersAt(SerializedDataVersions versions, ITypeMap typeMap) =>
      WithRules(typeMap, new SerializerRules([], versions, refusesUnknownMembers: false));

   static void BindMembers(JsonTypeInfo typeInfo)
   {
      DefaultsForConstructorParametersNoPropertyHolds.Modify(typeInfo);
      HonourRemovedMembers.Modify(typeInfo);
      DeclaredUnions.RequireUnionMembers(typeInfo);
      ExtensionDataOfObjectsHoldsTheStoredJson.Modify(typeInfo);
   }

   static JsonSerializerOptions WithRules(ITypeMap typeMap, SerializerRules rules) =>
      BuiltForEachTypeMap.GetOrAdd(typeMap, _ => IThreadShared.New(new List<OptionsWithTheirRules>()))
                         .Locked(built =>
                          {
                             if(built.FirstOrDefault(it => it.Rules.Equals(rules)) is {} alreadyBuilt) return alreadyBuilt.Options;

                             var options = New(typeMap, rules);
                             built.Add(new OptionsWithTheirRules(options, rules));
                             return options;
                          });

   static JsonSerializerOptions New(ITypeMap typeMap, SerializerRules rules)
   {
      var resolver = new DefaultJsonTypeInfoResolver
                     {
                        Modifiers =
                        {
                           DomainTypesAsTheyAre.Modify,
                           HonourIgnoreDataMember.Modify,
                           HonourSerializationCallbacks.Modify
                        }
                     };
      foreach(var rule in rules.OfTheSerializer) resolver.Modifiers.Add(rule);
      resolver.Modifiers.Add(rules.SerializedDataDeclarations.Modify);
      resolver.Modifiers.Add(BindMembers);
      if(rules.RefusesUnknownMembers) resolver.Modifiers.Add(RefuseMembersTheTypeDoesntHave.Modify);
      var types = new TypesTheTypeMapLists(typeMap);
      var polymorphismOfInterfacesAndAbstractClasses = new PolymorphismOfInterfacesAndAbstractClasses(typeMap, types);
      resolver.Modifiers.Add(new PolymorphismThroughTheTypeMap(types).Modify);
      resolver.Modifiers.Add(polymorphismOfInterfacesAndAbstractClasses.ReadPastTheTypeIdItWrites);
      resolver.Modifiers.Add(new RefuseValuesOfDerivedTypesWrittenAsTheirBase(typeMap).Modify);

      var options = new JsonSerializerOptions
                    {
                       WriteIndented = true,
                       NewLine = "\n", //Not the default, Environment.NewLine: stored JSON has the same bytes on every system.
                       IncludeFields = true,
                       NumberHandling = JsonNumberHandling.AllowNamedFloatingPointLiterals,
                       Encoder = EscapingOnlyWhatJsonRequiresAndLineBreaks.Instance,
                       TypeInfoResolver = resolver,
                       Converters = { new DeclaredUnions(typeMap), new StoreOnlyScalarsAsJsonValue(), new WriteTypeConvertedValuesAsText(), new CollectionsBuiltFromTheirItems(), polymorphismOfInterfacesAndAbstractClasses }
                    };
      options.MakeReadOnly();
      return options;
   }

   ///<summary>What a serializer's options are built for, besides its type map: the rules of its own, the versions it reads and writes at,<br/>
   /// and whether it refuses a stored member that the type doesn't have.</summary>
   sealed class SerializerRules : IEquatable<SerializerRules>
   {
      readonly SerializedDataVersions? _readAt;

      ///<param name="ofTheSerializer">The rules of the serializer's own: see <see cref="For"/>.</param>
      ///<param name="readAt">The versions it reads and writes at, or null for the versions the build declares.</param>
      ///<param name="refusesUnknownMembers">Whether it refuses a stored member that the type doesn't have, or skips it.</param>
      internal SerializerRules(Action<JsonTypeInfo>[] ofTheSerializer, SerializedDataVersions? readAt, bool refusesUnknownMembers)
      {
         OfTheSerializer = ofTheSerializer;
         _readAt = readAt;
         RefusesUnknownMembers = refusesUnknownMembers;
      }

      internal Action<JsonTypeInfo>[] OfTheSerializer { get; }

      internal bool RefusesUnknownMembers { get; }

      internal HonourSerializedDataDeclarations SerializedDataDeclarations =>
         _readAt is null ? HonourSerializedDataDeclarations.AtTheBuildsVersions : HonourSerializedDataDeclarations.At(_readAt);

      public bool Equals(SerializerRules? other) =>
         other is not null && OfTheSerializer.SequenceEqual(other.OfTheSerializer) && Equals(_readAt, other._readAt) && RefusesUnknownMembers == other.RefusesUnknownMembers;

      public override bool Equals(object? obj) => Equals(obj as SerializerRules);

      public override int GetHashCode() => HashCode.Combine(OfTheSerializer.Length, _readAt, RefusesUnknownMembers);
   }

   ///<summary>Options built for a type map, with the rules they were built with.</summary>
   sealed class OptionsWithTheirRules
   {
      internal OptionsWithTheirRules(JsonSerializerOptions options, SerializerRules rules)
      {
         Options = options;
         Rules = rules;
      }

      internal JsonSerializerOptions Options { get; }

      internal SerializerRules Rules { get; }
   }
}
