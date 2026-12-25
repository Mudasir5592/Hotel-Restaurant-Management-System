using MySqlConnector;
using System.Data;

namespace HotelRestaurant;

// One operation uses one connection. Disposing an unfinished transaction rolls it back.
internal sealed class SqlSession : IDisposable
{
    private readonly MySqlConnection db;
    private readonly MySqlTransaction? transaction;

    public SqlSession(string connection, bool write = false)
    {
        db = new MySqlConnection(connection);
        db.Open();
        if (write) transaction = db.BeginTransaction(IsolationLevel.ReadCommitted);
    }

    private MySqlCommand Command(string sql, object[] values)
    {
        var cmd = new MySqlCommand(sql, db, transaction);
        for (int i = 0; i < values.Length; i++)
            cmd.Parameters.AddWithValue("@p" + i, values[i]);
        return cmd;
    }

    public DataTable Read(string sql, params object[] values)
    {
        using var cmd = Command(sql, values);
        using var reader = cmd.ExecuteReader();
        var data = new DataTable();
        data.Load(reader);
        return data;
    }

    public DataRow One(string sql, params object[] values)
    {
        var data = Read(sql, values);
        if (data.Rows.Count != 1)
            throw new InvalidOperationException("Record unavailable. Refresh and try again.");
        return data.Rows[0];
    }

    public int Insert(string sql, params object[] values)
    {
        using var cmd = Command(sql, values);
        cmd.ExecuteNonQuery();
        return checked((int)cmd.LastInsertedId);
    }

    public void Update(string sql, params object[] values)
    {
        using var cmd = Command(sql, values);
        if (cmd.ExecuteNonQuery() != 1)
            throw new InvalidOperationException("That record has changed. Refresh and try again.");
    }

    public void Commit() => transaction!.Commit();

    public void Dispose()
    {
        transaction?.Dispose();
        db.Dispose();
    }
}
