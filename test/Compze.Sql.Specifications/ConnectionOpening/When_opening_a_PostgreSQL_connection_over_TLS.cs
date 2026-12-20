using System.Net;
using System.Net.Sockets;
using Compze.DependencyInjection;
using Compze.DependencyInjection.Abstractions;
using Compze.DependencyInjection.Microsoft;
using Compze.Internals.Sql.PostgreSql.Connections;
using Compze.Must;
using Compze.Sql.PostgreSql.Wiring;
using Compze.xUnitBDD;
using Npgsql;
using Xunit;
using static Compze.Must.MustActions;

namespace Compze.Sql.Specifications.ConnectionOpening;

public class When_opening_a_PostgreSQL_connection_over_TLS : IAsyncLifetime
{
   readonly CancellationTokenSource _cancellation = new();
   readonly TcpListener _listener = new(IPAddress.Loopback, 0);
   readonly IDependencyInjectionContainer _container;
   readonly Task _opening;
   TcpClient? _server;

   public When_opening_a_PostgreSQL_connection_over_TLS()
   {
      _listener.Start();
      var settings = new NpgsqlConnectionStringBuilder
      {
         Host = IPAddress.Loopback.ToString(),
         Port = ((IPEndPoint)_listener.LocalEndpoint).Port,
         Username = "test",
         SslMode = SslMode.Require,
         SslNegotiation = SslNegotiation.Direct
      };
      var builder = new MicrosoftContainerBuilder();
      builder.Registrar.PgSqlDomainDatabase("Test", settings.ConnectionString);
      _container = builder.Build();
      var pool = _container.RootResolver.Resolve<IPgSqlConnectionPool>();
      _opening = pool.UseConnectionAsync(_ => Task.FromResult(true), _cancellation.Token);
   }

   ///<summary>With <see cref="SslNegotiation.Direct"/> the first bytes from Npgsql are the TLS ClientHello.<br/>
   /// The handshake cannot finish until this server replies.</summary>
   public async ValueTask InitializeAsync()
   {
      using var timeout = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
      timeout.CancelAfter(TimeSpan.FromSeconds(10));
      _server = await _listener.AcceptTcpClientAsync(timeout.Token);
      await _server.GetStream().ReadExactlyAsync(new byte[1], timeout.Token);
   }

   [XF] public async Task cancelling_the_handshake_reports_cancellation_for_the_callers_token()
   {
      await _cancellation.CancelAsync();
      (await InvokingAsync(() => _opening).Must().ThrowAsync<OperationCanceledException>()).Which.CancellationToken.Must().Be(_cancellation.Token);
   }

   [XF] public async Task a_server_that_disconnects_during_the_handshake_causes_a_driver_failure()
   {
      _server!.Close();
      await InvokingAsync(() => _opening).Must().ThrowAsync<NpgsqlException>();
   }

   public async ValueTask DisposeAsync()
   {
      _server?.Dispose();
      _listener.Dispose();
      _cancellation.Dispose();
      await _container.DisposeAsync();
      GC.SuppressFinalize(this);
   }
}
