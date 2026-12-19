using System.Data.Common;
using MySqlConnector;

namespace MesaAyuda.Data;

/// Acceso básico a MySQL con ADO.NET (consultas siempre parametrizadas).
public class Db
{
    private readonly string _cs;
    public Db(IConfiguration cfg) =>
        _cs = cfg.GetConnectionString("MesaAyuda") ?? throw new InvalidOperationException("Falta la cadena de conexión 'MesaAyuda'.");

    public async Task<MySqlConnection> AbrirAsync()
    {
        var c = new MySqlConnection(_cs);
        await c.OpenAsync();
        return c;
    }

    public static MySqlCommand Cmd(MySqlConnection c, string sql, MySqlTransaction? tx, params (string, object?)[] ps)
    {
        var cmd = new MySqlCommand(sql, c, tx);
        foreach (var (n, v) in ps) cmd.Parameters.AddWithValue(n, v ?? DBNull.Value);
        return cmd;
    }

    public async Task<List<T>> ListarAsync<T>(string sql, Func<DbDataReader, T> map, params (string, object?)[] ps)
    {
        await using var c = await AbrirAsync();
        await using var cmd = Cmd(c, sql, null, ps);
        await using var r = await cmd.ExecuteReaderAsync();
        var lista = new List<T>();
        while (await r.ReadAsync()) lista.Add(map(r));
        return lista;
    }

    public async Task<int> EjecutarAsync(string sql, params (string, object?)[] ps)
    {
        await using var c = await AbrirAsync();
        await using var cmd = Cmd(c, sql, null, ps);
        return await cmd.ExecuteNonQueryAsync();
    }
}

public static class LectorExt
{
    public static int I(this DbDataReader r, string n) => Convert.ToInt32(r.GetValue(r.GetOrdinal(n)));
    public static int? NI(this DbDataReader r, string n) { var o = r.GetOrdinal(n); return r.IsDBNull(o) ? null : Convert.ToInt32(r.GetValue(o)); }
    public static string S(this DbDataReader r, string n) => r.GetString(r.GetOrdinal(n));
    public static string? NS(this DbDataReader r, string n) { var o = r.GetOrdinal(n); return r.IsDBNull(o) ? null : r.GetString(o); }
    public static DateTime D(this DbDataReader r, string n) => r.GetDateTime(r.GetOrdinal(n));
    public static DateTime? ND(this DbDataReader r, string n) { var o = r.GetOrdinal(n); return r.IsDBNull(o) ? null : r.GetDateTime(o); }
    public static bool B(this DbDataReader r, string n) { var o = r.GetOrdinal(n); return !r.IsDBNull(o) && Convert.ToInt32(r.GetValue(o)) != 0; }
}
