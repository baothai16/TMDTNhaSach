using System.Globalization;
using Microsoft.Data.SqlClient;

namespace NhaSach.Infrastructure;

/// <summary>
/// Truy cập SQL Server bằng ADO.NET thuần (SqlConnection, SqlCommand).
/// Cách dùng: db.Query("SELECT ... WHERE MaSP = @ma", ("ma", maSP))
/// Nhiều câu lệnh cần chạy cùng nhau thì bọc trong db.Tx(s => { ... }).
/// </summary>
public class Db
{
    private readonly string _cs;

    public Db(IConfiguration cfg)
    {
        _cs = cfg.GetConnectionString("NhaSach")
              ?? throw new InvalidOperationException("Thiếu chuỗi kết nối 'NhaSach' trong appsettings.json");
    }

    public DbSession Open()
    {
        var con = new SqlConnection(_cs);
        con.Open();
        return new DbSession(con, null);
    }

    public List<Row> Query(string sql, params (string, object?)[] ps)
    {
        using var s = Open();
        return s.Query(sql, ps);
    }

    public Row? One(string sql, params (string, object?)[] ps)
    {
        using var s = Open();
        return s.One(sql, ps);
    }

    public int Exec(string sql, params (string, object?)[] ps)
    {
        using var s = Open();
        return s.Exec(sql, ps);
    }

    public object? Scalar(string sql, params (string, object?)[] ps)
    {
        using var s = Open();
        return s.Scalar(sql, ps);
    }

    public int Count(string sql, params (string, object?)[] ps) => Convert.ToInt32(Scalar(sql, ps) ?? 0);

    /// <summary>Chạy nhiều lệnh trong một giao dịch; có lỗi thì hủy toàn bộ.</summary>
    public T Tx<T>(Func<DbSession, T> work)
    {
        using var con = new SqlConnection(_cs);
        con.Open();
        using var tx = con.BeginTransaction();
        try
        {
            var result = work(new DbSession(con, tx));
            tx.Commit();
            return result;
        }
        catch
        {
            tx.Rollback();
            throw;
        }
    }

    public void Tx(Action<DbSession> work) => Tx(s =>
    {
        work(s);
        return 0;
    });
}

/// <summary>Một kết nối đang mở (có thể kèm giao dịch).</summary>
public sealed class DbSession : IDisposable
{
    private readonly SqlConnection _con;
    private readonly SqlTransaction? _tx;

    public DbSession(SqlConnection con, SqlTransaction? tx)
    {
        _con = con;
        _tx = tx;
    }

    private SqlCommand Cmd(string sql, (string Name, object? Value)[] ps)
    {
        var cmd = new SqlCommand(sql, _con, _tx);
        foreach (var (name, value) in ps)
        {
            cmd.Parameters.AddWithValue(name.StartsWith('@') ? name : "@" + name, value ?? DBNull.Value);
        }
        return cmd;
    }

    public List<Row> Query(string sql, params (string, object?)[] ps)
    {
        using var cmd = Cmd(sql, ps);
        using var rd = cmd.ExecuteReader();
        var list = new List<Row>();
        while (rd.Read())
        {
            var values = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < rd.FieldCount; i++)
            {
                values[rd.GetName(i)] = rd.IsDBNull(i) ? null : rd.GetValue(i);
            }
            list.Add(new Row(values));
        }
        return list;
    }

    public Row? One(string sql, params (string, object?)[] ps) => Query(sql, ps).FirstOrDefault();

    public int Exec(string sql, params (string, object?)[] ps)
    {
        using var cmd = Cmd(sql, ps);
        return cmd.ExecuteNonQuery();
    }

    public object? Scalar(string sql, params (string, object?)[] ps)
    {
        using var cmd = Cmd(sql, ps);
        var v = cmd.ExecuteScalar();
        return v is DBNull ? null : v;
    }

    public int Count(string sql, params (string, object?)[] ps) => Convert.ToInt32(Scalar(sql, ps) ?? 0);

    /// <summary>
    /// Sinh mã tiếp theo theo tiền tố: NextId("SanPham", "MaSP", "SP", 3) → SP022.
    /// Tên bảng/cột là hằng trong mã nguồn, không lấy từ người dùng.
    /// </summary>
    public string NextId(string table, string column, string prefix, int width)
    {
        var codes = Query($"SELECT {column} AS Ma FROM {table} WHERE {column} LIKE @p", ("p", prefix + "%"));
        int max = 0;
        foreach (var r in codes)
        {
            var tail = r.S("Ma")[prefix.Length..];
            if (int.TryParse(tail, out var n) && n > max)
            {
                max = n;
            }
        }
        return prefix + (max + 1).ToString().PadLeft(width, '0');
    }

    public void Dispose() => _con.Dispose();
}

/// <summary>Một dòng kết quả, đọc giá trị theo tên cột.</summary>
public sealed class Row
{
    private readonly Dictionary<string, object?> _v;

    public Row(Dictionary<string, object?> v)
    {
        _v = v;
    }

    private object? Get(string col) =>
        _v.TryGetValue(col, out var v) ? v : throw new KeyNotFoundException("Không có cột " + col);

    public bool Has(string col) => _v.ContainsKey(col);
    public string S(string col) => Convert.ToString(Get(col), CultureInfo.InvariantCulture) ?? "";
    public string? Sn(string col) => Get(col) is null ? null : S(col);
    public int I(string col) => Get(col) is null ? 0 : Convert.ToInt32(Get(col), CultureInfo.InvariantCulture);
    public int? In(string col) => Get(col) is null ? null : I(col);
    public decimal M(string col) => Get(col) is null ? 0 : Convert.ToDecimal(Get(col), CultureInfo.InvariantCulture);
    public decimal? Mn(string col) => Get(col) is null ? null : M(col);
    public bool B(string col) => Get(col) is not null && Convert.ToBoolean(Get(col), CultureInfo.InvariantCulture);
    public DateTime T(string col) => Get(col) switch
    {
        null => DateTime.MinValue,
        DateTime d => d,
        var o => DateTime.Parse(Convert.ToString(o, CultureInfo.InvariantCulture)!, CultureInfo.InvariantCulture),
    };
    public DateTime? Tn(string col) => Get(col) is null ? null : T(col);
}
