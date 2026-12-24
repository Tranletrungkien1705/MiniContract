using System.Security.Cryptography;
using System.Text;
using MiniContract.Services;
using Xunit;

namespace MiniContract.Tests;

[CollectionDefinition("ActorSecret", DisableParallelization = true)]
public sealed class ActorSecretCollection;

[Collection("ActorSecret")]
public sealed class ActorSecretTests
{
    private static readonly string[] Names = ["VINACORE_ACTOR_SECRET", "CONNECTION_STRING", "DATABASE_URL", "MINICONTRACT_SESSION_KEY_PATH"];

    private static byte[] Key(string? secret, string? conn, string? url, string path)
    {
        var old = Names.Select(Environment.GetEnvironmentVariable).ToArray();
        string?[] values = [secret, conn, url, path];
        try { for (var i = 0; i < Names.Length; i++) Environment.SetEnvironmentVariable(Names[i], values[i]); return ContractActorAuth.LoadSecretKey(); }
        finally { for (var i = 0; i < Names.Length; i++) Environment.SetEnvironmentVariable(Names[i], old[i]); }
    }

    private static byte[] From(string raw) => SHA256.HashData(Encoding.UTF8.GetBytes($"MiniContract|{raw}"));

    [Fact]
    public void Chuoi_ket_noi_khong_mat_khau_khong_duoc_dung_lam_khoa()
    {
        const string sqlite = "Data Source=minicontract.db";
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".key");
        try
        {
            var key = Key(null, sqlite, null, path);
            Assert.NotEqual(From(sqlite), key);
            Assert.Equal(key, Key(" ", null, sqlite, path)); // khóa ngẫu nhiên đã lưu được dùng lại
            Assert.NotEqual(From("postgres://u@db/x"), Key(null, null, "postgres://u@db/x", path));
            Assert.Equal(From("Host=db;Username=u;Password=p"), Key(null, "Host=db;Username=u;Password=p", null, path));
            Assert.Equal(From("postgres://u:p@db/x"), Key(null, sqlite, "postgres://u:p@db/x", path));
            Assert.Equal(From("khoa-that"), Key("khoa-that", sqlite, null, path));
        }
        finally { File.Delete(path); }
    }
}
