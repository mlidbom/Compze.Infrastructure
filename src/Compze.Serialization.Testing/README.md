# Compze.Serialization.Testing

Serialization samples for your specifications: the JSON that Compze's serializer wrote of the types you store, each stored in a
file checked in with your code, and read back by every later build. A change that would prevent a new build from reading what
an earlier build stored then fails a specification, not the first read in production: a stored member renamed without its
stored name declared, a type id mapping removed, or a member that no longer gets back what it stored.

Every store of Compze's writes your types with that one serializer: the memory image state store, the tevent store, the document
db, and the inbox and outbox of an endpoint. So one list of samples serves them all.

## List a value of each shape you store

```csharp
public class What_earlier_builds_stored_reads_back
{
   [Fact] public void Every_sample_reads_back_with_nothing_lost() =>
      ISerializationSamples.FromFolder("SerializationSamples",
                                       types => types.MapTypesFromAssemblyContaining<VocabNote>(),
                                       requireSampleOf: type => type.IsAssignableTo(typeof(IAtLeastOnceTessage))
                                                             || type.IsAssignableTo(typeof(ITaggregate)))
                           .Sample(new RenameVocab(vocabId, "to eat"))
                           .Sample(new VocabRenamed("to eat"))
                           .Sample(new ReadingSettings(fontSize: 14))
                           .Sample(AVocabSnapshotWithEveryMemberSet(), storedAs: typeof(VocabNote))
                           .AssertEachReadsBack();
}
```

- **The type mappings:** declare, as your endpoint declares them to its type map, the assemblies of what you store with a type
  id: tevents, tessages, documents, values behind an interface, and taggregate classes whose snapshots are known by their type
  ids.
  - **Pass the method that the migration of your domain database declares its types with,** if you have one. The
    migration refuses to run while a tessage is stored whose type isn't mapped, so an assembly missing there is noticed,
    and none it reads can be missing here.
  - Also declare each assembly whose serialized data version the samples need to record, even when its mapper maps no
    types.
- **`requireSampleOf`** says which classes you store. The check asks it of each concrete class in the assemblies you declare, and
  fails for one it says yes to with no value listed. No class says that its instances are documents, so name those you store, if
  you want them checked.
- **`declareForeignTypes`** declares the assemblies of types that aren't yours and that samples hold with a type id, of whose classes no
  sample is required. If you have samples of tevents in the wrapper that Compze stores them in:
  `declareForeignTypes: types => types.MapTypesFromAssemblyContaining<IExactlyOnceTevent>()`.
- **`Sample(value)`:** a value stored as what it is, such as a tessage or a document. Its samples are known by its class's TypeId.
- **`Sample(value, storedAs: typeof(VocabNote))`:** a value stored as another class: a snapshot, stored as its taggregate class. Its
  samples are known by that class's TypeId.
- **`Sample(value, storedAs: "vocab")`:** a value known by a name that outlives renaming its class, such as the folder that `UseFolder`
  gives a taggregate class. It needs no type mapping.
- **Without type mappings:** if you store only values known by names, as a memory image state store that persists its snapshots in
  JSON files does, name the assemblies of the classes instead:
  `ISerializationSamples.FromFolder("SerializationSamples", [typeof(VocabNote).Assembly], requireSampleOf: type => type == typeof(VocabSnapshot))`.

Give each value something in every member: the check fails for a member that no sample holds a value in.

### What a sample leaves out

A sample holds your value, not what a store adds of its own:

- **A tevent's wrapper.** An endpoint and a tevent store store each tevent in a wrapper, `PublisherTevent<TTevent>` or the wrapper class
  of its taggregate. If the wrapper is a class of yours, list one tevent in it for each taggregate, so that its type id is
  guarded too: `Sample(new VocabTevent<IVocabTevent.Renamed>(new VocabRenamed("to eat")))`.
- **What only publishing a tevent sets,** such as the taggregate's id and version. The check requires no value in a member that a class
  inherits from an assembly you don't declare as yours.

## What the check does

1. **Stores a new sample** of each value listed whose shape no sample of its type has: the same members holding values,
   nested the same way, holding values of the same types. It then fails, listing the new samples: commit them with the
   change that made them. A sample is never written over.
2. **Reads every sample back,** at the serialized data versions it was stored at, as a migration reads it, and writes what it
   read again as today's build writes it. It fails for a sample that doesn't read, such as one holding a
   member its type no longer has, and for each member a sample holds with a value that doesn't come back equal, such as
   one that is now computed. Member order, formatting, members held as null, members only today's build writes, and
   members the type names as removed make no difference.
3. **Fails for each class that requires a sample with no value listed for it.** A value counts for its own class, or for the class it is
   listed `storedAs`.
4. **Fails for each member that no sample holds a value in,** naming it: a member that holds null, `Option<T>.None` or
   a collection with no items guards nothing. A member is its type's wherever the type sits, so one sample may leave it
   empty where another fills it, such as an `Option<T>` holding none in one and a value in another, or a type held in two
   places whose member is filled in one. A member added later fails the check until a value you list fills it.

## When a sample fails

- **In what a domain database stores,** a member renamed is declared on its property with
  `[RenamedFrom("Question", version: 15)]`, and a member removed on purpose on its type with
  `[RemovedMember("Question", version: 15)]`, from Compze.SerializedData: 15 is the version its assembly's serialized data
  is raised to for the change. Raise the assembly's `[assembly: SerializedDataVersion(15)]`, and run the migration of the
  application's domain database as the build is deployed. The samples stored before the change are read at their
  versions, and pass. The check stores a sample of the type as it is now: commit it with the change.
- **In a snapshot that a memory image state store persists in JSON files,** which no migration rewrites, a member renamed
  retains its stored name with `[JsonPropertyName("Question")]` on its property, and a member removed on purpose is named on
  its type with `[RemovedMembers("Question")]`. Both hold at every version. Only a migration of a domain database reads
  `[RenamedFrom]` and `[RemovedMember]`.
- **A type renamed** retains its type id; a type retired is read as another with `ReadRetiredTypeAs`.
- **A sample is deleted** only when nothing stored as it holds needs to be read any longer. For what a domain database
  stores, the check says when: once every database is migrated past the change, and the assembly's
  `MinimumSupportedVersion` raised, the declarations and the samples stored before them are deleted together.

[Serialized data versions](https://compze.net/docs/serialized-data/serialized-data-versions.html) on compze.net says more.

## The samples' files

The folder is relative to the specification's source file. Under NCrunch, which compiles a copy of your project, it is
the same folder in the checkout NCrunch copied. Each sample is a file of its own, which you may move to a folder below it:

```json
{
  "StoredAs": "vocab",
  "WrittenAs": "MyApp.Notes.VocabSnapshot",
  "SerializedDataVersions": { "MyApp.Notes": 14 },
  "Stored": {
    "Id": "312bdec4-3a0a-4186-b0e7-49efbcbe5ffc",
    "Question": "食べる",
    "Meaning": "to eat"
  }
}
```

- **`StoredAs`:** the type id or the name the value is known by, so renaming a class changes nothing.
- **`WrittenAs`:** its type's name when it was written, for whoever reads the file.
- **`SerializedDataVersions`** records the versions that the assemblies in `ITypeMap.Assemblies` declared with
  Compze.SerializedData's `[assembly: SerializedDataVersion(n)]` when the sample was stored. A sample is read at those
  versions. A missing version means version 0. A sample stored at a version of an assembly below its
  `MinimumSupportedVersion`, or above the version the build declares, fails the check.
