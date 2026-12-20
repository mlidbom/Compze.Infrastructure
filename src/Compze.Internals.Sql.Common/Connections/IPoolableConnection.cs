namespace Compze.Internals.Sql.Common.Connections;

public interface IPoolableConnection : IDisposable, IAsyncDisposable
{
   void Open();
   Task OpenAsync(CancellationToken cancellationToken = default);

   ///<summary>Disposes the connection and ends its database session. Use this when the session might still hold a lock<br/>
   /// or other state that the next borrower must never inherit. This also clears idle sessions in the same driver pool.</summary>
   void DiscardSession();
}
