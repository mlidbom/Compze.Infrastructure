using System.Diagnostics;
using System.Net.Sockets;
using Compze.Internals.Sql.Common._private;
using Compze.SystemBX.CollectionsBX.GenericBX;
using Compze.Threading.ResourceAccess;
using Compze.Threading.Tasks;

namespace Compze.Internals.Sql.Common._internal;

///<summary>Where a <see cref="DatabaseServerConnectionPool{TConnection,TCommand,TReader}"/> gets the connections to its database: a connection string the<br/>
/// application configured, or a test database pool, which opens the connections to a database it lends and never tells its connection string.</summary>
///<remarks>There is one source for each database and connection settings, so that what this process keeps for the connections of one, such as<br/>
/// <see cref="_private.DbConnectionPool{TConnection,TCommand,TReader}"/>'s transaction-specific connections, is kept for its source, for as long as it is<br/>
/// used: <see cref="ConnectionSource{TConnection,TSettings}.WithConnectionSettings"/> gives the same source for the same settings, and so do the<br/>
/// configured sources for a connection string, and the root's test database pool for a reservation name.</remarks>
abstract class ConnectionSource
{
   ///<summary>Done as a user of the source is disposed: closes this process's idle connections to an application's own database, so that the<br/>
   /// application can drop the database once it has disposed what used it. Leaves those to a database a test database pool lends to the pool,<br/>
   /// which decides when this process lets go of them: a DbPool keeps those to the SQL Server databases its process returned last, for its next<br/>
   /// borrower of one to reuse.</summary>
   internal abstract void LetGoOfIdleConnections();
}

///<summary>A <see cref="ConnectionSource"/> of connections of the driver's <typeparamref name="TConnection"/>s, whose connection strings its<br/>
/// <typeparamref name="TSettings"/> build.</summary>
abstract class ConnectionSource<TConnection, TSettings> : ConnectionSource
   where TConnection : DbConnection
   where TSettings : DbConnectionStringBuilder, new()
{
   readonly IThreadShared<Dictionary<ConnectionSettings<TSettings>, ConnectionSource<TConnection, TSettings>>> _withEachOtherSettings =
      IThreadShared.New(new Dictionary<ConnectionSettings<TSettings>, ConnectionSource<TConnection, TSettings>>());

   readonly Action<TConnection> _clearTheDriversPoolOf;

   ///<summary>A source of connections whose driver's pool of a connection's connection string <paramref name="clearTheDriversPoolOf"/><br/>
   /// clears, such as <c>SqlConnection.ClearPool</c>.</summary>
   protected ConnectionSource(Action<TConnection> clearTheDriversPoolOf) => _clearTheDriversPoolOf = clearTheDriversPoolOf;

   ///<summary>Clears the driver's pool of <paramref name="connection"/>'s connection string: closes its idle sessions, and has the driver<br/>
   /// close each session in use as its connection is disposed, rather than keep it.</summary>
   protected void ClearTheDriversPoolOf(TConnection connection) => _clearTheDriversPoolOf(connection);

   ///<summary>Ends <paramref name="session"/> so the next borrower cannot inherit a lock or other state.</summary>
   ///<remarks>The drivers cannot discard a single session. Clearing its pool also closes idle sessions and marks<br/>
   /// any in use for closure on disposal. A dedicated pool limits the impact on other connections.</remarks>
   internal void DiscardSession(TConnection session)
   {
      ClearTheDriversPoolOf(session);
      session.Dispose();
   }

   ///<summary><see cref="DiscardSession"/>, for a caller that awaits the disposal.</summary>
   internal async ValueTask DiscardSessionAsync(TConnection session)
   {
      ClearTheDriversPoolOf(session);
      await session.DisposeAsync().caf();
   }

   ///<summary>Opens a connection to the database: a test database pool's reserves the database first, if no connection to it has opened before.<br/>
   /// When that takes long, the log says so: see <see cref="LongDatabaseWaits"/>.</summary>
   internal TConnection Open()
   {
      var startedAt = Stopwatch.GetTimestamp();
      var connection = OpenCore();
      LongDatabaseWaits.SayIfTheOpenTookLong(startedAt, connection);
      return connection;
   }

   ///<summary>Opens a connection the way this source does, for <see cref="Open"/>.</summary>
   protected abstract TConnection OpenCore();

   ///<summary><see cref="Open"/>, for a caller that awaits it: a test database pool's reservation, a call across the network, holds no thread of<br/>
   /// the caller's.</summary>
   ///<remarks>When <paramref name="cancellationToken"/> cancels the open, the caller gets an <see cref="OperationCanceledException"/><br/>
   /// carrying that token, even when the driver wraps the cancellation or omits the token.</remarks>
   internal async Task<TConnection> OpenAsync(CancellationToken cancellationToken)
   {
      var startedAt = Stopwatch.GetTimestamp();
      TConnection connection;
      try
      {
         connection = await OpenCoreAsync(cancellationToken).caf();
      }
      catch(Exception failure) when(cancellationToken.IsCancellationRequested && NeedsCancellationTranslation(failure, cancellationToken))
      {
         throw new OperationCanceledException(failure.Message, failure, cancellationToken);
      }

      LongDatabaseWaits.SayIfTheOpenTookLong(startedAt, connection);
      return connection;
   }

   ///<summary>Opens a connection the way this source does. <see cref="OpenAsync"/> reports cancellations and logs long waits.</summary>
   protected abstract Task<TConnection> OpenCoreAsync(CancellationToken cancellationToken);

   ///<summary>SqlClient can cancel the task without the caller's token. Npgsql wraps a cancelled TLS handshake in a<br/>
   /// <see cref="DbException"/>. A concurrent cancellation alone says nothing about why a connection failed.</summary>
   static bool NeedsCancellationTranslation(Exception failure, CancellationToken cancellationToken) =>
      failure switch
      {
         OperationCanceledException cancelled => cancelled.CancellationToken != cancellationToken,
         //hack: Windows can report a cancelled socket call as a Sockets.SocketException with WSA_OPERATION_ABORTED.
         DbException driver                   => DriverFailures.In<OperationCanceledException>(driver).Any() || DriverFailures.In<SocketException>(driver).Any(IsACancelledSocketCall),
         //hack: Windows can report a cancelled host name lookup as a Sockets.SocketException with WSA_E_CANCELLED.
         SocketException socket               => IsACancelledNameLookup(socket),
         _                                    => false
      };

   ///<summary>Whether <paramref name="failure"/> is Windows' WSA_OPERATION_ABORTED, 995: how Windows ends a socket's read or write that a<br/>
   /// cancellation ended.</summary>
   ///<remarks>.NET reports it as a cancellation, unless the cancellation came just as the call started: then .NET reports the error as it is.<br/>
   /// Npgsql wraps it in a <see cref="DbException"/> when it ends a TLS handshake: it did for 1 of 13,971 opens that were cancelled as the<br/>
   /// handshake's first read started.</remarks>
   static bool IsACancelledSocketCall(SocketException failure) => failure.SocketErrorCode == SocketError.OperationAborted;

   ///<summary>Whether <paramref name="failure"/> is Windows' WSA_E_CANCELLED, 10111: how Windows ends a name lookup that a cancellation ended.</summary>
   ///<remarks>.NET reports it as a cancellation, unless the cancellation came just as the lookup started: then .NET ends the lookup before it<br/>
   /// knows which cancellation token ended it, and reports the error as it is, a <see cref="SocketException"/>.</remarks>
   static bool IsACancelledNameLookup(SocketException failure) => failure.SocketErrorCode == WsaECancelled;

   ///<summary>Windows' WSA_E_CANCELLED, which <see cref="SocketError"/> has no member for: see <see cref="IsACancelledNameLookup"/>.</summary>
   const SocketError WsaECancelled = (SocketError)10111;

   ///<summary>The settings of its connections that this process knows: all of them for a connection string the application configured, and,<br/>
   /// for a database a test database pool lends, those Compze set. A setting it doesn't know is the driver's default.</summary>
   internal abstract ConnectionSettings<TSettings> KnownSettings { get; }

   ///<summary>The source of connections to the same database with the settings <paramref name="setThem"/> sets on the driver's empty connection<br/>
   /// string builder, besides this source's: the same source each time for the same settings, and this one when it has them already.</summary>
   internal ConnectionSource<TConnection, TSettings> WithConnectionSettings(Action<TSettings> setThem)
   {
      var more = ConnectionSettings<TSettings>.SetBy(setThem);
      return KnownSettings.Include(more) ? this : _withEachOtherSettings.Locked(it => it.GetOrAdd(more, constructor: () => NewSourceWith(more)));
   }

   ///<summary>Returns the source for a dedicated pool on the same database. <paramref name="configurePool"/> must<br/>
   /// supply distinct settings because the driver identifies a pool by its connection string.</summary>
   ///<remarks>Work that commits independently of a unit of work may need its own connection while the unit holds a lock.<br/>
   /// Sharing a pool could block that work if all its connections are waiting for the same lock.<br/>
   /// <see cref="ConnectionSource.LetGoOfIdleConnections"/> also closes idle connections in the dedicated pools.</remarks>
   internal ConnectionSource<TConnection, TSettings> GetDedicatedPoolSource(Action<TSettings> configurePool) => WithConnectionSettings(configurePool);

   ///<summary>A source of connections with the settings <paramref name="more"/> as well as this source's: <see cref="WithConnectionSettings"/><br/>
   /// requests each once.</summary>
   protected abstract ConnectionSource<TConnection, TSettings> NewSourceWith(ConnectionSettings<TSettings> more);

   ///<summary>The sources <see cref="WithConnectionSettings"/> has given of this one.</summary>
   protected IReadOnlyList<ConnectionSource<TConnection, TSettings>> SourcesWithOtherSettings => _withEachOtherSettings.Locked(it => (IReadOnlyList<ConnectionSource<TConnection, TSettings>>)[..it.Values]);
}
