using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using MiniContract.Data;
using MiniContract.Models;

namespace MiniContract.Services;

public record ContractDash(int Total, int Draft, int AwaitingSign, int Completed, decimal TotalValue,
    List<(string Status, int Count)> ByStatus);

public class ContractInfoUpdateInput
{
    public string? ContractNo { get; set; }
    public string? Title { get; set; }
    public int? TypeId { get; set; }
    public string? TContractCode { get; set; }
    public string? TContracName { get; set; }
    public string? ContractRefNo { get; set; }
    public DateTime? ContractDate { get; set; }
    public DateTime? EffDateStart { get; set; }
    public DateTime? EffDateEnd { get; set; }
    public string? CurrencyCode { get; set; }
    public string? CurrencyName { get; set; }
    public decimal CurrencyRate { get; set; } = 1m;
    public decimal Value { get; set; }
    public decimal ValPaymented { get; set; }
    public string? Note { get; set; }
    public string? Body { get; set; }
    public string? ChannelTypeContract { get; set; }
    public string? ChannelTypeOTP { get; set; }
    public bool FlagContractAnnex { get; set; }
    public bool FlagCheckOrderSign { get; set; }
    public bool FlagSysGenAccessKey { get; set; }
    public bool FlagCheckOTP { get; set; }
    public bool FlagCreatePartnerSignFirst { get; set; }
    public string? ContractFileName { get; set; }
    public string? ContractFilePath { get; set; }
    public string? ContractFileVersion { get; set; }
    public string? SignType { get; set; }
    public string? SolutionCodeSignature { get; set; }
    public string? NNTFullName { get; set; }
    public string? ContactName { get; set; }
    public string? UserNameCreate { get; set; }
    public string? PositionCreate { get; set; }
    public string? PhoneNoCreate { get; set; }
    public string? EMailCreate { get; set; }
    public EffStatus? EffStatus { get; set; }
    public string? ContractFinishReasonCode { get; set; }
    public string? ContractFinishReasonName { get; set; }
    public string? FinishDescription { get; set; }
    public string? ContractFinishReasonFilePath { get; set; }
    public string? ContractFinishReasonFilePathVersion { get; set; }
    public string? FinishFileDesc { get; set; }
}

public class CreateMultiRowInput
{
    public string? ContractNo { get; set; }
    public string? PartyCode { get; set; } = "PARTY_B";
    public string? CustomerCodeSys { get; set; }
    public string? CustomerCode { get; set; }
    public string CustomerName { get; set; } = "";
    public string? TaxCode { get; set; }
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public string? CustomerAddress { get; set; }
    public string? CustomerWebsite { get; set; }
    public string? BankCode { get; set; }
    public string? BankName { get; set; }
    public string? BankAccountNo { get; set; }
    public string? RepresentName { get; set; }
    public string? RepresentPosition { get; set; }
    public decimal? ValContract { get; set; }
    public string? Description { get; set; }
    public string? Remark { get; set; }
}

public class CreateMultiFileInput
{
    public string ContractFileName { get; set; } = "";
    public string? ContractFilePath { get; set; }
    public string? ContractFileDesc { get; set; }
    public bool FlagPublic { get; set; } = true;
}

public class CreateMultiElementInput
{
    public string ElementType { get; set; } = "DIGITAL";
    public string? ElementCode { get; set; }
    public string? ElementName { get; set; }
    public string? PartyCode { get; set; } = "PARTY_A";
    public int PageIdx { get; set; } = 1;
    public decimal ElementX { get; set; } = 60;
    public decimal ElementY { get; set; } = 640;
}

public class CreateMultiInput
{
    public string? BatchGuid { get; set; }
    public string ActionMode { get; set; } = "save"; // save | save_send | save_sign
    public string? TContractCode { get; set; }
    public string? TContracName { get; set; }
    public string ContractName { get; set; } = "";
    public int? TypeId { get; set; }
    public DateTime? ContractDate { get; set; }
    public DateTime? EffDateStart { get; set; }
    public DateTime? EffDateEnd { get; set; }
    public string? Remark { get; set; }
    public string? Body { get; set; }
    public string CurrencyCode { get; set; } = "VND";
    public string? CurrencyName { get; set; } = "Việt Nam Đồng";
    public decimal CurrencyRate { get; set; } = 1m;
    public decimal DefaultValContract { get; set; }
    public string? ChannelTypeContract { get; set; } = "EMAIL";
    public string? ChannelTypeOTP { get; set; } = "EMAIL";
    public bool FlagSysGenAccessKey { get; set; }
    public bool FlagCheckOrderSign { get; set; }
    public bool FlagCreatePartnerSignFirst { get; set; }
    public bool FlagContractAnnex { get; set; }
    public string? ContractRefNo { get; set; }
    public string ContractNoGenMode { get; set; } = "SYSGEN"; // SYSGEN | NHAPEXCEL
    public string TypefixCode { get; set; } = "PREFIX";       // PREFIX | POSTFIX
    public string? TypefixInput { get; set; }
    public int SeqNumberLength { get; set; } = 4;
    public int NumberStart { get; set; } = 1;
    public string? ContractFileName { get; set; }
    public string? ContractFilePath { get; set; }
    public string? SignType { get; set; } = "USBTOKEN";
    public string PartyAName { get; set; } = "Công ty HTC";
    public string? PartyATaxCode { get; set; } = "0100112233";
    public string? PartyAEmail { get; set; } = "htc@corp.vn";
    public string? PartyAPhone { get; set; }
    public string? CreatedBy { get; set; } = "web";
    public List<CreateMultiRowInput> Rows { get; set; } = [];
    public List<CreateMultiFileInput> Files { get; set; } = [];
    public List<CreateMultiElementInput> Elements { get; set; } = [];
}

public record CreateMultiResult(bool Ok, string Message, string BatchGuid, List<int> CreatedIds, List<string> CreatedNumbers);

public class SignMultiInput
{
    public string? BatchGuid { get; set; }
    public List<int> ContractIds { get; set; } = [];
    public SignMethod Method { get; set; } = SignMethod.DigitalCertificate;
    public string SignType { get; set; } = "USBTOKEN"; // USBTOKEN | SERVER | REMOTE
    public string ElementType { get; set; } = "DIGITAL"; // DIGITAL | ELECTRONIC | SHORT
    public string? SigningReason { get; set; }
    public string? SerialNumberCA { get; set; }
    public bool SendAfterSign { get; set; } = true;
    public bool SignAllParties { get; set; }
}

public record SignMultiItemResult(int ContractId, string Code, string? ContractNo, bool Ok, bool Sent, string Message);
public record SignMultiResult(string BatchGuid, int Total, int SignedCount, int FailedCount, int SentCount, List<SignMultiItemResult> Items);

public class SignInfoInput
{
    public int? PartyId { get; set; }
    public SignMethod Method { get; set; } = SignMethod.DigitalCertificate;
    public string? OtpCode { get; set; }
    public string SignType { get; set; } = "USBTOKEN";
    public string ElementType { get; set; } = "DIGITAL";
    public string? SigningReason { get; set; }
    public string? SerialNumberCA { get; set; }
    public bool SendAfterSign { get; set; }
    public bool SignAllPositions { get; set; } = true;
    public List<int>? ElementIds { get; set; }
}

public interface IContractService
{
    Task<List<Contract>> ListAsync(ContractStatus? status, string? q);
    Task<Contract?> GetAsync(int id);
    Task<List<ContractType>> TypesAsync();
    Task<int> CreateAsync(Contract c, List<ContractParty> parties);
    Task SendAsync(int id);
    Task CancelAsync(int id);
    Task<(bool ok, string msg)> SignCksAsync(int contractId, int partyId);
    string OtpGenerate(int partyId);
    Task<(bool ok, string msg)> SignOtpAsync(int contractId, int partyId, string code);
    Task<ContractDash> DashboardAsync();

    // ── Wave 1: 4 màn hình lõi hợp đồng ──────────────────────────────
    Task<(bool ok, string msg)> UpdateInfoDetailAsync(int id, ContractInfoUpdateInput input);
    Task<(bool ok, string msg)> UpdateRemarkAsync(int id, string? remark);
    Task<CreateMultiResult> CreateMultiAsync(CreateMultiInput input);
    Task<List<Contract>> ListForSignMultiAsync(string? q, ContractStatus? status);
    Task<SignMultiResult> SignMultiAsync(SignMultiInput input);
    Task<(bool ok, string msg)> SignInfoAsync(int contractId, SignInfoInput input);
}

public class ContractService(AppDbContext db, ISignatureService signer, OtpService otp) : IContractService
{
    private static readonly Regex EmailRegex = new(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", RegexOptions.Compiled);

    public async Task<List<Contract>> ListAsync(ContractStatus? status, string? q)
    {
        var query = db.Contracts.Include(c => c.Type).Include(c => c.Parties).AsQueryable();
        if (status.HasValue) query = query.Where(c => c.Status == status.Value);
        if (!string.IsNullOrWhiteSpace(q))
        {
            var pattern = $"%{q.Trim()}%";
            query = query.Where(c =>
                EF.Functions.Like(c.Title, pattern) ||
                EF.Functions.Like(c.Code, pattern) ||
                (c.ContractNo != null && EF.Functions.Like(c.ContractNo, pattern)));
        }
        var list = await query.ToListAsync();
        return list.OrderByDescending(c => c.CreatedAt).ToList();
    }

    public Task<Contract?> GetAsync(int id) =>
        db.Contracts
          .Include(c => c.Type)
          .Include(c => c.Parties)
          .Include(c => c.Signatures)
          .Include(c => c.Files)
          .Include(c => c.Elements)
          .FirstOrDefaultAsync(c => c.Id == id);

    public Task<List<ContractType>> TypesAsync() => db.ContractTypes.OrderBy(t => t.Name).ToListAsync();

    public async Task<int> CreateAsync(Contract c, List<ContractParty> parties)
    {
        var count = await db.Contracts.CountAsync();
        if (string.IsNullOrWhiteSpace(c.Code))
            c.Code = await NextUniqueCodeAsync(count + 1);
        if (string.IsNullOrWhiteSpace(c.ContractNo))
            c.ContractNo = c.Code;
        c.Status = ContractStatus.Draft;
        RecalcTotals(c);

        int order = 1;
        foreach (var p in parties.Where(p => !string.IsNullOrWhiteSpace(p.Name)))
        {
            p.SignOrder = order++;
            if (string.IsNullOrWhiteSpace(p.CustomerName)) p.CustomerName = p.Name;
            if (string.IsNullOrWhiteSpace(p.PartyCode))
                p.PartyCode = p.Role == PartyRole.PartyA ? "PARTY_A" : $"PARTY_B{p.SignOrder - 1}";
            if (p.Role == PartyRole.PartyA) p.FlagOrgCreate = true;
            if (p.ValContract == 0 && c.Value > 0) p.ValContract = c.Value;
            p.ValExchange = Math.Round(p.ValContract * (c.CurrencyRate <= 0 ? 1m : c.CurrencyRate), 2);
            p.ValRemain = p.ValContract - p.ValPaymented;
            if (string.IsNullOrWhiteSpace(p.ContractPartyStatus)) p.ContractPartyStatus = "PENDING";
            if (string.IsNullOrWhiteSpace(p.UserSignStatus)) p.UserSignStatus = "PENDING";
            c.Parties.Add(p);
        }
        c.FlagElement = c.Elements.Count > 0;
        db.Contracts.Add(c);
        await db.SaveChangesAsync();
        return c.Id;
    }

    public async Task SendAsync(int id)
    {
        var c = await db.Contracts.Include(x => x.Parties).FirstOrDefaultAsync(x => x.Id == id) ?? throw new KeyNotFoundException();
        if (c.Status != ContractStatus.Draft) throw new InvalidOperationException("Chỉ gửi ký hợp đồng ở trạng thái Nháp.");
        if (c.Parties.Count == 0) throw new InvalidOperationException("Hợp đồng chưa có bên tham gia.");
        c.Status = ContractStatus.Sent;
        c.SentAt = DateTime.Now;
        c.FlagSendUserAll = true;
        foreach (var p in c.Parties)
        {
            if (!p.HasSigned)
            {
                p.ContractPartyStatus = "ONPROCESS";
                p.UserSignStatus = "PENDING";
            }
            if (c.FlagSysGenAccessKey && string.IsNullOrWhiteSpace(p.AccessKey))
                p.AccessKey = $"AK{Random.Shared.Next(100000, 999999)}";
        }
        await db.SaveChangesAsync();
    }

    public async Task CancelAsync(int id)
    {
        var c = await db.Contracts.Include(x => x.Parties).FirstOrDefaultAsync(x => x.Id == id) ?? throw new KeyNotFoundException();
        if (c.Status == ContractStatus.Completed) throw new InvalidOperationException("Không hủy hợp đồng đã hoàn tất.");
        c.Status = ContractStatus.Cancelled;
        c.CancelAt = DateTime.Now;
        foreach (var p in c.Parties.Where(x => !x.HasSigned))
            p.ContractPartyStatus = "CANCELED";
        await db.SaveChangesAsync();
    }

    public async Task<(bool ok, string msg)> SignCksAsync(int contractId, int partyId)
        => await SignPartyInternalAsync(contractId, partyId, SignMethod.DigitalCertificate, null, "USBTOKEN", "DIGITAL", null, null, null, null);

    public string OtpGenerate(int partyId) => otp.Generate(partyId);

    public async Task<(bool ok, string msg)> SignOtpAsync(int contractId, int partyId, string code)
        => await SignPartyInternalAsync(contractId, partyId, SignMethod.Otp, code, "REMOTE", "ELECTRONIC", null, null, null, null);

    public async Task<ContractDash> DashboardAsync()
    {
        var all = await db.Contracts.ToListAsync();
        var byStatus = all.GroupBy(c => c.Status).Select(g => (g.Key.ToString(), g.Count())).ToList();
        return new ContractDash(
            all.Count,
            all.Count(c => c.Status == ContractStatus.Draft),
            all.Count(c => c.Status is ContractStatus.Sent or ContractStatus.PartiallySigned),
            all.Count(c => c.Status == ContractStatus.Completed),
            all.Where(c => c.Status == ContractStatus.Completed).Sum(c => c.Value),
            byStatus);
    }

    // ── Màn 1: Contract_Contract_Info_Detail ─────────────────────────
    public async Task<(bool ok, string msg)> UpdateInfoDetailAsync(int id, ContractInfoUpdateInput input)
    {
        var c = await GetAsync(id);
        if (c == null) return (false, "Không tìm thấy hợp đồng.");
        if (c.Status != ContractStatus.Draft)
            return (false, "Chỉ sửa được thông tin chung khi hợp đồng ở trạng thái Bản nháp (PENDING).");
        if (string.IsNullOrWhiteSpace(input.ContractNo))
            return (false, "Số hợp đồng không được trống.");
        if (string.IsNullOrWhiteSpace(input.Title))
            return (false, "Tên hợp đồng không được trống.");
        if (string.IsNullOrWhiteSpace(input.ChannelTypeContract))
            return (false, "Kênh gửi HĐ/TL không được trống.");
        if (string.IsNullOrWhiteSpace(input.ChannelTypeOTP))
            return (false, "Kênh gửi OTP không được trống.");
        if (input.FlagContractAnnex && string.IsNullOrWhiteSpace(input.ContractRefNo))
            return (false, "Là phụ lục thì HĐ/TL tham chiếu không được trống.");
        if (input.EffDateStart.HasValue && input.EffDateEnd.HasValue && input.EffDateEnd.Value < input.EffDateStart.Value)
            return (false, "Ngày hết hiệu lực phải sau hoặc bằng ngày hiệu lực.");

        var normNo = input.ContractNo.Trim();
        if (normNo.Length >= 2)
        {
            var lowerNo = normNo.ToLower();
            var dup = await db.Contracts.AnyAsync(x => x.Id != id && x.ContractNo != null && x.ContractNo.ToLower() == lowerNo);
            if (dup) return (false, $"Số hợp đồng '{normNo}' đã tồn tại.");
        }

        c.ContractNo = normNo;
        c.Title = input.Title.Trim();
        c.TypeId = input.TypeId;
        c.TContractCode = input.TContractCode?.Trim();
        c.TContracName = input.TContracName?.Trim();
        c.ContractRefNo = input.ContractRefNo?.Trim();
        c.ContractDate = input.ContractDate;
        c.EffDateStart = input.EffDateStart;
        c.EffDateEnd = input.EffDateEnd;
        c.CurrencyCode = string.IsNullOrWhiteSpace(input.CurrencyCode) ? "VND" : input.CurrencyCode.Trim().ToUpperInvariant();
        c.CurrencyName = string.IsNullOrWhiteSpace(input.CurrencyName) ? CurrencyLabel(c.CurrencyCode) : input.CurrencyName.Trim();
        c.CurrencyRate = input.CurrencyRate <= 0 ? 1m : input.CurrencyRate;
        c.Value = input.Value;
        c.ValPaymented = input.ValPaymented;
        RecalcTotals(c);

        c.Note = input.Note?.Length > 400 ? input.Note[..400] : input.Note;
        if (input.Body != null) c.Body = input.Body;
        c.ChannelTypeContract = NormalizeChannels(input.ChannelTypeContract);
        c.ChannelTypeOTP = NormalizeChannels(input.ChannelTypeOTP);
        c.FlagContractAnnex = input.FlagContractAnnex;
        c.FlagCheckOrderSign = input.FlagCheckOrderSign;
        c.FlagSysGenAccessKey = input.FlagSysGenAccessKey;
        c.FlagCheckOTP = input.FlagCheckOTP;
        c.FlagCreatePartnerSignFirst = input.FlagCreatePartnerSignFirst;
        c.ContractFileName = input.ContractFileName?.Trim();
        c.ContractFilePath = input.ContractFilePath?.Trim();
        c.ContractFileVersion = input.ContractFileVersion?.Trim();
        c.SignType = string.IsNullOrWhiteSpace(input.SignType) ? "USBTOKEN" : input.SignType.Trim().ToUpperInvariant();
        c.SolutionCodeSignature = input.SolutionCodeSignature?.Trim();
        c.NNTFullName = input.NNTFullName?.Trim();
        c.ContactName = input.ContactName?.Trim();
        c.UserNameCreate = input.UserNameCreate?.Trim();
        c.PositionCreate = input.PositionCreate?.Trim();
        c.PhoneNoCreate = input.PhoneNoCreate?.Trim();
        c.EMailCreate = input.EMailCreate?.Trim();
        if (input.EffStatus.HasValue)
        {
            c.EffStatus = input.EffStatus.Value;
            if (c.EffStatus == EffStatus.Finished && c.FinishedAt == null) c.FinishedAt = DateTime.Now;
        }
        c.ContractFinishReasonCode = input.ContractFinishReasonCode?.Trim();
        c.ContractFinishReasonName = input.ContractFinishReasonName?.Trim();
        c.FinishDescription = input.FinishDescription?.Trim();
        c.ContractFinishReasonFilePath = input.ContractFinishReasonFilePath?.Trim();
        c.ContractFinishReasonFilePathVersion = input.ContractFinishReasonFilePathVersion?.Trim();
        c.FinishFileDesc = input.FinishFileDesc?.Trim();

        foreach (var p in c.Parties)
        {
            p.ValContract = c.Value;
            p.ValPaymented = c.ValPaymented;
            p.ValExchange = c.ValExchange;
            p.ValRemain = c.ValRemain;
            p.Remark = c.Note;
        }

        await db.SaveChangesAsync();
        return (true, $"Đã cập nhật thông tin chi tiết hợp đồng {c.ContractNo}.");
    }

    public async Task<(bool ok, string msg)> UpdateRemarkAsync(int id, string? remark)
    {
        var c = await db.Contracts.Include(x => x.Parties).FirstOrDefaultAsync(x => x.Id == id);
        if (c == null) return (false, "Không tìm thấy hợp đồng.");
        if (c.Status is not (ContractStatus.Draft or ContractStatus.Sent or ContractStatus.PartiallySigned))
            return (false, "Chỉ sửa ghi chú khi hợp đồng ở trạng thái Bản nháp hoặc Đang xử lý.");
        var trimmed = (remark ?? "").Trim();
        if (trimmed.Length > 400) trimmed = trimmed[..400];
        c.Note = trimmed;
        foreach (var p in c.Parties.Where(x => x.FlagOrgCreate))
            p.Remark = trimmed;
        await db.SaveChangesAsync();
        return (true, "Đã cập nhật ghi chú hợp đồng.");
    }

    // ── Màn 3: CreateMulti ───────────────────────────────────────────
    public async Task<CreateMultiResult> CreateMultiAsync(CreateMultiInput input)
    {
        var batchGuid = string.IsNullOrWhiteSpace(input.BatchGuid) ? Guid.NewGuid().ToString("N") : input.BatchGuid.Trim();

        if (string.IsNullOrWhiteSpace(input.ContractName))
            return new(false, "Tên HĐ/TL không được trống.", batchGuid, [], []);
        if (string.IsNullOrWhiteSpace(input.ChannelTypeContract))
            return new(false, "Chưa chọn kênh gửi HĐ/TL.", batchGuid, [], []);
        if (string.IsNullOrWhiteSpace(input.ChannelTypeOTP))
            return new(false, "Chưa chọn kênh gửi OTP.", batchGuid, [], []);
        if (input.EffDateStart.HasValue && input.EffDateEnd.HasValue && input.EffDateEnd.Value < input.EffDateStart.Value)
            return new(false, "Ngày hết hiệu lực phải sau ngày hiệu lực.", batchGuid, [], []);
        if (input.Rows == null || input.Rows.Count == 0)
            return new(false, "Cần ít nhất 1 dòng đối tác để tạo hợp đồng.", batchGuid, [], []);

        var genMode = (input.ContractNoGenMode ?? "SYSGEN").Trim().ToUpperInvariant();
        var typefixCode = (input.TypefixCode ?? "PREFIX").Trim().ToUpperInvariant();
        if (genMode == "SYSGEN")
        {
            if (string.IsNullOrWhiteSpace(input.TypefixInput))
                return new(false, "Tiền tố/Hậu tố không được trống khi chọn tự sinh số HĐ.", batchGuid, [], []);
            if (input.SeqNumberLength <= 0 || input.SeqNumberLength > 10)
                return new(false, "Độ dài tuần tự phải từ 1 đến 10.", batchGuid, [], []);
            if (input.NumberStart < 0)
                return new(false, "Số bắt đầu không hợp lệ.", batchGuid, [], []);
        }

        // Validate từng dòng đối tác theo CreateMulti.cshtml:1387-1434
        var assignedNos = new List<string>();
        var batchNoSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        for (int i = 0; i < input.Rows.Count; i++)
        {
            var r = input.Rows[i];
            if (string.IsNullOrWhiteSpace(r.CustomerName))
                return new(false, $"Dòng {i + 1}: Tên đơn vị đối tác không được trống.", batchGuid, [], []);
            if (string.IsNullOrWhiteSpace(r.TaxCode))
                return new(false, $"Dòng {i + 1} ({r.CustomerName}): Mã số thuế (MST) không được trống.", batchGuid, [], []);
            if (string.IsNullOrWhiteSpace(r.Email) || !EmailRegex.IsMatch(r.Email.Trim()))
                return new(false, $"Dòng {i + 1} ({r.CustomerName}): Email không hợp lệ.", batchGuid, [], []);

            string contractNo;
            if (genMode == "SYSGEN" && string.IsNullOrWhiteSpace(r.ContractNo))
            {
                var seq = (input.NumberStart + i).ToString().PadLeft(input.SeqNumberLength, '0');
                var fix = input.TypefixInput!.Trim();
                contractNo = typefixCode == "POSTFIX" ? $"{seq}{fix}" : $"{fix}{seq}";
            }
            else
            {
                contractNo = (r.ContractNo ?? "").Trim();
                if (string.IsNullOrWhiteSpace(contractNo))
                    return new(false, $"Dòng {i + 1} ({r.CustomerName}): Số hợp đồng không được trống.", batchGuid, [], []);
            }

            if (!batchNoSet.Add(contractNo))
                return new(false, $"Trùng số hợp đồng '{contractNo}' ngay trong danh sách tạo lô.", batchGuid, [], []);

            var lowerNo = contractNo.ToLower();
            if (await db.Contracts.AnyAsync(x => x.ContractNo != null && x.ContractNo.ToLower() == lowerNo))
                return new(false, $"Số hợp đồng '{contractNo}' đã tồn tại trong hệ thống.", batchGuid, [], []);

            assignedNos.Add(contractNo);
        }

        var currencyCode = string.IsNullOrWhiteSpace(input.CurrencyCode) ? "VND" : input.CurrencyCode.Trim().ToUpperInvariant();
        var currencyRate = input.CurrencyRate <= 0 ? 1m : input.CurrencyRate;
        var channelContract = NormalizeChannels(input.ChannelTypeContract);
        var channelOtp = NormalizeChannels(input.ChannelTypeOTP);
        var signType = string.IsNullOrWhiteSpace(input.SignType) ? "USBTOKEN" : input.SignType.Trim().ToUpperInvariant();
        var actionMode = (input.ActionMode ?? "save").Trim().ToLowerInvariant();
        var contractType = input.TypeId.HasValue ? await db.ContractTypes.FirstOrDefaultAsync(t => t.Id == input.TypeId.Value) : null;
        var createdIds = new List<int>();
        var createdNos = new List<string>();

        for (int i = 0; i < input.Rows.Count; i++)
        {
            var r = input.Rows[i];
            var contractNo = assignedNos[i];
            var valContract = r.ValContract ?? input.DefaultValContract;
            var code = await NextUniqueCodeAsync(await db.Contracts.CountAsync() + 1);
            var c = new Contract
            {
                Code = code,
                ContractNo = contractNo,
                TContractCode = input.TContractCode?.Trim(),
                TContracName = input.TContracName?.Trim(),
                Title = $"{input.ContractName.Trim()} — {r.CustomerName.Trim()}",
                TypeId = input.TypeId,
                Body = string.IsNullOrWhiteSpace(input.Body) ? (contractType?.BodyTemplate ?? "") : input.Body,
                Value = valContract,
                CurrencyCode = currencyCode,
                CurrencyName = string.IsNullOrWhiteSpace(input.CurrencyName) ? CurrencyLabel(currencyCode) : input.CurrencyName.Trim(),
                CurrencyRate = currencyRate,
                ValExchange = Math.Round(valContract * currencyRate, 2),
                ValPaymented = 0m,
                ValRemain = valContract,
                ContractDate = input.ContractDate ?? DateTime.Now.Date,
                EffDateStart = input.EffDateStart,
                EffDateEnd = input.EffDateEnd,
                Note = input.Remark?.Length > 500 ? input.Remark[..500] : input.Remark,
                ChannelTypeContract = channelContract,
                ChannelTypeOTP = channelOtp,
                FlagSysGenAccessKey = input.FlagSysGenAccessKey,
                FlagCheckOrderSign = input.FlagCheckOrderSign,
                FlagCreatePartnerSignFirst = input.FlagCreatePartnerSignFirst,
                FlagContractAnnex = input.FlagContractAnnex,
                ContractRefNo = input.ContractRefNo?.Trim(),
                FlagOrgCreate = true,
                FlagActive = true,
                ContractFileName = string.IsNullOrWhiteSpace(input.ContractFileName) ? $"{contractNo}.pdf" : input.ContractFileName.Trim(),
                ContractFilePath = input.ContractFilePath?.Trim(),
                ContractFileVersion = "1.0",
                SignType = signType,
                BatchGuid = batchGuid,
                ContractNoGenMode = genMode,
                TypefixCode = typefixCode,
                TypefixInput = input.TypefixInput?.Trim(),
                SeqNumberLength = input.SeqNumberLength,
                NNTFullName = input.PartyAName.Trim(),
                EMailCreate = input.PartyAEmail?.Trim(),
                PhoneNoCreate = input.PartyAPhone?.Trim(),
                CreatedBy = string.IsNullOrWhiteSpace(input.CreatedBy) ? "web" : input.CreatedBy.Trim(),
                CreatedAt = DateTime.Now
            };

            var partyA = new ContractParty
            {
                Name = input.PartyAName.Trim(),
                CustomerName = input.PartyAName.Trim(),
                PartyCode = "PARTY_A",
                TaxCode = input.PartyATaxCode?.Trim(),
                Email = input.PartyAEmail?.Trim(),
                Phone = input.PartyAPhone?.Trim(),
                Role = PartyRole.PartyA,
                SignOrder = 1,
                FlagOrgCreate = true,
                ValContract = valContract,
                ValExchange = c.ValExchange,
                ValRemain = valContract,
                ContractPartyStatus = "PENDING",
                UserSignStatus = "PENDING"
            };
            var partyB = new ContractParty
            {
                Name = string.IsNullOrWhiteSpace(r.RepresentName) ? r.CustomerName.Trim() : r.RepresentName.Trim(),
                CustomerName = r.CustomerName.Trim(),
                PartyCode = string.IsNullOrWhiteSpace(r.PartyCode) ? "PARTY_B" : r.PartyCode.Trim().ToUpperInvariant(),
                CustomerCodeSys = r.CustomerCodeSys?.Trim(),
                CustomerCode = r.CustomerCode?.Trim(),
                TaxCode = r.TaxCode?.Trim(),
                Email = r.Email?.Trim(),
                Phone = r.Phone?.Trim(),
                CustomerAddress = r.CustomerAddress?.Trim(),
                CustomerWebsite = r.CustomerWebsite?.Trim(),
                BankCode = r.BankCode?.Trim(),
                BankName = r.BankName?.Trim(),
                BankAccountNo = r.BankAccountNo?.Trim(),
                RepresentName = r.RepresentName?.Trim(),
                RepresentPosition = r.RepresentPosition?.Trim(),
                Description = r.Description?.Trim(),
                Remark = r.Remark?.Trim(),
                Role = PartyRole.PartyB,
                SignOrder = 2,
                FlagOrgCreate = false,
                ValContract = valContract,
                ValExchange = c.ValExchange,
                ValRemain = valContract,
                ContractPartyStatus = "PENDING",
                UserSignStatus = "PENDING"
            };

            int fIdx = 1;
            foreach (var f in input.Files.Where(x => !string.IsNullOrWhiteSpace(x.ContractFileName)))
            {
                c.Files.Add(new ContractFile
                {
                    Idx = fIdx++,
                    ContractFileName = f.ContractFileName.Trim(),
                    ContractFilePath = f.ContractFilePath?.Trim(),
                    ContractFileDesc = f.ContractFileDesc?.Trim(),
                    FlagPublic = f.FlagPublic,
                    FlagActive = true
                });
            }

            if (input.Elements.Count > 0)
            {
                int eIdx = 1;
                foreach (var el in input.Elements)
                {
                    c.Elements.Add(new ContractElement
                    {
                        ElementId = $"{code}-EL-{eIdx++}",
                        PartyCode = string.IsNullOrWhiteSpace(el.PartyCode) ? "PARTY_A" : el.PartyCode.Trim().ToUpperInvariant(),
                        ElementType = string.IsNullOrWhiteSpace(el.ElementType) ? "DIGITAL" : el.ElementType.Trim().ToUpperInvariant(),
                        ElementCode = el.ElementCode?.Trim(),
                        ElementName = string.IsNullOrWhiteSpace(el.ElementName) ? Ui.ElementTypeLabel(el.ElementType) : el.ElementName.Trim(),
                        PageIdx = el.PageIdx <= 0 ? 1 : el.PageIdx,
                        ElementX = el.ElementX,
                        ElementY = el.ElementY,
                        ElementSignStatus = "Pending"
                    });
                }
            }
            else
            {
                c.Elements.Add(new ContractElement
                {
                    ElementId = $"{code}-EL-1", PartyCode = "PARTY_A", ElementType = "DIGITAL",
                    ElementCode = "SIGN_A", ElementName = $"Chữ ký số — {partyA.CustomerName}", PageIdx = 1, ElementX = 60, ElementY = 640
                });
                c.Elements.Add(new ContractElement
                {
                    ElementId = $"{code}-EL-2", PartyCode = partyB.PartyCode, ElementType = "DIGITAL",
                    ElementCode = "SIGN_B", ElementName = $"Chữ ký số — {partyB.CustomerName}", PageIdx = 1, ElementX = 320, ElementY = 640
                });
            }

            var id = await CreateAsync(c, [partyA, partyB]);
            createdIds.Add(id);
            createdNos.Add(contractNo);

            if (actionMode is "save_send" or "save_sign")
            {
                await SendAsync(id);
                if (actionMode == "save_sign")
                {
                    var saved = await GetAsync(id);
                    var pA = saved?.Parties.OrderBy(p => p.SignOrder).FirstOrDefault(p => p.Role == PartyRole.PartyA);
                    if (pA != null)
                        await SignPartyInternalAsync(id, pA.Id, SignMethod.DigitalCertificate, null, signType, "DIGITAL", "Ký & gửi tạo lô", null, batchGuid, null);
                }
            }
        }

        var modeText = actionMode switch
        {
            "save_send" => "tạo & gửi ký",
            "save_sign" => "tạo, ký Bên A & gửi ký",
            _ => "tạo nháp"
        };
        return new(true, $"Đã {modeText} thành công {createdIds.Count} hợp đồng (lô {batchGuid[..Math.Min(8, batchGuid.Length)]}).", batchGuid, createdIds, createdNos);
    }

    // ── Màn 2: SignMulti ─────────────────────────────────────────────
    public async Task<List<Contract>> ListForSignMultiAsync(string? q, ContractStatus? status)
    {
        var query = db.Contracts
            .Include(c => c.Type)
            .Include(c => c.Parties)
            .Include(c => c.Elements)
            .Include(c => c.Signatures)
            .Where(c => c.Status != ContractStatus.Cancelled);

        if (status.HasValue) query = query.Where(c => c.Status == status.Value);
        else query = query.Where(c => c.Status != ContractStatus.Completed);

        if (!string.IsNullOrWhiteSpace(q))
        {
            var pattern = $"%{q.Trim()}%";
            query = query.Where(c =>
                EF.Functions.Like(c.Title, pattern) ||
                EF.Functions.Like(c.Code, pattern) ||
                (c.ContractNo != null && EF.Functions.Like(c.ContractNo, pattern)));
        }
        var list = await query.ToListAsync();
        return list.OrderByDescending(c => c.CreatedAt).ToList();
    }

    public async Task<SignMultiResult> SignMultiAsync(SignMultiInput input)
    {
        var batchGuid = string.IsNullOrWhiteSpace(input.BatchGuid) ? Guid.NewGuid().ToString("N") : input.BatchGuid.Trim();
        var ids = (input.ContractIds ?? []).Distinct().ToList();
        var items = new List<SignMultiItemResult>();
        int signedCount = 0, failedCount = 0, sentCount = 0;

        foreach (var id in ids)
        {
            var c = await GetAsync(id);
            if (c == null)
            {
                failedCount++;
                items.Add(new(id, "", null, false, false, "Không tìm thấy hợp đồng."));
                continue;
            }
            if (c.Status == ContractStatus.Completed || c.Status == ContractStatus.Cancelled)
            {
                failedCount++;
                items.Add(new(c.Id, c.Code, c.ContractNo, false, false, $"Hợp đồng ở trạng thái {Ui.Status(c.Status).text}, không thể ký."));
                continue;
            }

            bool sentNow = false;
            if (c.Status == ContractStatus.Draft)
            {
                if (!input.SendAfterSign)
                {
                    failedCount++;
                    items.Add(new(c.Id, c.Code, c.ContractNo, false, false, "Hợp đồng đang ở Bản nháp — cần bật 'Ký và gửi' để gửi trước khi ký."));
                    continue;
                }
                await SendAsync(c.Id);
                sentNow = true;
                sentCount++;
                c = await GetAsync(id);
            }

            var pendingParties = c!.Parties.Where(p => !p.HasSigned).OrderBy(p => p.SignOrder).ToList();
            if (pendingParties.Count == 0)
            {
                failedCount++;
                items.Add(new(c.Id, c.Code, c.ContractNo, false, sentNow, "Không còn bên nào chờ ký."));
                continue;
            }

            var targets = input.SignAllParties ? pendingParties : [pendingParties[0]];
            bool anyOk = false;
            string lastMsg = "";
            foreach (var p in targets)
            {
                var otpCode = input.Method == SignMethod.Otp ? otp.Generate(p.Id) : null;
                var (ok, msg) = await SignPartyInternalAsync(
                    c.Id, p.Id, input.Method, otpCode,
                    input.SignType, input.ElementType, input.SigningReason, input.SerialNumberCA, batchGuid, null);
                lastMsg = msg;
                if (ok) anyOk = true;
                else break;
            }

            if (anyOk)
            {
                signedCount++;
                items.Add(new(c.Id, c.Code, c.ContractNo, true, sentNow, lastMsg));
            }
            else
            {
                failedCount++;
                items.Add(new(c.Id, c.Code, c.ContractNo, false, sentNow, lastMsg));
            }
        }

        return new(batchGuid, ids.Count, signedCount, failedCount, sentCount, items);
    }

    // ── Màn 4: Contract_Contract_Info_Sign ───────────────────────────
    public async Task<(bool ok, string msg)> SignInfoAsync(int contractId, SignInfoInput input)
    {
        var c = await GetAsync(contractId);
        if (c == null) return (false, "Không tìm thấy hợp đồng.");
        if (c.Status == ContractStatus.Draft)
        {
            if (!input.SendAfterSign)
                return (false, "Hợp đồng đang ở Bản nháp. Bật 'Ký và gửi' hoặc gửi ký trước khi ký.");
            await SendAsync(contractId);
            c = await GetAsync(contractId);
        }

        var party = input.PartyId.HasValue
            ? c!.Parties.FirstOrDefault(p => p.Id == input.PartyId.Value)
            : c!.Parties.OrderBy(p => p.SignOrder).FirstOrDefault(p => !p.HasSigned);

        if (party == null) return (false, "Không còn bên nào chờ ký trên hợp đồng này.");

        var (ok, msg) = await SignPartyInternalAsync(
            contractId, party.Id, input.Method, input.OtpCode,
            input.SignType, input.ElementType, input.SigningReason, input.SerialNumberCA, null,
            input.SignAllPositions ? null : input.ElementIds);

        return (ok, msg);
    }

    // ── helpers ──────────────────────────────────────────────────────
    private async Task<(bool ok, string msg)> SignPartyInternalAsync(
        int contractId, int partyId, SignMethod method, string? otpCode,
        string? signType, string? elementType, string? signingReason,
        string? serialNumberCA, string? batchGuid, List<int>? elementIds)
    {
        var (c, p, err) = await LoadForSign(contractId, partyId);
        if (err != null) return (false, err);

        // Kiểm tra thứ tự ký khi FlagCheckOrderSign = true
        if (c!.FlagCheckOrderSign)
        {
            var prevUnsigned = c.Parties.FirstOrDefault(x => x.SignOrder < p!.SignOrder && !x.HasSigned);
            if (prevUnsigned != null)
                return (false, $"Hợp đồng quy định thứ tự ký: '{prevUnsigned.Name}' (thứ tự {prevUnsigned.SignOrder}) phải ký trước '{p!.Name}'.");
        }

        string? certSubject = null;
        string sigValue;
        if (method == SignMethod.Otp)
        {
            if (!otp.Verify(partyId, otpCode ?? ""))
                return (false, "Mã OTP không đúng hoặc đã hết hạn.");
            sigValue = $"OTP-VERIFIED-{DateTime.UtcNow:yyyyMMddHHmmss}";
        }
        else
        {
            var (sv, cs) = signer.SignContract(c.Id, c.Title, c.Body, p!.Name);
            sigValue = sv;
            certSubject = cs;
        }

        var normSignType = string.IsNullOrWhiteSpace(signType) ? (c.SignType ?? "USBTOKEN") : signType.Trim().ToUpperInvariant();
        var normElType = string.IsNullOrWhiteSpace(elementType) ? (method == SignMethod.Otp ? "ELECTRONIC" : "DIGITAL") : elementType.Trim().ToUpperInvariant();
        var serial = string.IsNullOrWhiteSpace(serialNumberCA) ? $"SN-{c.Id:D4}-{p!.Id:D4}-{DateTime.UtcNow:HHmmss}" : serialNumberCA.Trim();
        var now = DateTime.Now;

        // Cập nhật các ô ký (ContractElements) của bên này sang Confirmed
        var elements = await db.ContractElements.Where(e => e.ContractId == c.Id).ToListAsync();
        var matchedEls = elements.Where(e =>
            e.ElementSignStatus != "Confirmed" &&
            (elementIds != null && elementIds.Count > 0
                ? elementIds.Contains(e.Id)
                : (e.PartyId == p!.Id || string.Equals(e.PartyCode, p.PartyCode, StringComparison.OrdinalIgnoreCase)))).ToList();

        int pageIdx = matchedEls.FirstOrDefault()?.PageIdx ?? 1;
        foreach (var el in matchedEls)
        {
            el.ElementSignStatus = "Confirmed";
            el.TimeOfSigning = now;
            el.ConfirmBy = p!.Name;
            el.SignTypeCTS = normSignType;
            el.SerialNumberCA = serial;
            el.SigningReason = signingReason;
        }

        db.Signatures.Add(new ContractSignature
        {
            ContractId = c.Id,
            PartyId = p!.Id,
            Method = method,
            SignerName = p.Name,
            CertSubject = certSubject,
            SignatureValue = sigValue,
            SignedAt = now,
            ElementType = normElType,
            PageIdx = pageIdx,
            SigningReason = signingReason,
            SerialNumberCA = serial,
            CertIssuer = method == SignMethod.DigitalCertificate ? "CN=MiniContract Demo CA" : "OTP-Gateway",
            CertTaxCode = p.TaxCode,
            CertNotBefore = now.Date.AddYears(-1),
            CertNotAfter = now.Date.AddYears(2),
            SignType = normSignType,
            SignFrom = "WEB",
            BatchGuid = batchGuid
        });

        MarkSigned(c, p, now);
        if (!string.IsNullOrWhiteSpace(batchGuid)) c.BatchGuid = batchGuid;
        await db.SaveChangesAsync();

        var methodLabel = method == SignMethod.Otp ? "OTP" : $"số ({Ui.SignTypeLabel(normSignType)})";
        return (true, $"{p.Name} đã ký {methodLabel} hợp đồng {c.DisplayNo}.");
    }

    private async Task<(Contract? c, ContractParty? p, string? err)> LoadForSign(int contractId, int partyId)
    {
        var c = await db.Contracts.Include(x => x.Parties).FirstOrDefaultAsync(x => x.Id == contractId);
        if (c == null) return (null, null, "Không tìm thấy hợp đồng.");
        if (c.Status is not (ContractStatus.Sent or ContractStatus.PartiallySigned))
            return (null, null, "Hợp đồng chưa được gửi ký hoặc đã kết thúc.");
        var p = c.Parties.FirstOrDefault(x => x.Id == partyId);
        if (p == null) return (null, null, "Không tìm thấy bên tham gia.");
        if (p.HasSigned) return (null, null, $"{p.Name} đã ký rồi.");
        return (c, p, null);
    }

    private static void MarkSigned(Contract c, ContractParty p, DateTime now)
    {
        p.HasSigned = true;
        p.SignedAt = now;
        p.ContractPartyStatus = "CONFIRMED";
        p.UserSignStatus = "CONFIRMED";
        var allSigned = c.Parties.All(x => x.HasSigned);
        if (allSigned)
        {
            c.Status = ContractStatus.Completed;
            c.CompletedAt = now;
            c.ConfirmBy = p.Name;
        }
        else c.Status = ContractStatus.PartiallySigned;
    }

    private static void RecalcTotals(Contract c)
    {
        var rate = c.CurrencyRate <= 0 ? 1m : c.CurrencyRate;
        c.ValExchange = Math.Round(c.Value * rate, 2);
        c.ValRemain = c.Value - c.ValPaymented;
    }

    private static string NormalizeChannels(string? raw)
    {
        var parts = (raw ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(x => x.ToUpperInvariant()).Distinct().ToList();
        return parts.Count == 0 ? "EMAIL" : string.Join(",", parts);
    }

    private static string CurrencyLabel(string code) => code.ToUpperInvariant() switch
    {
        "USD" => "Đô la Mỹ",
        "EUR" => "Euro",
        "JPY" => "Yên Nhật",
        _ => "Việt Nam Đồng"
    };

    private async Task<string> NextUniqueCodeAsync(int startSeq)
    {
        var seq = startSeq;
        while (true)
        {
            var candidate = $"HD{DateTime.Now:yyMM}-{seq:D4}";
            if (!await db.Contracts.AnyAsync(x => x.Code == candidate))
                return candidate;
            seq++;
        }
    }
}
