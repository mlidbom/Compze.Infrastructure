using System.Reflection;
using System.Runtime.CompilerServices;
using Compze.Internals.Contracts;
using Compze.TypeIdentifiers;
using static Compze.Internals.Contracts.Contract;

namespace Compze.Serialization.Testing;

///<summary>The serialization samples of a specification: what Compze's serializer wrote of values of the types you store, each sample in a file<br/>
/// of its own, checked in with your code, and read back by every later build. A change that would prevent a new build from reading what an<br/>
/// earlier build stored, such as a stored member renamed without its stored name declared, then fails the specification, not the first<br/>
/// read in production.</summary>
///<remarks>A specification lists a value of each shape you store, and asserts that every sample reads back:<br/>
/// <code>
/// [Fact] public void What_earlier_builds_stored_reads_back() =&gt;
///    ISerializationSamples.FromFolder("SerializationSamples",
///                                     types =&gt; types.MapTypesFromAssemblyContaining&lt;VocabNote&gt;(),
///                                     requireSampleOf: type =&gt; type.IsAssignableTo(typeof(IAtLeastOnceTessage)) || type.IsAssignableTo(typeof(ITaggregate)))
///                         .Sample(new RenameVocab(vocabId, "to eat"))
///                         .Sample(AVocabSnapshotWithEveryMemberSet(), storedAs: typeof(VocabNote))
///                         .AssertEachReadsBack();
/// </code></remarks>
///<remarks>Compze's stores all write your types with the serializer the samples use, so one list serves them all. What a store adds of its own, such<br/>
/// as the wrapper that an endpoint stores a tevent in, isn't in a sample, unless the value listed has it: <c>PublisherTevent.WrapTevent(tevent)</c>.</remarks>
public interface ISerializationSamples
{
   ///<summary>The samples stored in <paramref name="folder"/>, beside the specification's source file, of the types in the assemblies that<br/>
   /// <paramref name="declareTypes"/> declares.</summary>
   ///<param name="folder">The folder of the samples, relative to the folder of the specification's source file.</param>
   ///<param name="declareTypes">Declares, as your endpoint and the migration of its domain database declare them, the assemblies of the types<br/>
   /// you store with a type id: a tevent, a tessage, a document, a value behind an interface, and a taggregate class whose snapshots are known<br/>
   /// by its type id. Pass the method that the migration uses, so that no assembly it reads can be missing here. The assembly of<br/>
   /// <see cref="Compze.Abstractions.EntityId"/> is declared for you. Also declare each assembly whose serialized data version the samples<br/>
   /// need to record, even when its mapper maps no types.</param>
   ///<param name="requireSampleOf">Whether you store instances of a class, so that <see cref="AssertEachReadsBack"/> fails if no value listed<br/>
   /// is of it, or stored as it. It is asked of each concrete class of the assemblies that <paramref name="declareTypes"/> declares.</param>
   ///<param name="declareForeignTypes">Declares the assemblies of types with a type id that samples hold and that aren't yours, such as the<br/>
   /// wrapper an endpoint stores a tevent in: <c>types =&gt; types.MapTypesFromAssemblyContaining&lt;IExactlyOnceTevent&gt;()</c>. No sample is<br/>
   /// required of their classes.</param>
   ///<param name="specificationFile">Leave it out: the compiler gives the path of the calling source file.</param>
   static ISerializationSamples FromFolder(string folder,
                                           Func<TypeMapBuilder, TypeMapBuilder> declareTypes,
                                           Func<Type, bool> requireSampleOf,
                                           Func<TypeMapBuilder, TypeMapBuilder>? declareForeignTypes = null,
                                           [CallerFilePath] string specificationFile = "")
   {
      Argument.NotNull(declareTypes);
      Argument.NotNull(requireSampleOf);
      return _private.SerializationSamples.FromTypeMappings(_private.SampleFolder.GetFolder(folder, specificationFile), declareTypes, requireSampleOf, declareForeignTypes ?? (types => types));
   }

   ///<summary>The samples stored in <paramref name="folder"/>, beside the specification's source file, of the types in<br/>
   /// <paramref name="storedClassAssemblies"/>, where nothing is stored with a type id of yours, such as snapshots that a memory image state store<br/>
   /// persists in JSON files.</summary>
   ///<remarks>What is stored with a type id needs its assembly's type mappings: see<br/>
   /// <see cref="FromFolder(string,Func{TypeMapBuilder,TypeMapBuilder},Func{Type,bool},Func{TypeMapBuilder,TypeMapBuilder},string)"/>.</remarks>
   ///<param name="folder">The folder of the samples, relative to the folder of the specification's source file.</param>
   ///<param name="storedClassAssemblies">The assemblies of the classes you store.</param>
   ///<param name="requireSampleOf">Whether you store instances of a class, so that <see cref="AssertEachReadsBack"/> fails if no value listed<br/>
   /// is of it. It is asked of each concrete class of <paramref name="storedClassAssemblies"/>.</param>
   ///<param name="specificationFile">Leave it out: the compiler gives the path of the calling source file.</param>
   static ISerializationSamples FromFolder(string folder,
                                           IEnumerable<Assembly> storedClassAssemblies,
                                           Func<Type, bool> requireSampleOf,
                                           [CallerFilePath] string specificationFile = "")
   {
      Argument.NotNull(storedClassAssemblies);
      Argument.NotNull(requireSampleOf);
      return _private.SerializationSamples.FromAssemblies(_private.SampleFolder.GetFolder(folder, specificationFile), [..storedClassAssemblies], requireSampleOf);
   }

   ///<summary>Lists <paramref name="value"/>, stored as what it is: a tessage or a document. Its samples are known by the <see cref="TypeId"/> of<br/>
   /// its class, so that renaming or moving the class changes nothing.</summary>
   ///<exception cref="ArgumentException">The type map has no <see cref="TypeId"/> for the class.</exception>
   ISerializationSamples Sample(object value);

   ///<summary>Lists <paramref name="value"/>, stored as a <typeparamref name="TStored"/>, among the samples known by the <see cref="TypeId"/> of<br/>
   /// <paramref name="storedAs"/>: a snapshot, stored as its taggregate class.</summary>
   ///<remarks>The samples are read as a <typeparamref name="TStored"/>, whatever type they had when they were written.</remarks>
   ///<exception cref="ArgumentException">The type map has no <see cref="TypeId"/> for <paramref name="storedAs"/>, or a value of another type is<br/>
   /// listed stored as it.</exception>
   ISerializationSamples Sample<TStored>(TStored value, Type storedAs) where TStored : notnull;

   ///<summary>Lists <paramref name="value"/>, stored as a <typeparamref name="TStored"/>, among the samples known by the name <paramref name="storedAs"/>:<br/>
   /// one that outlives renaming the class, such as the folder that <c>TaggregateFilesBuilder.UseFolder</c> gives a taggregate class.</summary>
   ///<remarks>The samples are read as a <typeparamref name="TStored"/>, whatever type they had when they were written.</remarks>
   ///<exception cref="ArgumentException"><paramref name="storedAs"/> has a comma in it, as a type id has, or a value of another type is listed<br/>
   /// stored as it.</exception>
   ISerializationSamples Sample<TStored>(TStored value, string storedAs) where TStored : notnull;

   ///<summary>Asserts that every sample in the folder reads back with nothing lost, that a value is listed of every class you require a sample<br/>
   /// of, and that every member today's build writes of a value listed holds a value in some sample. First stores a new sample of each<br/>
   /// value listed whose shape no sample of its type has: the same members holding values, nested the same way, holding values of the same<br/>
   /// types. It then fails, listing the new samples, so that they are committed with the change that made them.</summary>
   ///<remarks>A sample reads back when its type is still known, by its type id or by the name a value is listed by; when it reads as a migration<br/>
   /// of a domain database would read it, rejecting a member the type no longer has; and when what was read, written again, holds every<br/>
   /// member the sample holds with a value, with an equal value. Member order, formatting, members the sample doesn't hold or holds as null,<br/>
   /// members only today's build writes and members the type names as removed with<br/>
   /// <see cref="Compze.Internals.Serialization.RemovedMembersAttribute"/> make no difference.</remarks>
   ///<remarks>A sample is read at the serialized data versions its file records. These are the versions the assemblies in<br/>
   /// <see cref="ITypeMap.Assemblies"/> declared with <see cref="Compze.SerializedData.SerializedDataVersionAttribute"/> when the sample was stored.<br/>
   /// A member renamed or removed in a later version, as Compze.SerializedData's declarations say, is read as it was stored then, and is no<br/>
   /// loss. A sample whose file records no versions was stored at version 0 of every assembly. A sample stored at a version of an assembly<br/>
   /// below its <see cref="Compze.SerializedData.SerializedDataVersionAttribute.MinimumSupportedVersion"/>, or above the version the build<br/>
   /// declares, doesn't read back.</remarks>
   ///<remarks>A member holds no value when it holds null, an <c>Option&lt;T&gt;.None</c>, or a collection with no items: a sample guards only the<br/>
   /// members it holds values in. A member is its type's, which stores it under its name wherever the type sits: a value in it in any sample<br/>
   /// guards it, so one sample may leave it without a value where another holds one. No value is required in a member that a class inherits<br/>
   /// from an assembly that isn't declared as yours, such as the taggregate's id in a tevent, which only publishing the tevent sets.</remarks>
   ///<remarks>A sample is never written over: one that no longer reads back is fixed in the code, or deleted on purpose.</remarks>
   void AssertEachReadsBack();
}
