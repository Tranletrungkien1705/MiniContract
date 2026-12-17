using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Security.Cryptography.Xml;
using System.Text;
using System.Text.Json;
using System.Xml;

namespace MiniContract.Services;

public record SigningCertInfo(
    string Subject,
    string Issuer,
    string SerialNumber,
    DateTime NotBefore,
    DateTime NotAfter);

/// <summary>
/// Ký số phía server (CKS) cho hợp đồng bằng XML-DSig RSA-SHA256.
/// Chứng thư được nạp từ biến môi trường/tệp PFX cấu hình cố định (tự sinh &amp; lưu bền vững 1 lần nếu chưa có),
/// đảm bảo mọi chữ ký cũ vẫn kiểm chứng hợp lệ bằng public key sau khi khởi động lại máy chủ.
/// </summary>
public interface ISignatureService
{
    (string signatureValue, string certSubject) SignContract(int contractId, string title, string body, string signerName);
    bool Verify(int contractId, string title, string body, string signerName, string signatureValueBase64);
    SigningCertInfo GetCertificateInfo();
}

public sealed class SignatureService : ISignatureService
{
    private readonly Lazy<X509Certificate2> _cert;

    public SignatureService()
    {
        _cert = new Lazy<X509Certificate2>(LoadOrCreatePersistentCertificate);
    }

    private static X509Certificate2 LoadOrCreatePersistentCertificate()
    {
        var pfxPassword = Environment.GetEnvironmentVariable("SIGNING_CERT_PASSWORD") ?? "MiniContract-Cert-Key";

        var pfxBase64 = Environment.GetEnvironmentVariable("SIGNING_CERT_PFX_BASE64");
        if (!string.IsNullOrWhiteSpace(pfxBase64))
        {
            var raw = Convert.FromBase64String(pfxBase64.Trim());
            return new X509Certificate2(raw, pfxPassword, X509KeyStorageFlags.Exportable | X509KeyStorageFlags.EphemeralKeySet);
        }

        var certPath = Environment.GetEnvironmentVariable("SIGNING_CERT_PATH")
            ?? Path.Combine(AppContext.BaseDirectory, ".minicontract-signing.pfx");

        if (File.Exists(certPath))
        {
            var raw = File.ReadAllBytes(certPath);
            return new X509Certificate2(raw, pfxPassword, X509KeyStorageFlags.Exportable | X509KeyStorageFlags.EphemeralKeySet);
        }

        using var rsa = RSA.Create(2048);
        var req = new CertificateRequest(
            "CN=MiniContract Signing CA, O=VinaCore Enterprise, C=VN",
            rsa,
            HashAlgorithmName.SHA256,
            RSASignaturePadding.Pkcs1);
        var created = req.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddYears(5));
        var exported = created.Export(X509ContentType.Pfx, pfxPassword);
        try
        {
            var dir = Path.GetDirectoryName(certPath);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            File.WriteAllBytes(certPath, exported);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Trace.TraceWarning("Không thể ghi tệp chứng thư ký số bền vững: " + ex.Message);
        }
        return new X509Certificate2(exported, pfxPassword, X509KeyStorageFlags.Exportable | X509KeyStorageFlags.EphemeralKeySet);
    }

    public SigningCertInfo GetCertificateInfo()
    {
        var cert = _cert.Value;
        return new SigningCertInfo(
            Subject: cert.Subject,
            Issuer: cert.Issuer,
            SerialNumber: cert.SerialNumber,
            NotBefore: cert.NotBefore,
            NotAfter: cert.NotAfter);
    }

    public (string signatureValue, string certSubject) SignContract(int contractId, string title, string body, string signerName)
    {
        var doc = BuildDoc(contractId, title, body, signerName);
        var cert = _cert.Value;
        using var key = cert.GetRSAPrivateKey()!;

        var signedXml = new SignedXml(doc) { SigningKey = key };
        signedXml.SignedInfo!.SignatureMethod = SignedXml.XmlDsigRSASHA256Url;
        var reference = new Reference { Uri = "" };
        reference.AddTransform(new XmlDsigEnvelopedSignatureTransform());
        reference.DigestMethod = SignedXml.XmlDsigSHA256Url;
        signedXml.AddReference(reference);
        signedXml.KeyInfo = new KeyInfo();
        signedXml.KeyInfo.AddClause(new KeyInfoX509Data(cert));
        signedXml.ComputeSignature();

        var sigValue = Convert.ToBase64String(signedXml.Signature.SignatureValue ?? []);
        return (sigValue, cert.Subject);
    }

    public bool Verify(int contractId, string title, string body, string signerName, string signatureValueBase64)
    {
        if (string.IsNullOrWhiteSpace(signatureValueBase64)) return false;
        try
        {
            var doc = BuildDoc(contractId, title, body, signerName);
            var cert = _cert.Value;
            using var pubKey = cert.GetRSAPublicKey();
            if (pubKey == null) return false;

            // Tính digest SHA-256 trên tài liệu XML chuẩn hóa (C14N) để dựng lại SignedInfo rồi xác thực bằng Public Key thật.
            var c14n = new XmlDsigC14NTransform();
            c14n.LoadInput(doc);
            using var c14nStream = (Stream)c14n.GetOutput(typeof(Stream));
            var docDigest = Convert.ToBase64String(SHA256.HashData(c14nStream));

            var sigXmlDoc = new XmlDocument { PreserveWhitespace = false };
            sigXmlDoc.LoadXml(
                $"<Signature xmlns=\"http://www.w3.org/2000/09/xmldsig#\">" +
                $"<SignedInfo>" +
                $"<CanonicalizationMethod Algorithm=\"{SignedXml.XmlDsigC14NTransformUrl}\" />" +
                $"<SignatureMethod Algorithm=\"{SignedXml.XmlDsigRSASHA256Url}\" />" +
                $"<Reference URI=\"\">" +
                $"<Transforms><Transform Algorithm=\"{SignedXml.XmlDsigEnvelopedSignatureTransformUrl}\" /></Transforms>" +
                $"<DigestMethod Algorithm=\"{SignedXml.XmlDsigSHA256Url}\" />" +
                $"<DigestValue>{docDigest}</DigestValue>" +
                $"</Reference>" +
                $"</SignedInfo>" +
                $"<SignatureValue>{Esc(signatureValueBase64.Trim())}</SignatureValue>" +
                $"</Signature>");

            var signedXml = new SignedXml(doc);
            signedXml.LoadXml(sigXmlDoc.DocumentElement!);
            return signedXml.CheckSignature(pubKey);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Trace.TraceWarning("Kiểm chứng chữ ký số XML thất bại: " + ex.Message);
            return false;
        }
    }

    private static XmlDocument BuildDoc(int contractId, string title, string body, string signerName)
    {
        var xml = new StringBuilder();
        xml.Append("<Contract>");
        xml.Append($"<Id>{contractId}</Id>");
        xml.Append($"<Title>{Esc(title)}</Title>");
        xml.Append($"<Body>{Esc(body)}</Body>");
        xml.Append($"<Signer>{Esc(signerName)}</Signer>");
        xml.Append("</Contract>");
        var doc = new XmlDocument { PreserveWhitespace = false };
        doc.LoadXml(xml.ToString());
        return doc;
    }

    private static string Esc(string s) => System.Security.SecurityElement.Escape(s ?? "") ?? "";
}

/// <summary>
/// Sinh &amp; xác thực OTP ký hợp đồng lưu bền vững ra đĩa (hash SHA-256, thời hạn 5 phút, tối đa 5 lần nhập sai).
/// </summary>
public sealed class OtpService
{
    private const int MaxAttempts = 5;
    private readonly string _storePath;
    private readonly Dictionary<int, OtpEntry> _store = new();
    private readonly object _lock = new();

    private sealed record OtpEntry(string CodeHash, DateTime ExpiresAtUtc, int Attempts);

    public OtpService(string? storePath = null)
    {
        _storePath = storePath
            ?? Environment.GetEnvironmentVariable("MINICONTRACT_OTP_STORE_PATH")
            ?? Path.Combine(AppContext.BaseDirectory, ".minicontract-otp-store.json");
        LoadFromDisk();
    }

    public string Generate(int partyId)
    {
        var code = RandomNumberGenerator.GetInt32(100000, 1000000).ToString();
        var hash = HashOtp(partyId, code);
        lock (_lock)
        {
            PruneExpiredLocked();
            _store[partyId] = new OtpEntry(hash, DateTime.UtcNow.AddMinutes(5), 0);
            SaveToDiskLocked();
        }
        return code;
    }

    public bool Verify(int partyId, string code)
    {
        if (string.IsNullOrWhiteSpace(code)) return false;
        var candidateHash = HashOtp(partyId, code.Trim());
        lock (_lock)
        {
            if (!_store.TryGetValue(partyId, out var v)) return false;
            if (DateTime.UtcNow > v.ExpiresAtUtc)
            {
                _store.Remove(partyId);
                SaveToDiskLocked();
                return false;
            }
            if (v.Attempts >= MaxAttempts)
            {
                _store.Remove(partyId);
                SaveToDiskLocked();
                return false;
            }

            var ok = CryptographicOperations.FixedTimeEquals(
                Encoding.ASCII.GetBytes(v.CodeHash),
                Encoding.ASCII.GetBytes(candidateHash));
            if (ok)
            {
                _store.Remove(partyId);
                SaveToDiskLocked();
                return true;
            }

            var nextAttempts = v.Attempts + 1;
            if (nextAttempts >= MaxAttempts)
                _store.Remove(partyId);
            else
                _store[partyId] = v with { Attempts = nextAttempts };
            SaveToDiskLocked();
            return false;
        }
    }

    private static string HashOtp(int partyId, string code)
        => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes($"mc-otp:{partyId}:{code}")));

    private void PruneExpiredLocked()
    {
        var now = DateTime.UtcNow;
        var expired = _store.Where(kv => kv.Value.ExpiresAtUtc < now).Select(kv => kv.Key).ToList();
        foreach (var k in expired) _store.Remove(k);
    }

    private void LoadFromDisk()
    {
        try
        {
            if (!File.Exists(_storePath)) return;
            var json = File.ReadAllText(_storePath);
            var loaded = JsonSerializer.Deserialize<Dictionary<int, OtpEntry>>(json);
            if (loaded == null) return;
            var now = DateTime.UtcNow;
            foreach (var (k, v) in loaded)
            {
                if (v.ExpiresAtUtc >= now && v.Attempts < MaxAttempts)
                    _store[k] = v;
            }
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"[SignatureService] Failed to load OTP store from disk: {ex.GetType().Name}: {ex.Message}");
        }
    }

    private void SaveToDiskLocked()
    {
        try
        {
            var dir = Path.GetDirectoryName(_storePath);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            var json = JsonSerializer.Serialize(_store);
            File.WriteAllText(_storePath, json);
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"[SignatureService] Failed to persist OTP store to disk: {ex.GetType().Name}: {ex.Message}");
        }
    }
}
