using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using MiniContract.Data;
using MiniContract.Models;

namespace MiniContract.Services;

public record ContractDash(int Total, int Draft, int AwaitingSign, int Completed, decimal TotalValue,
    List<(string Status, int Count)> ByStatus);

public class ContractSearchFilter
{
    public string? Keyword { get; set; }
    public string? ContractNo { get; set; }
    public string? ContractCode { get; set; }
    public string? SignBy { get; set; }
    public int? TypeId { get; set; }
    public ContractStatus? Status { get; set; }
    public string? SendStatus { get; set; } // "" | "1" Đã gửi | "0" Chưa gửi
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }
    public bool NeedToSign { get; set; }
    public int Page { get; set; } = 0;
    public int PageSize { get; set; } = 15;
}

public record ContractListPage(List<Contract> Items, int Page, int PageSize, int TotalCount, int TotalPages);

public class ContractInfoPatchInput
{
    public string? ContractCodeOS { get; set; }
    public bool? FlagIsOS { get; set; }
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
    public decimal? CurrencyRate { get; set; }
    public decimal? Value { get; set; }
    public decimal? ValPaymented { get; set; }
    public string? Note { get; set; }
    public string? Body { get; set; }
    public string? ChannelTypeContract { get; set; }
    public string? ChannelTypeOTP { get; set; }
    public bool? FlagContractAnnex { get; set; }
    public bool? FlagCheckOrderSign { get; set; }
    public bool? FlagSysGenAccessKey { get; set; }
    public bool? FlagCheckOTP { get; set; }
    public bool? FlagCreatePartnerSignFirst { get; set; }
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

public class ContractInfoUpdateInput
{
    public string? ContractCodeOS { get; set; }
    public bool? FlagIsOS { get; set; }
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
    public string? ZaloUserID { get; set; }
    public string? AccessKey { get; set; }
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
    public string? ElementTypeValue { get; set; }
    public string? PartyCode { get; set; } = "PARTY_A";
    public int PageIdx { get; set; } = 1;
    public decimal ElementX { get; set; } = 60;
    public decimal ElementY { get; set; } = 640;
    public decimal ElementWidth { get; set; } = 180;
    public decimal ElementHeight { get; set; } = 60;
}

// ── Wave 4: Contract_Contract/Create, Update, Detail, Sign ───────────
public class ContractUpsertPartyInput
{
    public string? PartyCode { get; set; }
    public PartyRole Role { get; set; } = PartyRole.PartyB;
    public bool FlagOrgCreate { get; set; }
    public string? CustomerCodeSys { get; set; }
    public string? CustomerCode { get; set; }
    public string? CustomerName { get; set; }
    public string Name { get; set; } = "";
    public string? TaxCode { get; set; }
    public string? CustomerAddress { get; set; }
    public string? CustomerWebsite { get; set; }
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public string? ZaloUserID { get; set; }
    public string? RepresentName { get; set; }
    public string? RepresentPosition { get; set; }
    public string? BankCode { get; set; }
    public string? BankName { get; set; }
    public string? BankAccountNo { get; set; }
    public string? AccessKey { get; set; }
    public decimal? ValContract { get; set; }
    public decimal ValPaymented { get; set; }
    public string? Description { get; set; }
    public string? Remark { get; set; }
}

public class ContractUpsertFullInput
{
    public string ActionMode { get; set; } = "save"; // save | save_send | save_sign
    public string? ContractCodeOS { get; set; }
    public bool? FlagIsOS { get; set; }
    public string? TContractCode { get; set; }
    public string? TContracName { get; set; }
    public string? ContractNo { get; set; }
    public string? ContractRefNo { get; set; }
    public string Title { get; set; } = "";
    public int? TypeId { get; set; }
    public DateTime? ContractDate { get; set; }
    public DateTime? EffDateStart { get; set; }
    public DateTime? EffDateEnd { get; set; }
    public string? Note { get; set; }
    public string? Body { get; set; }
    public string CurrencyCode { get; set; } = "VND";
    public string? CurrencyName { get; set; } = "Việt Nam Đồng";
    public decimal CurrencyRate { get; set; } = 1m;
    public decimal Value { get; set; }
    public decimal ValPaymented { get; set; }
    public string? ChannelTypeContract { get; set; } = "EMAIL";
    public string? ChannelTypeOTP { get; set; } = "EMAIL";
    public string? ContractFileName { get; set; }
    public string? ContractFilePath { get; set; }
    public bool FlagContractAnnex { get; set; }
    public bool FlagCheckOrderSign { get; set; }
    public bool FlagSysGenAccessKey { get; set; }
    public bool FlagCreatePartnerSignFirst { get; set; }
    public bool FlagCheckOTP { get; set; }
    public string? SignType { get; set; } = "USBTOKEN";
    public string? SolutionCodeSignature { get; set; }
    public string? NNTFullName { get; set; }
    public string? ContactName { get; set; }
    public string? UserNameCreate { get; set; }
    public string? PositionCreate { get; set; }
    public string? PhoneNoCreate { get; set; }
    public string? EMailCreate { get; set; }
    public string? CreatedBy { get; set; } = "web";
    public string? OtpCode { get; set; }
    public string? SerialNumberCA { get; set; }
    public string? SigningReason { get; set; }
    public List<ContractUpsertPartyInput> Parties { get; set; } = [];
    public List<CreateMultiFileInput> Files { get; set; } = [];
    public List<CreateMultiElementInput> Elements { get; set; } = [];
}

public record SigningViewState(
    Contract Contract,
    ContractParty? TargetParty,
    string SigningStatus, // Pending | Waiting | Signed | Finished | Canceled
    string? WaitReason,
    List<ContractElement> PosListSigning,
    List<ContractElement> ConfirmedElements);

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
    public bool FlagCheckOTP { get; set; }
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
    public string? PartyAZaloUserID { get; set; }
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
    public string? OtpCode { get; set; }
    public Dictionary<int, string>? PartyOtpCodes { get; set; }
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
    public string? ExpectedFileVersion { get; set; }
    public bool SendAfterSign { get; set; }
    public bool SignAllPositions { get; set; } = true;
    public List<int>? ElementIds { get; set; }
}

// ── Wave 2 Modal DTOs (port 1:1 Views/Contract_Contract/Modal.cshtml) ─
public class UserInContractInput
{
    public string UserCode { get; set; } = "";
    public string UserName { get; set; } = "";
    public string? EMail { get; set; }
}

public class CheckerInput
{
    public int? Id { get; set; }
    public string UserCode { get; set; } = "";
    public string UserName { get; set; } = "";
    public string? Email { get; set; }
    public string? Position { get; set; }
    public string Role { get; set; } = "checker"; // checker | confirmer
    public bool FlagSeq { get; set; } = true;
    public string? Remark { get; set; }
}

public class ContractAttrEditInput
{
    public int? ElementId { get; set; }
    public string AttributeContractCode { get; set; } = "";
    public string AttributeName { get; set; } = "";
    public string? TestData { get; set; }
}

public class FinishContractDocInput
{
    public string ContractFileName { get; set; } = "";
    public string? ContractFilePath { get; set; }
    public string? ContractFileDesc { get; set; }
    public bool FlagPublic { get; set; } = true;
}

public class FinishContractInput
{
    public DateTime? FinishedAt { get; set; }
    public string ContractFinishReasonCode { get; set; } = "";
    public string? FinishDescription { get; set; }
    public string? ContractFinishReasonFilePath { get; set; }
    public string? FinishFileDesc { get; set; }
    public string? SignType { get; set; }
    public List<FinishContractDocInput>? Docs { get; set; }
}

public class ResendItemInput
{
    public string? PartyCode { get; set; }
    public string? PartyName { get; set; }
    public string? UserName { get; set; }
    public string UserToken { get; set; } = "";
    public string ChannelType { get; set; } = "EMAIL"; // EMAIL | SMS | ZALO
    public string BulletinType { get; set; } = "CONTRACT"; // CONTRACT | OTP
    public string InfoReceive { get; set; } = "";
    public string? Remark { get; set; }
}

public class ContractTypeInput
{
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public string? Description { get; set; }
    public string? BodyTemplate { get; set; }
    public bool FlagActive { get; set; } = true;
}

public record CustomerDirectoryItem(
    int PartyId,
    string? CustomerCode,
    string CustomerName,
    string? TaxCode,
    string? Email,
    string? Phone,
    string? CustomerAddress,
    string? RepresentName,
    string? RepresentPosition,
    string? ZaloUserID);

public record ContractModalDataVm(
    Contract? Contract,
    List<Contract> AllContracts,
    List<ContractAttribute> Attributes,
    List<FinishedContractReason> FinishReasons,
    List<ContractType> ContractTypes,
    List<ContractChecker> Checkers,
    List<ContractUserAccess> UserAccesses,
    List<ContractSendHist> SendHists,
    List<Contract> RefContracts,
    List<CustomerDirectoryItem> Customers);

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

    // ── Wave 1 (đã vá theo Audit Fix Queue) ──────────────────────────
    Task<(bool ok, string msg)> UpdateInfoDetailAsync(int id, ContractInfoUpdateInput input);
    Task<(bool ok, string msg)> UpdateRemarkAsync(int id, string? remark);
    Task<CreateMultiResult> CreateMultiAsync(CreateMultiInput input);
    Task<List<Contract>> ListForSignMultiAsync(string? q, ContractStatus? status);
    Task<SignMultiResult> SignMultiAsync(SignMultiInput input);
    Task<(bool ok, string msg)> SignInfoAsync(int contractId, SignInfoInput input);
    Task<(bool ok, string msg, int? newId)> CopyContractAsync(int id);
    Task<(bool ok, string msg)> DeleteContractAsync(int id);

    // ── Wave 2: Contract_Contract/Modal.cshtml ───────────────────────
    Task<(bool exists, Contract? conflict)> CheckContractNoExistsAsync(string contractNo, string? excludeCode);
    Task<List<Contract>> SearchContractRefNoAsync(string? contractNo, string? contractName, string? contractCode);
    Task<ContractModalDataVm> GetModalDataAsync(int? contractId);
    Task<(bool ok, string msg, List<ContractUserAccess> users)> SaveUserInContractAsync(int contractId, List<UserInContractInput> users);
    Task<(bool ok, string msg, ContractChecker? checker)> AddOrUpdateCheckerAsync(int contractId, CheckerInput input);
    Task<(bool ok, string msg)> RemoveCheckerAsync(int contractId, int checkerId);
    Task<(bool ok, string msg, ContractElement? element)> UpdateAttributeElementAsync(int contractId, ContractAttrEditInput input);
    Task<(bool ok, string msg)> FinishContractAsync(int contractId, FinishContractInput input);
    Task<List<ContractSendHist>> GetSendHistAsync(int contractId);
    Task<(bool ok, string msg, List<ContractSendHist> created)> ResendContractAsync(int contractId, List<ResendItemInput> items);
    Task<(bool ok, string msg, ContractType? data)> CreateContractTypeAsync(ContractTypeInput input);
    Task<(bool ok, string msg, ContractType? data)> UpdateContractTypeAsync(int id, ContractTypeInput input);
    Task<List<CustomerDirectoryItem>> SearchCustomersAsync(string? q);
    Task<(bool ok, string msg)> UpdatePartyZaloAsync(int contractId, int partyId, string zaloUserId);

    // ── Wave 3: Contract_Contract/Index + partial update safe ────────
    Task<List<Contract>> SearchContractsAsync(ContractSearchFilter filter);
    Task<ContractListPage> SearchContractsPagedAsync(ContractSearchFilter filter);
    Task<byte[]> ExportContractsCsvAsync(ContractSearchFilter filter);
    Task<(bool ok, string msg)> PatchInfoDetailAsync(int id, ContractInfoPatchInput patch);
    Task<(bool ok, string msg, int count)> CancelMultiAsync(List<int> ids);
    Task<(bool ok, string msg, int count)> DeleteMultiDraftsAsync(List<int> ids);

    // ── Wave 4: Contract_Contract/Create, Update, Detail, Sign ───────
    Task<(bool ok, string msg, Contract? data)> CreateFullAsync(ContractUpsertFullInput input);
    Task<(bool ok, string msg, Contract? data)> UpdateFullAsync(int id, ContractUpsertFullInput input);
    Task<SigningViewState?> GetSigningViewStateAsync(int id, int? partyId = null);

    // ── Wave 6: 12 màn Contract_Contract/* (ESign, SendHist, Pdf, Multi) ─
    Task<List<ParamContractElement>> GetParamContractElementsAsync();
    Task<(bool ok, string msg, List<ContractElement> elements)> SaveContractElementsAsync(int contractId, List<ContractElementUpsertInput> elements, bool replaceAll = true);
    Task<(Contract? contract, List<ContractSendHist> items)> GetSendHistPopupAsync(int contractId, string? bulletinType, bool canSend);
    Task<(bool ok, string msg, string? errorCode, Contract? data)> ApprovedAndSignAsync(int contractId, ESignRequestInput input);
    Task<ESignBatchResult> ApprovedSignAndSendMessageBatchAsync(ESignMultiInput input, bool isRemote);
    Task<SeqContractNoGenResult> GenerateContractNosAsync(SeqContractNoGenInput input);
    Task<ValidateMultiResult> ValidateCreateMultiBatchAsync(CreateMultiInput input);
    Task<ContractTypeChannelDefaultsVm?> ChangeContractTypeDefaultsAsync(int? typeId, string? contractTypeCode);
}

public class ContractElementUpsertInput
{
    public string? ElementId { get; set; }
    public string? PartyCode { get; set; } = "PARTY_A";
    public string? UserCodeSysSign { get; set; }
    public string ElementType { get; set; } = "DIGITAL";
    public string? ParamContractCode { get; set; }
    public string? DataType { get; set; }
    public string? ElementCode { get; set; }
    public string? ElementName { get; set; }
    public string? ElementDes { get; set; }
    public string? ElementTypeValue { get; set; }
    public int PageIdx { get; set; } = 1;
    public decimal ElementX { get; set; } = 60;
    public decimal ElementY { get; set; } = 640;
    public decimal ElementWidth { get; set; } = 180;
    public decimal ElementHeight { get; set; } = 60;
    public decimal PageWidth { get; set; } = 595;
    public decimal PageHeight { get; set; } = 842;
    public string? ElementImageSpec { get; set; }
    public string? ElementImageName { get; set; }
    public string? ElementImageBGSpec { get; set; }
    public string? FlagIsFilePath { get; set; }
    public string? FontSize1 { get; set; }
    public string? FontSize2 { get; set; }
    public string? ElementOpSys { get; set; }
    public string? ElementBrowser { get; set; }
    public string? SignFrom { get; set; }
    public string? ElementIP { get; set; }
    public string? InfoToken { get; set; }
    public string? SignTypeCTS { get; set; }
}

public class ESignRequestInput
{
    public string ActionMode { get; set; } = "approve_send"; // approve | approve_send | finish
    public int? PartyId { get; set; }
    public SignMethod Method { get; set; } = SignMethod.DigitalCertificate;
    public string? OtpCode { get; set; }
    public string SignType { get; set; } = "USBTOKEN";
    public string ElementType { get; set; } = "DIGITAL";
    public string? SigningReason { get; set; }
    public string? SerialNumberCA { get; set; }
    public string? InfoToken { get; set; }
    public string? ElementOpSys { get; set; }
    public string? ElementBrowser { get; set; }
    public string? SignFrom { get; set; }
    public string? ElementIP { get; set; }
    public string? ExpectedFileVersion { get; set; }
    public string? ContractFinishReasonCode { get; set; }
    public DateTime? FinishedAt { get; set; }
    public string? FinishDescription { get; set; }
    public string? ContractFinishReasonFilePath { get; set; }
    public string? FinishFileDesc { get; set; }
    public List<ContractElementUpsertInput>? Elements { get; set; }
}

public class ESignMultiInput
{
    public string? BatchGuid { get; set; }
    public List<int> ContractIds { get; set; } = [];
    public SignMethod Method { get; set; } = SignMethod.DigitalCertificate;
    public string? OtpCode { get; set; }
    public string SignType { get; set; } = "USBTOKEN"; // USBTOKEN | SERVER | REMOTE
    public string ElementType { get; set; } = "DIGITAL";
    public string? SigningReason { get; set; }
    public string? SerialNumberCA { get; set; }
    public string? SupplierCode { get; set; }
    public string? RemoteSignAgreementUUID { get; set; }
    public string? AuthenCode { get; set; }
    public string? ElementOpSys { get; set; }
    public string? ElementBrowser { get; set; }
    public string? SignFrom { get; set; }
    public string? ElementIP { get; set; }
    public bool SendAfterSign { get; set; } = true;
    public bool SignAllParties { get; set; }
}

public record ESignBatchResult(
    string BatchGuid,
    bool IsRemote,
    int TotalContract,
    int SuccessContract,
    int FailedContract,
    int CountProcessedContract,
    List<SignMultiItemResult> Items);

public class SeqContractNoGenInput
{
    public string TypefixCode { get; set; } = "PREFIX"; // PREFIX | POSTFIX
    public string? TypefixInput { get; set; }
    public int SeqNumberLength { get; set; } = 4;
    public int NumberStart { get; set; } = 1;
    public int Count { get; set; } = 1;
}

public record SeqContractNoGenResult(bool Ok, string Message, List<string> ListContractNo);
public record ValidateMultiResult(bool Ok, List<string> Errors);
public record ContractTypeChannelDefaultsVm(
    int TypeId,
    string? Code,
    string Name,
    bool FlagGenContractNo,
    string? TypefixCode,
    string? TypefixInput,
    int? SeqNumberLength,
    string LstContractChannelStr,
    string LstContractChannelOTPStr);

public class ContractService(AppDbContext db, ISignatureService signer, OtpService otp) : IContractService
{
    private static readonly Regex EmailRegex = new(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", RegexOptions.Compiled);
    private static readonly HashSet<string> SigningElementTypes = new(StringComparer.OrdinalIgnoreCase) { "DIGITAL", "ELECTRONIC", "SHORT" };
    private static readonly HashSet<string> AllElementTypes = new(StringComparer.OrdinalIgnoreCase)
        { "DIGITAL", "ELECTRONIC", "SHORT", "CONTRACTNO", "CONTRACTDATE", "TEXT", "DATE", "NUMBER" };

    public async Task<List<Contract>> ListAsync(ContractStatus? status, string? q)
        => await SearchContractsAsync(new ContractSearchFilter { Status = status, Keyword = q });

    public async Task<List<Contract>> SearchContractsAsync(ContractSearchFilter filter)
    {
        var query = db.Contracts.Include(c => c.Type).Include(c => c.Parties).AsQueryable();
        if (filter.Status.HasValue) query = query.Where(c => c.Status == filter.Status.Value);
        if (filter.TypeId.HasValue) query = query.Where(c => c.TypeId == filter.TypeId.Value);

        if (filter.SendStatus == "1") query = query.Where(c => c.SentAt != null || c.Status != ContractStatus.Draft);
        else if (filter.SendStatus == "0") query = query.Where(c => c.SentAt == null && c.Status == ContractStatus.Draft);

        if (filter.FromDate.HasValue)
        {
            var fd = filter.FromDate.Value.Date;
            query = query.Where(c => (c.ContractDate ?? c.CreatedAt) >= fd);
        }
        if (filter.ToDate.HasValue)
        {
            var td = filter.ToDate.Value.Date.AddDays(1);
            query = query.Where(c => (c.ContractDate ?? c.CreatedAt) < td);
        }
        if (filter.NeedToSign)
        {
            query = query.Where(c =>
                (c.Status == ContractStatus.Sent || c.Status == ContractStatus.PartiallySigned) &&
                c.Parties.Any(p => !p.HasSigned));
        }

        if (!string.IsNullOrWhiteSpace(filter.ContractNo))
        {
            var pat = $"%{filter.ContractNo.Trim()}%";
            query = query.Where(c => c.ContractNo != null && EF.Functions.Like(c.ContractNo, pat));
        }
        if (!string.IsNullOrWhiteSpace(filter.ContractCode))
        {
            var pat = $"%{filter.ContractCode.Trim()}%";
            query = query.Where(c => EF.Functions.Like(c.Code, pat));
        }
        if (!string.IsNullOrWhiteSpace(filter.SignBy))
        {
            var pat = $"%{filter.SignBy.Trim()}%";
            query = query.Where(c => c.Parties.Any(p =>
                EF.Functions.Like(p.Name, pat) ||
                (p.RepresentName != null && EF.Functions.Like(p.RepresentName, pat)) ||
                (p.Email != null && EF.Functions.Like(p.Email, pat))));
        }
        if (!string.IsNullOrWhiteSpace(filter.Keyword))
        {
            var pattern = $"%{filter.Keyword.Trim()}%";
            query = query.Where(c =>
                EF.Functions.Like(c.Title, pattern) ||
                EF.Functions.Like(c.Code, pattern) ||
                (c.ContractNo != null && EF.Functions.Like(c.ContractNo, pattern)) ||
                c.Parties.Any(p => EF.Functions.Like(p.Name, pattern) ||
                    (p.CustomerName != null && EF.Functions.Like(p.CustomerName, pattern))));
        }
        var list = await query.ToListAsync();
        return list.OrderByDescending(c => c.CreatedAt).ToList();
    }

    public async Task<ContractListPage> SearchContractsPagedAsync(ContractSearchFilter filter)
    {
        var all = await SearchContractsAsync(filter);
        var page = Math.Max(0, filter.Page);
        var pageSize = filter.PageSize is > 0 and <= 200 ? filter.PageSize : 15;
        var totalCount = all.Count;
        var totalPages = totalCount == 0 ? 0 : (int)Math.Ceiling(totalCount / (double)pageSize);
        if (totalPages > 0 && page >= totalPages) page = totalPages - 1;
        var items = all.Skip(page * pageSize).Take(pageSize).ToList();
        return new ContractListPage(items, page, pageSize, totalCount, totalPages);
    }

    public async Task<byte[]> ExportContractsCsvAsync(ContractSearchFilter filter)
    {
        var all = await SearchContractsAsync(filter);
        var sb = new System.Text.StringBuilder();
        sb.AppendLine("ContractCode,ContractNo,ContractName,ContractType,ContractDate,Value,CurrencyCode,Status,EffStatus,Note");
        foreach (var c in all)
        {
            static string Esc(string? s) => "\"" + (s ?? "").Replace("\"", "\"\"") + "\"";
            sb.AppendLine(string.Join(",",
                Esc(c.Code), Esc(c.ContractNo), Esc(c.Title), Esc(c.Type?.Name),
                (c.ContractDate ?? c.CreatedAt).ToString("yyyy-MM-dd"),
                c.Value.ToString("0.##"), Esc(c.CurrencyCode),
                Esc(Ui.QContractStatusCode(c.Status)), Esc(Ui.Eff(c.EffStatus).text), Esc(c.Note)));
        }
        return new System.Text.UTF8Encoding(true).GetBytes(sb.ToString());
    }

    public async Task<(bool ok, string msg)> PatchInfoDetailAsync(int id, ContractInfoPatchInput patch)
    {
        var c = await GetAsync(id);
        if (c == null) return (false, "Không tìm thấy hợp đồng.");
        var merged = new ContractInfoUpdateInput
        {
            ContractCodeOS = patch.ContractCodeOS ?? c.ContractCodeOS,
            FlagIsOS = patch.FlagIsOS ?? c.FlagIsOS,
            ContractNo = patch.ContractNo ?? c.ContractNo,
            Title = patch.Title ?? c.Title,
            TypeId = patch.TypeId ?? c.TypeId,
            TContractCode = patch.TContractCode ?? c.TContractCode,
            TContracName = patch.TContracName ?? c.TContracName,
            ContractRefNo = patch.ContractRefNo ?? c.ContractRefNo,
            ContractDate = patch.ContractDate ?? c.ContractDate,
            EffDateStart = patch.EffDateStart ?? c.EffDateStart,
            EffDateEnd = patch.EffDateEnd ?? c.EffDateEnd,
            CurrencyCode = patch.CurrencyCode ?? c.CurrencyCode,
            CurrencyName = patch.CurrencyName ?? c.CurrencyName,
            CurrencyRate = patch.CurrencyRate ?? c.CurrencyRate,
            Value = patch.Value ?? c.Value,
            ValPaymented = patch.ValPaymented ?? c.ValPaymented,
            Note = patch.Note ?? c.Note,
            Body = patch.Body ?? c.Body,
            ChannelTypeContract = patch.ChannelTypeContract ?? c.ChannelTypeContract,
            ChannelTypeOTP = patch.ChannelTypeOTP ?? c.ChannelTypeOTP,
            FlagContractAnnex = patch.FlagContractAnnex ?? c.FlagContractAnnex,
            FlagCheckOrderSign = patch.FlagCheckOrderSign ?? c.FlagCheckOrderSign,
            FlagSysGenAccessKey = patch.FlagSysGenAccessKey ?? c.FlagSysGenAccessKey,
            FlagCheckOTP = patch.FlagCheckOTP ?? c.FlagCheckOTP,
            FlagCreatePartnerSignFirst = patch.FlagCreatePartnerSignFirst ?? c.FlagCreatePartnerSignFirst,
            ContractFileName = patch.ContractFileName ?? c.ContractFileName,
            ContractFilePath = patch.ContractFilePath ?? c.ContractFilePath,
            ContractFileVersion = patch.ContractFileVersion ?? c.ContractFileVersion,
            SignType = patch.SignType ?? c.SignType,
            SolutionCodeSignature = patch.SolutionCodeSignature ?? c.SolutionCodeSignature,
            NNTFullName = patch.NNTFullName ?? c.NNTFullName,
            ContactName = patch.ContactName ?? c.ContactName,
            UserNameCreate = patch.UserNameCreate ?? c.UserNameCreate,
            PositionCreate = patch.PositionCreate ?? c.PositionCreate,
            PhoneNoCreate = patch.PhoneNoCreate ?? c.PhoneNoCreate,
            EMailCreate = patch.EMailCreate ?? c.EMailCreate,
            EffStatus = patch.EffStatus ?? c.EffStatus,
            ContractFinishReasonCode = patch.ContractFinishReasonCode ?? c.ContractFinishReasonCode,
            ContractFinishReasonName = patch.ContractFinishReasonName ?? c.ContractFinishReasonName,
            FinishDescription = patch.FinishDescription ?? c.FinishDescription,
            ContractFinishReasonFilePath = patch.ContractFinishReasonFilePath ?? c.ContractFinishReasonFilePath,
            ContractFinishReasonFilePathVersion = patch.ContractFinishReasonFilePathVersion ?? c.ContractFinishReasonFilePathVersion,
            FinishFileDesc = patch.FinishFileDesc ?? c.FinishFileDesc
        };
        return await UpdateInfoDetailAsync(id, merged);
    }

    public async Task<(bool ok, string msg, int count)> CancelMultiAsync(List<int> ids)
    {
        if (ids == null || ids.Count == 0) return (false, "Chưa chọn hợp đồng nào.", 0);
        var items = await db.Contracts.Where(c => ids.Contains(c.Id)).ToListAsync();
        int count = 0;
        foreach (var c in items)
        {
            if (c.Status is ContractStatus.Completed or ContractStatus.Cancelled) continue;
            c.Status = ContractStatus.Cancelled;
            c.CancelAt = DateTime.Now;
            count++;
        }
        if (count == 0) return (false, "Không có hợp đồng hợp lệ để hủy (đã hoàn tất hoặc đã hủy).", 0);
        await db.SaveChangesAsync();
        return (true, $"Đã hủy {count} hợp đồng.", count);
    }

    public async Task<(bool ok, string msg, int count)> DeleteMultiDraftsAsync(List<int> ids)
    {
        if (ids == null || ids.Count == 0) return (false, "Chưa chọn hợp đồng nào.", 0);
        var items = await db.Contracts
            .Include(c => c.Parties).Include(c => c.Signatures).Include(c => c.Files).Include(c => c.Elements)
            .Where(c => ids.Contains(c.Id) && c.Status == ContractStatus.Draft)
            .ToListAsync();
        if (items.Count == 0) return (false, "Chỉ xóa được hợp đồng ở trạng thái Bản nháp.", 0);
        db.Contracts.RemoveRange(items);
        await db.SaveChangesAsync();
        return (true, $"Đã xóa {items.Count} hợp đồng nháp.", items.Count);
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
        if (string.IsNullOrWhiteSpace(c.ContractFileVersion))
            c.ContractFileVersion = "1.0";
        c.Status = ContractStatus.Draft;
        RecalcTotals(c);

        var accessErr = ValidateAccessKeys(parties);
        if (accessErr != null) throw new InvalidOperationException(accessErr);

        var chErr = ValidatePartyChannels(parties, c.ChannelTypeContract, c.ChannelTypeOTP, requireEmail: false);
        if (chErr != null) throw new InvalidOperationException(chErr);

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
            if (string.IsNullOrWhiteSpace(p.UserToken)) p.UserToken = $"TK-{Guid.NewGuid():N}"[..14];
            p.UserSignStatus = "NONE";
            c.Parties.Add(p);
        }
        foreach (var el in c.Elements)
            el.ElementSignStatus = NormalizeElementStatus(el.ElementSignStatus);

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

        var chErr = ValidatePartyChannels(c.Parties, c.ChannelTypeContract, c.ChannelTypeOTP, requireEmail: false);
        if (chErr != null) throw new InvalidOperationException(chErr);
        var akErr = ValidateAccessKeys(c.Parties);
        if (akErr != null) throw new InvalidOperationException(akErr);

        c.Status = ContractStatus.Sent;
        c.SentAt = DateTime.Now;
        c.FlagSendUserAll = true;

        var ordered = OrderPartiesForSigning(c);
        bool firstPendingAssigned = false;
        foreach (var p in ordered)
        {
            if (string.IsNullOrWhiteSpace(p.UserToken)) p.UserToken = $"TK-{c.Id}-{p.Id}";
            if (!p.HasSigned)
            {
                p.ContractPartyStatus = "ONPROCESS";
                if (c.FlagCheckOrderSign)
                {
                    if (!firstPendingAssigned)
                    {
                        p.UserSignStatus = "PENDING";
                        firstPendingAssigned = true;
                    }
                    else
                    {
                        p.UserSignStatus = "NONE";
                    }
                }
                else
                {
                    p.UserSignStatus = "PENDING";
                }
            }
            if (c.FlagSysGenAccessKey && string.IsNullOrWhiteSpace(p.AccessKey))
                p.AccessKey = $"AK{Random.Shared.Next(100000, 999999)}";

            var channels = (c.ChannelTypeContract ?? "EMAIL").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            foreach (var ch in channels.Distinct(StringComparer.OrdinalIgnoreCase))
            {
                var info = ch.ToUpperInvariant() switch
                {
                    "SMS" => p.Phone ?? "",
                    "ZALO" => !string.IsNullOrWhiteSpace(p.ZaloUserID) ? p.ZaloUserID : (p.Phone ?? ""),
                    _ => p.Email ?? ""
                };
                if (!string.IsNullOrWhiteSpace(info))
                {
                    db.ContractSendHists.Add(new ContractSendHist
                    {
                        ContractId = c.Id,
                        ContractCode = c.Code,
                        PartyCode = p.PartyCode,
                        UserToken = p.UserToken,
                        UserName = p.Name,
                        DTimeSend = DateTime.Now,
                        ChannelType = ch.ToUpperInvariant(),
                        BulletinType = "CONTRACT",
                        InfoReceive = info,
                        PartyName = p.CustomerName ?? p.Name,
                        Remark = "Gửi ký hợp đồng"
                    });
                }
            }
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
        => await SignPartyInternalAsync(contractId, partyId, SignMethod.DigitalCertificate, null, "USBTOKEN", "DIGITAL", null, null, null, null, null);

    public string OtpGenerate(int partyId) => otp.Generate(partyId);

    public async Task<(bool ok, string msg)> SignOtpAsync(int contractId, int partyId, string code)
        => await SignPartyInternalAsync(contractId, partyId, SignMethod.Otp, code, "REMOTE", "ELECTRONIC", null, null, null, null, null);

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

    // ── Màn 1: Contract_Contract_Info_Detail (đã vá Biz LIVE guards) ─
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
        if (input.EffDateStart.HasValue && input.EffDateEnd.HasValue && input.EffDateEnd.Value < input.EffDateStart.Value)
            return (false, "Ngày hết hiệu lực phải sau hoặc bằng ngày hiệu lực.");

        // Biz LIVE QContract.cs:20046-20073: guard phụ lục + ContractRefNo phải CONFIRMED & cấm phụ lục lồng phụ lục
        var annexErr = await ValidateAnnexRefAsync(input.FlagContractAnnex, input.ContractRefNo, selfContractId: id);
        if (annexErr != null) return (false, annexErr);

        // Biz LIVE: luôn kiểm trùng Số HĐ không bỏ qua độ dài < 2
        var normNo = input.ContractNo.Trim();
        var lowerNo = normNo.ToLower();
        var dup = await db.Contracts.AnyAsync(x => x.Id != id && x.ContractNo != null && x.ContractNo.ToLower() == lowerNo);
        if (dup) return (false, $"Số hợp đồng '{normNo}' đã tồn tại.");

        // Biz LIVE QContract.cs:21558-21703: validate kênh gửi + AccessKey đối với các bên
        var normChContract = NormalizeChannels(input.ChannelTypeContract);
        var normChOtp = NormalizeChannels(input.ChannelTypeOTP);
        var chErr = ValidatePartyChannels(c.Parties, normChContract, normChOtp, requireEmail: true);
        if (chErr != null) return (false, chErr);
        var akErr = ValidateAccessKeys(c.Parties);
        if (akErr != null) return (false, akErr);

        if (input.ContractCodeOS != null) c.ContractCodeOS = input.ContractCodeOS.Trim();
        if (input.FlagIsOS.HasValue) c.FlagIsOS = input.FlagIsOS.Value;
        c.ContractNo = normNo;
        c.Title = input.Title.Trim();
        c.TypeId = input.TypeId;
        c.TContractCode = input.TContractCode?.Trim();
        c.TContracName = input.TContracName?.Trim();
        c.ContractRefNo = input.FlagContractAnnex ? input.ContractRefNo?.Trim() : input.ContractRefNo?.Trim();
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
        c.ChannelTypeContract = normChContract;
        c.ChannelTypeOTP = normChOtp;
        c.FlagContractAnnex = input.FlagContractAnnex;
        c.FlagCheckOrderSign = input.FlagCheckOrderSign;
        c.FlagSysGenAccessKey = input.FlagSysGenAccessKey;
        c.FlagCheckOTP = input.FlagCheckOTP;
        c.FlagCreatePartnerSignFirst = input.FlagCreatePartnerSignFirst;
        c.ContractFileName = input.ContractFileName?.Trim();
        c.ContractFilePath = input.ContractFilePath?.Trim();
        if (!string.IsNullOrWhiteSpace(input.ContractFileVersion))
            c.ContractFileVersion = input.ContractFileVersion.Trim();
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

    public async Task<(bool ok, string msg, int? newId)> CopyContractAsync(int id)
    {
        var src = await GetAsync(id);
        if (src == null) return (false, "Không tìm thấy hợp đồng để sao chép.", null);

        var copy = new Contract
        {
            Title = $"{src.Title} (Bản sao)",
            TypeId = src.TypeId,
            TContractCode = src.TContractCode,
            TContracName = src.TContracName,
            Body = src.Body,
            Value = src.Value,
            CurrencyCode = src.CurrencyCode,
            CurrencyName = src.CurrencyName,
            CurrencyRate = src.CurrencyRate,
            ContractDate = DateTime.Now.Date,
            EffDateStart = src.EffDateStart,
            EffDateEnd = src.EffDateEnd,
            Note = src.Note,
            ChannelTypeContract = src.ChannelTypeContract,
            ChannelTypeOTP = src.ChannelTypeOTP,
            FlagCheckOrderSign = src.FlagCheckOrderSign,
            FlagSysGenAccessKey = src.FlagSysGenAccessKey,
            FlagCheckOTP = src.FlagCheckOTP,
            FlagCreatePartnerSignFirst = src.FlagCreatePartnerSignFirst,
            SignType = src.SignType,
            SolutionCodeSignature = src.SolutionCodeSignature,
            NNTFullName = src.NNTFullName,
            ContactName = src.ContactName,
            UserNameCreate = src.UserNameCreate,
            PositionCreate = src.PositionCreate,
            PhoneNoCreate = src.PhoneNoCreate,
            EMailCreate = src.EMailCreate,
            CreatedBy = "copy"
        };

        foreach (var f in src.Files.Where(x => !string.Equals(x.RefDocType, "CONTRACTTERMINATED", StringComparison.OrdinalIgnoreCase)))
        {
            copy.Files.Add(new ContractFile
            {
                Idx = f.Idx,
                ContractFileName = f.ContractFileName,
                ContractFilePath = f.ContractFilePath,
                ContractFileDesc = f.ContractFileDesc,
                RefDocType = f.RefDocType,
                FlagPublic = f.FlagPublic,
                FlagActive = true
            });
        }
        int eIdx = 1;
        foreach (var el in src.Elements)
        {
            copy.Elements.Add(new ContractElement
            {
                ElementId = $"COPY-EL-{eIdx++}",
                PartyCode = el.PartyCode,
                ElementType = el.ElementType,
                ElementCode = el.ElementCode,
                ElementName = el.ElementName,
                ElementDes = el.ElementDes,
                PageIdx = el.PageIdx,
                ElementX = el.ElementX,
                ElementY = el.ElementY,
                ElementWidth = el.ElementWidth,
                ElementHeight = el.ElementHeight,
                ElementTypeValue = el.ElementTypeValue,
                ElementSignStatus = "PENDING"
            });
        }

        var parties = src.Parties.OrderBy(p => p.SignOrder).Select(p => new ContractParty
        {
            Name = p.Name,
            CustomerName = p.CustomerName,
            PartyCode = p.PartyCode,
            CustomerCodeSys = p.CustomerCodeSys,
            CustomerCode = p.CustomerCode,
            TaxCode = p.TaxCode,
            Email = p.Email,
            Phone = p.Phone,
            CustomerAddress = p.CustomerAddress,
            CustomerWebsite = p.CustomerWebsite,
            CustomerMobilePhone = p.CustomerMobilePhone,
            ZaloUserID = p.ZaloUserID,
            BankCode = p.BankCode,
            BankName = p.BankName,
            BankAccountNo = p.BankAccountNo,
            RepresentName = p.RepresentName,
            RepresentPosition = p.RepresentPosition,
            ValContract = p.ValContract,
            Description = p.Description,
            Remark = p.Remark,
            Role = p.Role,
            FlagOrgCreate = p.FlagOrgCreate
        }).ToList();

        var newId = await CreateAsync(copy, parties);
        return (true, $"Đã sao chép sang hợp đồng nháp mới (#{newId}).", newId);
    }

    public async Task<(bool ok, string msg)> DeleteContractAsync(int id)
    {
        var c = await GetAsync(id);
        if (c == null) return (false, "Không tìm thấy hợp đồng.");
        if (c.Status != ContractStatus.Draft && c.Status != ContractStatus.Cancelled)
            return (false, "Chỉ xóa được hợp đồng ở trạng thái Bản nháp (PENDING) hoặc Đã hủy (CANCELED).");
        db.Contracts.Remove(c);
        await db.SaveChangesAsync();
        return (true, $"Đã xóa hợp đồng {c.DisplayNo}.");
    }

    // ── Wave 4: Contract_Contract/Create, Update, Sign ───────────────
    public async Task<(bool ok, string msg, Contract? data)> CreateFullAsync(ContractUpsertFullInput input)
    {
        var valErr = await ValidateFullUpsertAsync(null, input);
        if (valErr != null) return (false, valErr, null);

        var count = await db.Contracts.CountAsync();
        var code = await NextUniqueCodeAsync(count + 1);
        var contractNo = string.IsNullOrWhiteSpace(input.ContractNo) ? code : input.ContractNo.Trim();
        var currencyCode = string.IsNullOrWhiteSpace(input.CurrencyCode) ? "VND" : input.CurrencyCode.Trim().ToUpperInvariant();
        var currencyRate = input.CurrencyRate <= 0 ? 1m : input.CurrencyRate;
        var contractType = input.TypeId.HasValue
            ? await db.ContractTypes.FirstOrDefaultAsync(t => t.Id == input.TypeId.Value)
            : null;

        var c = new Contract
        {
            NetworkID = "NET01",
            Code = code,
            ContractCodeOS = input.ContractCodeOS?.Trim(),
            FlagIsOS = input.FlagIsOS ?? !string.IsNullOrWhiteSpace(input.ContractCodeOS),
            ContractNo = contractNo,
            ContractRefNo = input.FlagContractAnnex ? input.ContractRefNo?.Trim() : input.ContractRefNo?.Trim(),
            TContractCode = input.TContractCode?.Trim(),
            TContracName = input.TContracName?.Trim(),
            Title = input.Title.Trim(),
            TypeId = input.TypeId,
            Body = string.IsNullOrWhiteSpace(input.Body) ? (contractType?.BodyTemplate ?? "") : input.Body,
            Value = input.Value,
            ValPaymented = input.ValPaymented,
            CurrencyCode = currencyCode,
            CurrencyName = string.IsNullOrWhiteSpace(input.CurrencyName) ? CurrencyLabel(currencyCode) : input.CurrencyName.Trim(),
            CurrencyRate = currencyRate,
            ContractDate = input.ContractDate ?? DateTime.Now.Date,
            EffDateStart = input.EffDateStart,
            EffDateEnd = input.EffDateEnd,
            Note = input.Note?.Length > 400 ? input.Note[..400] : input.Note,
            ContractFileName = string.IsNullOrWhiteSpace(input.ContractFileName) ? $"{contractNo}.pdf" : input.ContractFileName.Trim(),
            ContractFilePath = string.IsNullOrWhiteSpace(input.ContractFilePath) ? $"/Contract/PdfByCode/{code}" : input.ContractFilePath.Trim(),
            ContractFileVersion = "1.0",
            FlagContractAnnex = input.FlagContractAnnex,
            FlagOrgCreate = true,
            FlagCreatePartnerSignFirst = input.FlagCreatePartnerSignFirst,
            FlagCheckOrderSign = input.FlagCheckOrderSign,
            FlagSysGenAccessKey = input.FlagSysGenAccessKey,
            FlagCheckOTP = input.FlagCheckOTP,
            ChannelTypeContract = NormalizeChannels(input.ChannelTypeContract),
            ChannelTypeOTP = NormalizeChannels(input.ChannelTypeOTP),
            SignType = string.IsNullOrWhiteSpace(input.SignType) ? "USBTOKEN" : input.SignType.Trim().ToUpperInvariant(),
            SolutionCodeSignature = string.IsNullOrWhiteSpace(input.SolutionCodeSignature) ? "QCONTRACT-V10" : input.SolutionCodeSignature.Trim(),
            NNTFullName = input.NNTFullName?.Trim(),
            ContactName = input.ContactName?.Trim(),
            UserNameCreate = input.UserNameCreate?.Trim(),
            PositionCreate = input.PositionCreate?.Trim(),
            PhoneNoCreate = input.PhoneNoCreate?.Trim(),
            EMailCreate = input.EMailCreate?.Trim(),
            CreatedBy = string.IsNullOrWhiteSpace(input.CreatedBy) ? "web" : input.CreatedBy.Trim(),
            Status = ContractStatus.Draft
        };
        RecalcTotals(c);

        PopulateChildrenFromFullInput(c, input);
        c.FlagElement = c.Elements.Count > 0;

        await using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            db.Contracts.Add(c);
            await db.SaveChangesAsync();

            var mode = (input.ActionMode ?? "save").Trim().ToLowerInvariant();
            if (mode is "save_send" or "save_sign")
            {
                await SendAsync(c.Id);
                if (mode == "save_sign")
                {
                    var signerParty = c.Parties.FirstOrDefault(p => p.FlagOrgCreate) ?? c.Parties.FirstOrDefault();
                    if (signerParty != null)
                    {
                        var (signOk, signMsg) = await SignPartyInternalAsync(
                            c.Id, signerParty.Id, SignMethod.DigitalCertificate, input.OtpCode,
                            c.SignType, "DIGITAL", input.SigningReason ?? "Ký & gửi khi tạo mới", input.SerialNumberCA, null, null, null);
                        if (!signOk)
                        {
                            await tx.RollbackAsync();
                            db.ChangeTracker.Clear();
                            return (false, signMsg, null);
                        }
                    }
                }
            }

            await tx.CommitAsync();
            var saved = await GetAsync(c.Id);
            var actionText = mode switch
            {
                "save_sign" => "Đã tạo, ký số và gửi hợp đồng",
                "save_send" => "Đã tạo và gửi hợp đồng",
                _ => "Đã lưu nháp hợp đồng"
            };
            return (true, $"{actionText} {saved!.DisplayNo}.", saved);
        }
        catch (Exception ex)
        {
            await tx.RollbackAsync();
            db.ChangeTracker.Clear();
            return (false, ex.Message, null);
        }
    }

    public async Task<(bool ok, string msg, Contract? data)> UpdateFullAsync(int id, ContractUpsertFullInput input)
    {
        var c = await GetAsync(id);
        if (c == null) return (false, "Không tìm thấy hợp đồng.", null);
        if (c.Status != ContractStatus.Draft)
            return (false, "Chỉ được chỉnh sửa hợp đồng ở trạng thái Bản nháp (PENDING).", null);

        var valErr = await ValidateFullUpsertAsync(c, input);
        if (valErr != null) return (false, valErr, null);

        var normNo = string.IsNullOrWhiteSpace(input.ContractNo) ? c.ContractNo : input.ContractNo.Trim();
        var currencyCode = string.IsNullOrWhiteSpace(input.CurrencyCode) ? c.CurrencyCode : input.CurrencyCode.Trim().ToUpperInvariant();
        var currencyRate = input.CurrencyRate <= 0 ? 1m : input.CurrencyRate;

        await using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            c.ContractNo = normNo;
            if (input.ContractRefNo != null) c.ContractRefNo = input.ContractRefNo.Trim();
            if (input.TContractCode != null) c.TContractCode = input.TContractCode.Trim();
            if (input.TContracName != null) c.TContracName = input.TContracName.Trim();
            if (input.ContractCodeOS != null) c.ContractCodeOS = input.ContractCodeOS.Trim();
            if (input.FlagIsOS.HasValue) c.FlagIsOS = input.FlagIsOS.Value;
            c.Title = input.Title.Trim();
            c.TypeId = input.TypeId;
            if (input.Body != null) c.Body = input.Body;
            c.Value = input.Value;
            c.ValPaymented = input.ValPaymented;
            c.CurrencyCode = currencyCode;
            c.CurrencyName = string.IsNullOrWhiteSpace(input.CurrencyName) ? CurrencyLabel(currencyCode) : input.CurrencyName.Trim();
            c.CurrencyRate = currencyRate;
            RecalcTotals(c);

            c.ContractDate = input.ContractDate ?? c.ContractDate;
            if (input.EffDateStart.HasValue) c.EffDateStart = input.EffDateStart;
            if (input.EffDateEnd.HasValue) c.EffDateEnd = input.EffDateEnd;
            if (input.Note != null) c.Note = input.Note.Length > 400 ? input.Note[..400] : input.Note;
            if (!string.IsNullOrWhiteSpace(input.ContractFileName)) c.ContractFileName = input.ContractFileName.Trim();
            if (!string.IsNullOrWhiteSpace(input.ContractFilePath)) c.ContractFilePath = input.ContractFilePath.Trim();
            c.FlagContractAnnex = input.FlagContractAnnex;
            c.FlagCheckOrderSign = input.FlagCheckOrderSign;
            c.FlagSysGenAccessKey = input.FlagSysGenAccessKey;
            c.FlagCreatePartnerSignFirst = input.FlagCreatePartnerSignFirst;
            c.FlagCheckOTP = input.FlagCheckOTP;
            c.ChannelTypeContract = NormalizeChannels(input.ChannelTypeContract);
            c.ChannelTypeOTP = NormalizeChannels(input.ChannelTypeOTP);
            c.SignType = string.IsNullOrWhiteSpace(input.SignType) ? c.SignType : input.SignType.Trim().ToUpperInvariant();
            if (!string.IsNullOrWhiteSpace(input.SolutionCodeSignature)) c.SolutionCodeSignature = input.SolutionCodeSignature.Trim();
            if (input.NNTFullName != null) c.NNTFullName = input.NNTFullName.Trim();
            if (input.ContactName != null) c.ContactName = input.ContactName.Trim();
            if (input.UserNameCreate != null) c.UserNameCreate = input.UserNameCreate.Trim();
            if (input.PositionCreate != null) c.PositionCreate = input.PositionCreate.Trim();
            if (input.PhoneNoCreate != null) c.PhoneNoCreate = input.PhoneNoCreate.Trim();
            if (input.EMailCreate != null) c.EMailCreate = input.EMailCreate.Trim();

            db.Parties.RemoveRange(c.Parties);
            db.ContractFiles.RemoveRange(c.Files);
            db.ContractElements.RemoveRange(c.Elements);
            c.Parties.Clear();
            c.Files.Clear();
            c.Elements.Clear();

            PopulateChildrenFromFullInput(c, input);
            c.FlagElement = c.Elements.Count > 0;
            await db.SaveChangesAsync();

            var mode = (input.ActionMode ?? "save").Trim().ToLowerInvariant();
            if (mode is "save_send" or "save_sign")
            {
                await SendAsync(c.Id);
                if (mode == "save_sign")
                {
                    var signerParty = c.Parties.FirstOrDefault(p => p.FlagOrgCreate) ?? c.Parties.FirstOrDefault();
                    if (signerParty != null)
                    {
                        var (signOk, signMsg) = await SignPartyInternalAsync(
                            c.Id, signerParty.Id, SignMethod.DigitalCertificate, input.OtpCode,
                            c.SignType, "DIGITAL", input.SigningReason ?? "Ký & gửi sau khi chỉnh sửa", input.SerialNumberCA, null, null, null);
                        if (!signOk)
                        {
                            await tx.RollbackAsync();
                            db.ChangeTracker.Clear();
                            return (false, signMsg, null);
                        }
                    }
                }
            }

            await tx.CommitAsync();
            var saved = await GetAsync(c.Id);
            return (true, $"Đã cập nhật hợp đồng {saved!.DisplayNo}.", saved);
        }
        catch (Exception ex)
        {
            await tx.RollbackAsync();
            db.ChangeTracker.Clear();
            return (false, ex.Message, null);
        }
    }

    public async Task<SigningViewState?> GetSigningViewStateAsync(int id, int? partyId = null)
    {
        var c = await GetAsync(id);
        if (c == null) return null;

        var ordered = OrderPartiesForSigning(c);
        var target = partyId.HasValue
            ? c.Parties.FirstOrDefault(p => p.Id == partyId.Value)
            : (ordered.FirstOrDefault(p => !p.HasSigned) ?? ordered.FirstOrDefault());

        var confirmedElements = c.Elements
            .Where(e => IsElementConfirmed(e.ElementSignStatus) && SigningElementTypes.Contains(e.ElementType))
            .OrderBy(e => e.PageIdx).ThenBy(e => e.Id)
            .ToList();

        var posListSigning = target == null
            ? []
            : c.Elements
                .Where(e => SigningElementTypes.Contains(e.ElementType)
                    && !IsElementConfirmed(e.ElementSignStatus)
                    && (e.PartyId == target.Id || string.Equals(e.PartyCode, target.PartyCode, StringComparison.OrdinalIgnoreCase)))
                .OrderBy(e => e.PageIdx).ThenBy(e => e.Id)
                .ToList();

        string status;
        string? waitReason = null;
        if (c.Status == ContractStatus.Cancelled) status = "Canceled";
        else if (c.Status == ContractStatus.Completed || c.EffStatus == EffStatus.Finished) status = "Finished";
        else if (target == null || target.HasSigned) status = "Signed";
        else
        {
            status = "Pending";
            if (c.FlagCreatePartnerSignFirst && target.FlagOrgCreate)
            {
                var partner = c.Parties.FirstOrDefault(x => !x.FlagOrgCreate && !x.HasSigned);
                if (partner != null)
                {
                    status = "Waiting";
                    waitReason = $"Hợp đồng yêu cầu đối tác '{partner.Name}' ký trước đơn vị tạo.";
                }
            }
            if (status == "Pending" && c.FlagCheckOrderSign)
            {
                var idx = ordered.FindIndex(x => x.Id == target.Id);
                var prev = ordered.Take(idx).FirstOrDefault(x => !x.HasSigned);
                if (prev != null)
                {
                    status = "Waiting";
                    waitReason = $"Hợp đồng quy định thứ tự ký: '{prev.Name}' phải ký trước.";
                }
            }
        }

        return new SigningViewState(c, target, status, waitReason, posListSigning, confirmedElements);
    }

    private async Task<string?> ValidateFullUpsertAsync(Contract? existing, ContractUpsertFullInput input)
    {
        if (string.IsNullOrWhiteSpace(input.Title))
            return "Tên hợp đồng (ContractName) không được trống.";
        if (input.TypeId.HasValue && !await db.ContractTypes.AnyAsync(t => t.Id == input.TypeId.Value))
            return "Loại hợp đồng (ContractType) không hợp lệ.";
        if (string.IsNullOrWhiteSpace(input.ChannelTypeContract))
            return "Kênh gửi HĐ/TL không được trống.";
        if (string.IsNullOrWhiteSpace(input.ChannelTypeOTP))
            return "Kênh gửi OTP không được trống.";
        var effStart = input.EffDateStart ?? existing?.EffDateStart;
        var effEnd = input.EffDateEnd ?? existing?.EffDateEnd;
        if (effStart.HasValue && effEnd.HasValue && effEnd.Value < effStart.Value)
            return "Ngày hết hiệu lực phải sau hoặc bằng ngày hiệu lực.";

        if (!string.IsNullOrWhiteSpace(input.ContractNo))
        {
            var normNo = input.ContractNo.Trim().ToLower();
            var existingId = existing?.Id ?? 0;
            var dup = await db.Contracts.AnyAsync(x =>
                (existingId == 0 || x.Id != existingId) &&
                x.ContractNo != null && x.ContractNo.ToLower() == normNo);
            if (dup)
                return $"Số hợp đồng '{input.ContractNo.Trim()}' đã tồn tại trong hệ thống.";
        }

        var effectiveRefNo = input.ContractRefNo ?? existing?.ContractRefNo;
        var annexErr = await ValidateAnnexRefAsync(input.FlagContractAnnex, effectiveRefNo, existing?.Id);
        if (annexErr != null) return annexErr;

        var validParties = (input.Parties ?? []).Where(p => !string.IsNullOrWhiteSpace(p.Name) || !string.IsNullOrWhiteSpace(p.CustomerName)).ToList();
        if (validParties.Count == 0)
            return "Cần ít nhất 1 bên tham gia hợp đồng.";

        var tempParties = validParties.Select((p, idx) => new ContractParty
        {
            Name = string.IsNullOrWhiteSpace(p.Name) ? p.CustomerName!.Trim() : p.Name.Trim(),
            CustomerName = string.IsNullOrWhiteSpace(p.CustomerName) ? p.Name.Trim() : p.CustomerName.Trim(),
            Email = p.Email,
            Phone = p.Phone,
            ZaloUserID = p.ZaloUserID,
            AccessKey = p.AccessKey,
            Role = p.Role,
            SignOrder = idx + 1
        }).ToList();

        var akErr = ValidateAccessKeys(tempParties);
        if (akErr != null) return akErr;
        var chErr = ValidatePartyChannels(tempParties, input.ChannelTypeContract, input.ChannelTypeOTP, requireEmail: false);
        if (chErr != null) return chErr;

        if (input.Elements is { Count: > 0 })
        {
            for (int i = 0; i < input.Elements.Count; i++)
            {
                var el = input.Elements[i];
                var et = (el.ElementType ?? "").Trim().ToUpperInvariant();
                if (!AllElementTypes.Contains(et))
                    return $"Ô #{i + 1}: Loại ô '{el.ElementType}' không hợp lệ.";
                if (!SigningElementTypes.Contains(et) &&
                    (string.IsNullOrWhiteSpace(el.ElementCode) || string.IsNullOrWhiteSpace(el.ElementName)))
                    return $"Ô tham số #{i + 1} ({et}): Bắt buộc nhập Mã tham số và Tên hiển thị.";
            }
        }
        return null;
    }

    private static void PopulateChildrenFromFullInput(Contract c, ContractUpsertFullInput input)
    {
        var validParties = (input.Parties ?? []).Where(p => !string.IsNullOrWhiteSpace(p.Name) || !string.IsNullOrWhiteSpace(p.CustomerName)).ToList();
        int order = 1;
        foreach (var p in validParties)
        {
            var dispName = string.IsNullOrWhiteSpace(p.Name) ? p.CustomerName!.Trim() : p.Name.Trim();
            var custName = string.IsNullOrWhiteSpace(p.CustomerName) ? dispName : p.CustomerName.Trim();
            bool isOrgCreate = p.FlagOrgCreate || p.Role == PartyRole.PartyA;
            var partyCode = string.IsNullOrWhiteSpace(p.PartyCode)
                ? (p.Role == PartyRole.PartyA ? "PARTY_A" : p.Role == PartyRole.Witness ? $"WITNESS_{order}" : $"PARTY_B{Math.Max(1, order - 1)}")
                : p.PartyCode.Trim();
            var valContract = p.ValContract ?? c.Value;
            c.Parties.Add(new ContractParty
            {
                Name = dispName,
                CustomerName = custName,
                PartyCode = partyCode,
                CustomerCodeSys = string.IsNullOrWhiteSpace(p.CustomerCodeSys) ? (isOrgCreate ? "OWN" : p.CustomerCode?.Trim()) : p.CustomerCodeSys.Trim(),
                CustomerCode = p.CustomerCode?.Trim(),
                TaxCode = p.TaxCode?.Trim(),
                CustomerAddress = p.CustomerAddress?.Trim(),
                CustomerWebsite = p.CustomerWebsite?.Trim(),
                Email = p.Email?.Trim(),
                Phone = p.Phone?.Trim(),
                CustomerMobilePhone = p.Phone?.Trim(),
                ZaloUserID = p.ZaloUserID?.Trim(),
                RepresentName = string.IsNullOrWhiteSpace(p.RepresentName) ? dispName : p.RepresentName.Trim(),
                RepresentPosition = p.RepresentPosition?.Trim(),
                BankCode = p.BankCode?.Trim(),
                BankName = p.BankName?.Trim(),
                BankAccountNo = p.BankAccountNo?.Trim(),
                AccessKey = p.AccessKey?.Trim(),
                ValContract = valContract,
                ValPaymented = p.ValPaymented,
                ValExchange = Math.Round(valContract * c.CurrencyRate, 2),
                ValRemain = valContract - p.ValPaymented,
                Description = p.Description?.Trim(),
                Remark = p.Remark?.Trim(),
                Role = p.Role,
                SignOrder = order++,
                FlagOrgCreate = isOrgCreate,
                ContractPartyStatus = "PENDING",
                UserToken = $"TK-{Guid.NewGuid():N}"[..14],
                UserSignStatus = "NONE"
            });
        }

        if (input.Files is { Count: > 0 })
        {
            int fIdx = 1;
            foreach (var f in input.Files.Where(x => !string.IsNullOrWhiteSpace(x.ContractFileName)))
            {
                c.Files.Add(new ContractFile
                {
                    Idx = fIdx++,
                    ContractFileName = f.ContractFileName.Trim(),
                    ContractFilePath = string.IsNullOrWhiteSpace(f.ContractFilePath) ? $"/docs/{f.ContractFileName.Trim()}" : f.ContractFilePath.Trim(),
                    ContractFileDesc = f.ContractFileDesc?.Trim(),
                    RefDocType = "REF",
                    FlagPublic = f.FlagPublic,
                    FlagActive = true
                });
            }
        }

        if (input.Elements is { Count: > 0 })
        {
            int eIdx = 1;
            foreach (var el in input.Elements)
            {
                var et = (el.ElementType ?? "DIGITAL").Trim().ToUpperInvariant();
                c.Elements.Add(new ContractElement
                {
                    ElementId = $"{c.Code}-EL-{eIdx++}",
                    PartyCode = string.IsNullOrWhiteSpace(el.PartyCode) ? "PARTY_A" : el.PartyCode.Trim(),
                    ElementType = et,
                    ElementCode = el.ElementCode?.Trim(),
                    ElementName = string.IsNullOrWhiteSpace(el.ElementName) ? Ui.ElementTypeLabel(et) : el.ElementName.Trim(),
                    ElementTypeValue = el.ElementTypeValue?.Trim(),
                    PageIdx = el.PageIdx <= 0 ? 1 : el.PageIdx,
                    ElementX = el.ElementX,
                    ElementY = el.ElementY,
                    ElementWidth = el.ElementWidth <= 0 ? 180 : el.ElementWidth,
                    ElementHeight = el.ElementHeight <= 0 ? 60 : el.ElementHeight,
                    ElementSignStatus = "PENDING"
                });
            }
        }
    }

    // ── Màn 3: CreateMulti (đã vá Biz LIVE guards + Transaction) ─────
    public async Task<CreateMultiResult> CreateMultiAsync(CreateMultiInput input)
    {
        var batchGuid = string.IsNullOrWhiteSpace(input.BatchGuid) ? Guid.NewGuid().ToString("N") : input.BatchGuid.Trim();

        // Biz LIVE QContract.cs:28182-28288: bắt buộc TContractCode & TypeId hợp lệ
        if (string.IsNullOrWhiteSpace(input.TContractCode))
            return new(false, "Mã mẫu hợp đồng (TContractCode) không được trống.", batchGuid, [], []);
        if (!input.TypeId.HasValue || !await db.ContractTypes.AnyAsync(t => t.Id == input.TypeId.Value))
            return new(false, "Loại hợp đồng (ContractType) bắt buộc chọn hợp lệ.", batchGuid, [], []);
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

        // Biz LIVE QContract.cs:28145-28179: phụ lục phải trỏ tới HĐ gốc CONFIRMED & không phải phụ lục
        var annexErr = await ValidateAnnexRefAsync(input.FlagContractAnnex, input.ContractRefNo, selfContractId: null);
        if (annexErr != null)
            return new(false, annexErr, batchGuid, [], []);

        // Biz LIVE QContract.cs:29207-29265: kiểm tra Elements (đủ 8 loại, ô tham số bắt buộc ElementCode + ElementName)
        if (input.Elements is { Count: > 0 })
        {
            for (int e = 0; e < input.Elements.Count; e++)
            {
                var el = input.Elements[e];
                var et = (el.ElementType ?? "").Trim().ToUpperInvariant();
                if (!AllElementTypes.Contains(et))
                    return new(false, $"Ô #{e + 1}: Loại ô '{el.ElementType}' không hợp lệ.", batchGuid, [], []);
                if (!SigningElementTypes.Contains(et) &&
                    (string.IsNullOrWhiteSpace(el.ElementCode) || string.IsNullOrWhiteSpace(el.ElementName)))
                    return new(false, $"Ô tham số #{e + 1} ({et}): Bắt buộc nhập Mã tham số (ElementCode) và Tên hiển thị (ElementName).", batchGuid, [], []);
            }
        }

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

        var channelContract = NormalizeChannels(input.ChannelTypeContract);
        var channelOtp = NormalizeChannels(input.ChannelTypeOTP);
        bool needSms = HasChannel(channelContract, "SMS") || HasChannel(channelOtp, "SMS");
        bool needZalo = HasChannel(channelContract, "ZALO") || HasChannel(channelOtp, "ZALO");

        if (string.IsNullOrWhiteSpace(input.PartyAEmail) || !EmailRegex.IsMatch(input.PartyAEmail.Trim()))
            return new(false, "Bên A: Email không hợp lệ.", batchGuid, [], []);
        if (needSms && string.IsNullOrWhiteSpace(input.PartyAPhone))
            return new(false, "Kênh SMS yêu cầu SĐT Bên A không được trống.", batchGuid, [], []);
        if (needZalo && string.IsNullOrWhiteSpace(input.PartyAZaloUserID) && string.IsNullOrWhiteSpace(input.PartyAPhone))
            return new(false, "Kênh ZALO yêu cầu ZaloUserID hoặc SĐT Bên A không được trống.", batchGuid, [], []);

        // Validate từng dòng đối tác theo CreateMulti.cshtml:1387-1434 + Biz LIVE QContract.cs:21558-21703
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
            if (needSms && string.IsNullOrWhiteSpace(r.Phone))
                return new(false, $"Dòng {i + 1} ({r.CustomerName}): Kênh SMS yêu cầu SĐT không được trống.", batchGuid, [], []);
            if (needZalo && string.IsNullOrWhiteSpace(r.ZaloUserID) && string.IsNullOrWhiteSpace(r.Phone))
                return new(false, $"Dòng {i + 1} ({r.CustomerName}): Kênh ZALO yêu cầu ZaloUserID hoặc SĐT không được trống.", batchGuid, [], []);
            if (!string.IsNullOrWhiteSpace(r.AccessKey) && (r.AccessKey.Trim().Length < 6 || r.AccessKey.Trim().Length > 50))
                return new(false, $"Dòng {i + 1} ({r.CustomerName}): Mã truy cập (AccessKey) phải từ 6 đến 50 ký tự.", batchGuid, [], []);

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
        var signType = string.IsNullOrWhiteSpace(input.SignType) ? "USBTOKEN" : input.SignType.Trim().ToUpperInvariant();
        var actionMode = (input.ActionMode ?? "save").Trim().ToLowerInvariant();
        var contractType = await db.ContractTypes.FirstOrDefaultAsync(t => t.Id == input.TypeId!.Value);
        var createdIds = new List<int>();
        var createdNos = new List<string>();

        await using var tx = await db.Database.BeginTransactionAsync();
        try
        {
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
                    FlagCheckOTP = input.FlagCheckOTP,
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
                    ZaloUserID = input.PartyAZaloUserID?.Trim(),
                    Role = PartyRole.PartyA,
                    SignOrder = 1,
                    FlagOrgCreate = true,
                    ValContract = valContract,
                    ValExchange = c.ValExchange,
                    ValRemain = valContract,
                    ContractPartyStatus = "PENDING",
                    UserSignStatus = "NONE"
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
                    ZaloUserID = r.ZaloUserID?.Trim(),
                    AccessKey = r.AccessKey?.Trim(),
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
                    UserSignStatus = "NONE"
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
                        RefDocType = "CONTRACTCREATED",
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
                            ElementSignStatus = "PENDING"
                        });
                    }
                }
                else
                {
                    c.Elements.Add(new ContractElement
                    {
                        ElementId = $"{code}-EL-1", PartyCode = "PARTY_A", ElementType = "DIGITAL",
                        ElementCode = "SIGN_A", ElementName = $"Chữ ký số — {partyA.CustomerName}", PageIdx = 1, ElementX = 60, ElementY = 640, ElementSignStatus = "PENDING"
                    });
                    c.Elements.Add(new ContractElement
                    {
                        ElementId = $"{code}-EL-2", PartyCode = partyB.PartyCode, ElementType = "DIGITAL",
                        ElementCode = "SIGN_B", ElementName = $"Chữ ký số — {partyB.CustomerName}", PageIdx = 1, ElementX = 320, ElementY = 640, ElementSignStatus = "PENDING"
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
                        {
                            var (sOk, sMsg) = await SignPartyInternalAsync(id, pA.Id, SignMethod.DigitalCertificate, null, signType, "DIGITAL", "Ký & gửi tạo lô", null, batchGuid, null, null);
                            if (!sOk)
                            {
                                await tx.RollbackAsync();
                                return new(false, $"Tạo lô bị hủy do lỗi ký hợp đồng '{contractNo}': {sMsg}", batchGuid, [], []);
                            }
                        }
                    }
                }
            }

            await tx.CommitAsync();
        }
        catch (Exception ex)
        {
            await tx.RollbackAsync();
            return new(false, $"Lỗi tạo lô hợp đồng (đã rollback): {ex.Message}", batchGuid, [], []);
        }

        var modeText = actionMode switch
        {
            "save_send" => "tạo & gửi ký",
            "save_sign" => "tạo, ký Bên A & gửi ký",
            _ => "tạo nháp"
        };
        return new(true, $"Đã {modeText} thành công {createdIds.Count} hợp đồng (lô {batchGuid[..Math.Min(8, batchGuid.Length)]}).", batchGuid, createdIds, createdNos);
    }

    // ── Màn 2: SignMulti (BỎ BYPASS OTP + BỌC TRANSACTION) ───────────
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

            if (c.Status == ContractStatus.Draft && !input.SendAfterSign)
            {
                failedCount++;
                items.Add(new(c.Id, c.Code, c.ContractNo, false, false, "Hợp đồng đang ở Bản nháp — cần bật 'Ký và gửi' để gửi trước khi ký."));
                continue;
            }

            // Bọc Transaction cho từng HĐ: nếu gửi xong mà ký lỗi → rollback để không bị kẹt ở Sent!
            await using var tx = await db.Database.BeginTransactionAsync();
            try
            {
                bool sentNow = false;
                if (c.Status == ContractStatus.Draft)
                {
                    await SendAsync(c.Id);
                    sentNow = true;
                    c = await GetAsync(id);
                }

                var pendingParties = OrderPartiesForSigning(c!).Where(p => !p.HasSigned).ToList();
                if (pendingParties.Count == 0)
                {
                    await tx.RollbackAsync();
                    failedCount++;
                    items.Add(new(c!.Id, c.Code, c.ContractNo, false, false, "Không còn bên nào chờ ký."));
                    continue;
                }

                var targets = input.SignAllParties ? pendingParties : [pendingParties[0]];
                bool allOk = true;
                string lastMsg = "";
                foreach (var p in targets)
                {
                    // TUYỆT ĐỐI KHÔNG tự otp.Generate(p.Id)! Chỉ dùng OTP do caller cung cấp.
                    string? suppliedOtp = null;
                    if (input.PartyOtpCodes != null && input.PartyOtpCodes.TryGetValue(p.Id, out var partyOtp))
                        suppliedOtp = partyOtp;
                    else
                        suppliedOtp = input.OtpCode;

                    var (ok, msg) = await SignPartyInternalAsync(
                        c!.Id, p.Id, input.Method, suppliedOtp,
                        input.SignType, input.ElementType, input.SigningReason, input.SerialNumberCA, batchGuid, null, null);
                    lastMsg = msg;
                    if (!ok) { allOk = false; break; }
                }

                if (allOk)
                {
                    await tx.CommitAsync();
                    if (sentNow) sentCount++;
                    signedCount++;
                    items.Add(new(c!.Id, c.Code, c.ContractNo, true, sentNow, lastMsg));
                }
                else
                {
                    await tx.RollbackAsync();
                    // Reload tracked entity để tránh stale state sau rollback
                    db.ChangeTracker.Clear();
                    failedCount++;
                    items.Add(new(c!.Id, c.Code, c.ContractNo, false, false, lastMsg));
                }
            }
            catch (Exception ex)
            {
                await tx.RollbackAsync();
                db.ChangeTracker.Clear();
                failedCount++;
                items.Add(new(c.Id, c.Code, c.ContractNo, false, false, ex.InnerException?.Message ?? ex.Message));
            }
        }

        return new(batchGuid, ids.Count, signedCount, failedCount, sentCount, items);
    }

    // ── Màn 4: Contract_Contract_Info_Sign ───────────────────────────
    public async Task<(bool ok, string msg)> SignInfoAsync(int contractId, SignInfoInput input)
    {
        var c = await GetAsync(contractId);
        if (c == null) return (false, "Không tìm thấy hợp đồng.");

        await using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            if (c.Status == ContractStatus.Draft)
            {
                if (!input.SendAfterSign)
                    return (false, "Hợp đồng đang ở Bản nháp. Bật 'Ký và gửi' hoặc gửi ký trước khi ký.");
                await SendAsync(contractId);
                c = await GetAsync(contractId);
            }

            var party = input.PartyId.HasValue
                ? c!.Parties.FirstOrDefault(p => p.Id == input.PartyId.Value)
                : OrderPartiesForSigning(c!).FirstOrDefault(p => !p.HasSigned);

            if (party == null)
            {
                await tx.RollbackAsync();
                db.ChangeTracker.Clear();
                return (false, "Không còn bên nào chờ ký trên hợp đồng này.");
            }

            if (!input.SignAllPositions && (input.ElementIds == null || input.ElementIds.Count == 0))
            {
                await tx.RollbackAsync();
                db.ChangeTracker.Clear();
                return (false, "Vui lòng chọn ít nhất 1 vị trí ô ký khi tắt chế độ ký tất cả vị trí.");
            }

            var (ok, msg) = await SignPartyInternalAsync(
                contractId, party.Id, input.Method, input.OtpCode,
                input.SignType, input.ElementType, input.SigningReason, input.SerialNumberCA, null,
                input.SignAllPositions ? null : input.ElementIds,
                input.ExpectedFileVersion);

            if (ok) await tx.CommitAsync();
            else { await tx.RollbackAsync(); db.ChangeTracker.Clear(); }
            return (ok, msg);
        }
        catch (Exception ex)
        {
            await tx.RollbackAsync();
            db.ChangeTracker.Clear();
            return (false, ex.Message);
        }
    }

    // ═══════════════════════════════════════════════════════════════════
    // WAVE 2 — CONTRACT MODAL OPERATIONS (port 1:1 Modal.cshtml)
    // ═══════════════════════════════════════════════════════════════════

    public async Task<(bool exists, Contract? conflict)> CheckContractNoExistsAsync(string contractNo, string? excludeCode)
    {
        var clean = (contractNo ?? "").Trim();
        if (string.IsNullOrWhiteSpace(clean)) return (false, null);
        var lower = clean.ToLower();
        var ex = (excludeCode ?? "").Trim();
        var match = await db.Contracts
            .FirstOrDefaultAsync(x => x.ContractNo != null && x.ContractNo.ToLower() == lower && (ex == "" || x.Code != ex));
        return (match != null, match);
    }

    public async Task<List<Contract>> SearchContractRefNoAsync(string? contractNo, string? contractName, string? contractCode)
    {
        var q = db.Contracts.Include(c => c.Type).Include(c => c.Parties)
            .Where(c => c.Status == ContractStatus.Completed && !c.FlagContractAnnex && (c.ContractRefNo == null || c.ContractRefNo == ""))
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(contractNo))
        {
            var pat = $"%{contractNo.Trim()}%";
            q = q.Where(c => c.ContractNo != null && EF.Functions.Like(c.ContractNo, pat));
        }
        if (!string.IsNullOrWhiteSpace(contractName))
        {
            var pat = $"%{contractName.Trim()}%";
            q = q.Where(c => EF.Functions.Like(c.Title, pat));
        }
        if (!string.IsNullOrWhiteSpace(contractCode))
        {
            var pat = $"%{contractCode.Trim()}%";
            q = q.Where(c => EF.Functions.Like(c.Code, pat));
        }
        return await q.OrderByDescending(c => c.CreatedAt).Take(50).ToListAsync();
    }

    public async Task<ContractModalDataVm> GetModalDataAsync(int? contractId)
    {
        var allContracts = await db.Contracts.Include(c => c.Type).Include(c => c.Parties).OrderByDescending(c => c.CreatedAt).ToListAsync();
        Contract? current = contractId.HasValue
            ? await GetAsync(contractId.Value)
            : (allContracts.Count > 0 ? await GetAsync(allContracts[0].Id) : null);

        var attrs = await db.ContractAttributes.Where(x => x.FlagActive).OrderBy(x => x.AttributeName).ToListAsync();
        var reasons = await db.FinishedContractReasons.Where(x => x.FlagActive).OrderBy(x => x.ContractFinishReasonCode).ToListAsync();
        var types = await db.ContractTypes.OrderBy(x => x.Name).ToListAsync();
        var checkers = current == null ? [] : await db.ContractCheckers.Where(x => x.ContractId == current.Id).OrderBy(x => x.Idx).ToListAsync();
        var users = current == null ? [] : await db.ContractUserAccesses.Where(x => x.ContractId == current.Id).OrderBy(x => x.UserName).ToListAsync();
        var hists = current == null ? [] : await db.ContractSendHists.Where(x => x.ContractId == current.Id).OrderByDescending(x => x.DTimeSend).ToListAsync();
        var refs = await SearchContractRefNoAsync(null, null, null);
        var customers = await SearchCustomersAsync(null);

        return new(current, allContracts, attrs, reasons, types, checkers, users, hists, refs, customers);
    }

    public async Task<(bool ok, string msg, List<ContractUserAccess> users)> SaveUserInContractAsync(int contractId, List<UserInContractInput> users)
    {
        var c = await db.Contracts.FirstOrDefaultAsync(x => x.Id == contractId);
        if (c == null) return (false, "Không tìm thấy hợp đồng.", []);

        var list = users ?? [];
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var u in list)
        {
            if (string.IsNullOrWhiteSpace(u.UserCode) || string.IsNullOrWhiteSpace(u.UserName))
                return (false, "Mã người dùng (UserCode) và Họ tên (UserName) không được trống.", []);
            if (!seen.Add(u.UserCode.Trim()))
                return (false, $"Người dùng \"{u.UserName.Trim()}\" đã tồn tại trên lưới!", []);
        }

        var existing = await db.ContractUserAccesses.Where(x => x.ContractId == contractId).ToListAsync();
        db.ContractUserAccesses.RemoveRange(existing);

        var created = list.Select(u => new ContractUserAccess
        {
            ContractId = c.Id,
            ContractCode = c.Code,
            UserCode = u.UserCode.Trim(),
            UserName = u.UserName.Trim(),
            EMail = u.EMail?.Trim(),
            CreatedAt = DateTime.Now
        }).ToList();

        db.ContractUserAccesses.AddRange(created);
        await db.SaveChangesAsync();
        return (true, $"Đã cập nhật phân quyền cho {created.Count} người dùng trên HĐ {c.DisplayNo}.", created);
    }

    public async Task<(bool ok, string msg, ContractChecker? checker)> AddOrUpdateCheckerAsync(int contractId, CheckerInput input)
    {
        var c = await db.Contracts.FirstOrDefaultAsync(x => x.Id == contractId);
        if (c == null) return (false, "Không tìm thấy hợp đồng.", null);
        if (string.IsNullOrWhiteSpace(input.UserCode) || string.IsNullOrWhiteSpace(input.UserName))
            return (false, "Cần chọn người kiểm tra / ký hợp đồng (UserCode & UserName).", null);

        var isChecker = !string.Equals(input.Role, "confirmer", StringComparison.OrdinalIgnoreCase);

        if (input.Id.HasValue && input.Id.Value > 0)
        {
            var existing = await db.ContractCheckers.FirstOrDefaultAsync(x => x.Id == input.Id.Value && x.ContractId == contractId);
            if (existing == null) return (false, "Không tìm thấy bước kiểm tra.", null);
            existing.UserCode = input.UserCode.Trim();
            existing.UserName = input.UserName.Trim();
            existing.Email = input.Email?.Trim();
            existing.Position = input.Position?.Trim();
            existing.FlagChecker = isChecker;
            existing.FlagSeq = input.FlagSeq;
            existing.Remark = input.Remark?.Trim();
            await db.SaveChangesAsync();
            return (true, "Đã cập nhật bước kiểm tra.", existing);
        }

        var nextIdx = (await db.ContractCheckers.Where(x => x.ContractId == contractId).Select(x => (int?)x.Idx).MaxAsync() ?? 0) + 1;
        var entity = new ContractChecker
        {
            ContractId = c.Id,
            ContractCode = c.Code,
            UserCode = input.UserCode.Trim(),
            Idx = nextIdx,
            UserName = input.UserName.Trim(),
            Email = input.Email?.Trim(),
            Position = input.Position?.Trim(),
            FlagChecker = isChecker,
            FlagCheck = false,
            FlagSeq = input.FlagSeq,
            Remark = input.Remark?.Trim(),
            FlagActive = true
        };
        db.ContractCheckers.Add(entity);
        await db.SaveChangesAsync();
        return (true, $"Đã thêm bước {(isChecker ? "Kiểm tra" : "Ký hợp đồng")} cho {entity.UserName}.", entity);
    }

    public async Task<(bool ok, string msg)> RemoveCheckerAsync(int contractId, int checkerId)
    {
        var item = await db.ContractCheckers.FirstOrDefaultAsync(x => x.Id == checkerId && x.ContractId == contractId);
        if (item == null) return (false, "Không tìm thấy bước kiểm tra cần xóa.");
        db.ContractCheckers.Remove(item);
        await db.SaveChangesAsync();
        return (true, $"Đã xóa bước kiểm tra của {item.UserName}.");
    }

    public async Task<(bool ok, string msg, ContractElement? element)> UpdateAttributeElementAsync(int contractId, ContractAttrEditInput input)
    {
        var c = await GetAsync(contractId);
        if (c == null) return (false, "Không tìm thấy hợp đồng.", null);
        if (string.IsNullOrWhiteSpace(input.AttributeContractCode) || string.IsNullOrWhiteSpace(input.AttributeName))
            return (false, "Mã tham số và Tên tham số không được trống.", null);

        ContractElement? el = null;
        if (input.ElementId.HasValue && input.ElementId.Value > 0)
            el = c.Elements.FirstOrDefault(x => x.Id == input.ElementId.Value);

        if (el != null)
        {
            el.ElementCode = input.AttributeContractCode.Trim();
            el.ElementName = input.AttributeName.Trim();
            el.ElementTypeValue = input.TestData?.Trim();
        }
        else
        {
            el = new ContractElement
            {
                ContractId = c.Id,
                ElementId = $"{c.Code}-ATTR-{c.Elements.Count + 1}",
                PartyCode = "PARTY_A",
                ElementType = "TEXT",
                ElementCode = input.AttributeContractCode.Trim(),
                ElementName = input.AttributeName.Trim(),
                ElementTypeValue = input.TestData?.Trim(),
                PageIdx = 1,
                ElementSignStatus = "PENDING"
            };
            db.ContractElements.Add(el);
            c.FlagElement = true;
        }
        await db.SaveChangesAsync();
        return (true, $"Đã lưu tham số '{el.ElementName}' ({el.ElementCode}).", el);
    }

    public async Task<(bool ok, string msg)> FinishContractAsync(int contractId, FinishContractInput input)
    {
        var c = await GetAsync(contractId);
        if (c == null) return (false, "Không tìm thấy hợp đồng.");
        if (c.Status == ContractStatus.Cancelled)
            return (false, "Không thể kết thúc hợp đồng đã hủy.");
        if (c.Status == ContractStatus.Draft)
            return (false, "Hợp đồng đang ở Bản nháp, không thể kết thúc hợp đồng.");
        if (!input.FinishedAt.HasValue)
            return (false, "Ngày kết thúc (FinishedDTimeUTC) không được trống.");
        if (string.IsNullOrWhiteSpace(input.ContractFinishReasonCode))
            return (false, "Lý do kết thúc (ContractFinishReasonCode) không được trống.");

        var reason = await db.FinishedContractReasons.FirstOrDefaultAsync(x => x.ContractFinishReasonCode == input.ContractFinishReasonCode.Trim());
        if (reason == null)
            return (false, $"Mã lý do kết thúc '{input.ContractFinishReasonCode}' không tồn tại.");

        var filePath = string.IsNullOrWhiteSpace(input.ContractFinishReasonFilePath)
            ? c.ContractFinishReasonFilePath
            : input.ContractFinishReasonFilePath.Trim();
        if (string.IsNullOrWhiteSpace(filePath))
            return (false, "Biên bản chấm dứt hợp đồng (ContractFinishReasonFilePath) bắt buộc đính kèm.");

        c.EffStatus = EffStatus.Finished;
        c.FinishedAt = input.FinishedAt.Value;
        c.ContractFinishReasonCode = reason.ContractFinishReasonCode;
        c.ContractFinishReasonName = reason.ContractFinishReasonName;
        c.FinishDescription = input.FinishDescription?.Trim();
        c.ContractFinishReasonFilePath = filePath;
        c.ContractFinishReasonFilePathVersion = BumpVersion(c.ContractFinishReasonFilePathVersion);
        c.FinishFileDesc = input.FinishFileDesc?.Trim();
        if (!string.IsNullOrWhiteSpace(input.SignType))
            c.SignType = input.SignType.Trim().ToUpperInvariant();

        foreach (var p in c.Parties)
            p.ContractPartyStatus = "FINISHED";

        if (input.Docs is { Count: > 0 })
        {
            int nextIdx = (c.Files.Count > 0 ? c.Files.Max(f => f.Idx) : 0) + 1;
            foreach (var d in input.Docs.Where(x => !string.IsNullOrWhiteSpace(x.ContractFileName)))
            {
                db.ContractFiles.Add(new ContractFile
                {
                    ContractId = c.Id,
                    Idx = nextIdx++,
                    ContractFileName = d.ContractFileName.Trim(),
                    ContractFilePath = string.IsNullOrWhiteSpace(d.ContractFilePath) ? $"/docs/{d.ContractFileName.Trim()}" : d.ContractFilePath.Trim(),
                    ContractFileDesc = d.ContractFileDesc?.Trim(),
                    RefDocType = "CONTRACTTERMINATED",
                    FlagPublic = d.FlagPublic,
                    FlagActive = true
                });
            }
        }

        await db.SaveChangesAsync();
        return (true, $"Đã kết thúc hợp đồng {c.DisplayNo} (Lý do: {reason.ContractFinishReasonName}).");
    }

    public Task<List<ContractSendHist>> GetSendHistAsync(int contractId) =>
        db.ContractSendHists
          .Where(x => x.ContractId == contractId)
          .OrderByDescending(x => x.DTimeSend)
          .ToListAsync();

    public async Task<(bool ok, string msg, List<ContractSendHist> created)> ResendContractAsync(int contractId, List<ResendItemInput> items)
    {
        var c = await GetAsync(contractId);
        if (c == null) return (false, "Không tìm thấy hợp đồng.", []);
        if (items == null || items.Count == 0)
            return (false, "Chưa chọn đối tác cần gửi lại.", []);

        // Guard canonical Modal.cshtml:1417-1475: InfoReceive bắt buộc & chống trùng kênh trên cùng UserToken
        var pairSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var it in items)
        {
            if (string.IsNullOrWhiteSpace(it.InfoReceive))
                return (false, $"Thông tin nhận của đối tác {it.PartyName ?? it.PartyCode} không được trống!", []);
            var ch = (it.ChannelType ?? "EMAIL").Trim().ToUpperInvariant();
            if (ch is not ("EMAIL" or "SMS" or "ZALO"))
                return (false, $"Kênh gửi '{it.ChannelType}' không hợp lệ.", []);
            var key = $"{(it.UserToken ?? "").Trim()}|{ch}";
            if (!pairSet.Add(key))
                return (false, "Đối tượng gửi đã chọn trùng kênh", []);
        }

        var created = new List<ContractSendHist>();
        foreach (var it in items)
        {
            var rec = new ContractSendHist
            {
                ContractId = c.Id,
                ContractCode = c.Code,
                PartyCode = it.PartyCode?.Trim(),
                PartyName = it.PartyName?.Trim(),
                UserName = it.UserName?.Trim() ?? it.PartyName?.Trim(),
                UserToken = it.UserToken.Trim(),
                ChannelType = it.ChannelType.Trim().ToUpperInvariant(),
                BulletinType = string.IsNullOrWhiteSpace(it.BulletinType) ? "CONTRACT" : it.BulletinType.Trim().ToUpperInvariant(),
                InfoReceive = it.InfoReceive.Trim(),
                DTimeSend = DateTime.Now,
                FlagActive = true,
                Remark = string.IsNullOrWhiteSpace(it.Remark) ? "Gửi lại từ lịch sử gửi" : it.Remark.Trim()
            };
            db.ContractSendHists.Add(rec);
            created.Add(rec);
        }
        await db.SaveChangesAsync();
        return (true, $"Gửi hợp đồng thành công ({created.Count} bản tin).", created);
    }

    public async Task<(bool ok, string msg, ContractType? data)> CreateContractTypeAsync(ContractTypeInput input)
    {
        if (string.IsNullOrWhiteSpace(input.Code))
            return (false, "Mã loại hợp đồng không được trống!", null);
        if (string.IsNullOrWhiteSpace(input.Name))
            return (false, "Tên loại hợp đồng không được trống!", null);

        var code = input.Code.Trim().ToUpperInvariant();
        var lower = code.ToLower();
        if (await db.ContractTypes.AnyAsync(x => x.Code != null && x.Code.ToLower() == lower))
            return (false, $"Mã loại hợp đồng '{code}' đã tồn tại.", null);

        var item = new ContractType
        {
            Code = code,
            Name = input.Name.Trim(),
            Description = input.Description?.Trim(),
            BodyTemplate = input.BodyTemplate?.Trim(),
            FlagActive = input.FlagActive
        };
        db.ContractTypes.Add(item);
        await db.SaveChangesAsync();
        return (true, $"Đã tạo loại hợp đồng '{item.Name}'.", item);
    }

    public async Task<(bool ok, string msg, ContractType? data)> UpdateContractTypeAsync(int id, ContractTypeInput input)
    {
        var item = await db.ContractTypes.FirstOrDefaultAsync(x => x.Id == id);
        if (item == null) return (false, "Không tìm thấy loại hợp đồng.", null);
        if (string.IsNullOrWhiteSpace(input.Name))
            return (false, "Tên loại hợp đồng không được trống!", null);

        item.Name = input.Name.Trim();
        item.Description = input.Description?.Trim();
        if (input.BodyTemplate != null) item.BodyTemplate = input.BodyTemplate.Trim();
        item.FlagActive = input.FlagActive;
        await db.SaveChangesAsync();
        return (true, $"Đã cập nhật loại hợp đồng '{item.Name}'.", item);
    }

    public async Task<List<CustomerDirectoryItem>> SearchCustomersAsync(string? q)
    {
        var query = db.Parties.AsQueryable();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var pat = $"%{q.Trim()}%";
            query = query.Where(p =>
                EF.Functions.Like(p.Name, pat) ||
                (p.CustomerName != null && EF.Functions.Like(p.CustomerName, pat)) ||
                (p.TaxCode != null && EF.Functions.Like(p.TaxCode, pat)) ||
                (p.Email != null && EF.Functions.Like(p.Email, pat)) ||
                (p.Phone != null && EF.Functions.Like(p.Phone, pat)) ||
                (p.ZaloUserID != null && EF.Functions.Like(p.ZaloUserID, pat)));
        }
        var raw = await query.OrderByDescending(p => p.Id).Take(100).ToListAsync();
        return raw
            .GroupBy(p => (p.TaxCode ?? p.CustomerName ?? p.Name).ToLowerInvariant())
            .Select(g => g.First())
            .Select(p => new CustomerDirectoryItem(
                p.Id, p.CustomerCode, p.CustomerName ?? p.Name, p.TaxCode, p.Email, p.Phone,
                p.CustomerAddress, p.RepresentName ?? p.Name, p.RepresentPosition, p.ZaloUserID))
            .ToList();
    }

    public async Task<(bool ok, string msg)> UpdatePartyZaloAsync(int contractId, int partyId, string zaloUserId)
    {
        if (string.IsNullOrWhiteSpace(zaloUserId))
            return (false, "Chưa chọn ZaloID");
        var p = await db.Parties.FirstOrDefaultAsync(x => x.Id == partyId && x.ContractId == contractId);
        if (p == null) return (false, "Không tìm thấy bên ký kết trên hợp đồng.");
        p.ZaloUserID = zaloUserId.Trim();
        await db.SaveChangesAsync();
        return (true, $"Đã cập nhật ZaloID '{p.ZaloUserID}' cho {p.CustomerName ?? p.Name}.");
    }

    // ── Internal Sign Core (đã vá đủ Biz LIVE QContract.1.cs) ────────
    private async Task<(bool ok, string msg)> SignPartyInternalAsync(
        int contractId, int partyId, SignMethod method, string? otpCode,
        string? signType, string? elementType, string? signingReason,
        string? serialNumberCA, string? batchGuid, List<int>? elementIds, string? expectedFileVersion)
    {
        var (c, p, err) = await LoadForSign(contractId, partyId);
        if (err != null) return (false, err);

        // Biz LIVE QContract.1.cs:4876-4890: kiểm tra phiên bản file chống ký đè đồng thời
        if (!string.IsNullOrWhiteSpace(expectedFileVersion) &&
            c!.Status != ContractStatus.Draft &&
            !string.Equals(c.ContractFileVersion ?? "1.0", expectedFileVersion.Trim(), StringComparison.Ordinal))
        {
            return (false, $"Phiên bản file hợp đồng đã thay đổi (hiện tại: {c.ContractFileVersion}, gửi lên: {expectedFileVersion}). Vui lòng tải lại trước khi ký.");
        }

        // Biz LIVE: tôn trọng FlagCreatePartnerSignFirst — bên tạo không được ký trước đối tác
        if (c!.FlagCreatePartnerSignFirst && p!.FlagOrgCreate)
        {
            var unsignedPartner = c.Parties.FirstOrDefault(x => !x.FlagOrgCreate && !x.HasSigned);
            if (unsignedPartner != null)
                return (false, $"Hợp đồng yêu cầu đối tác ký trước: '{unsignedPartner.Name}' phải ký trước đơn vị tạo '{p.Name}'.");
        }

        // Biz LIVE: kiểm tra thứ tự ký + trạng thái UserSignStatus khi FlagCheckOrderSign = true
        if (c.FlagCheckOrderSign)
        {
            var ordered = OrderPartiesForSigning(c);
            var myIdx = ordered.FindIndex(x => x.Id == p!.Id);
            var prevUnsigned = ordered.Take(myIdx).FirstOrDefault(x => !x.HasSigned);
            if (prevUnsigned != null || string.Equals(p!.UserSignStatus, "NONE", StringComparison.OrdinalIgnoreCase))
                return (false, $"Hợp đồng quy định thứ tự ký: '{(prevUnsigned?.Name ?? "bên trước")}' phải ký trước '{p!.Name}'.");
        }

        // Biz LIVE: nếu FlagCheckOTP = true hoặc method = Otp → bắt buộc xác thực OTP hợp lệ
        bool requireOtp = method == SignMethod.Otp || c.FlagCheckOTP;
        string? certSubject = null;
        string sigValue;
        if (requireOtp)
        {
            if (string.IsNullOrWhiteSpace(otpCode) || !otp.Verify(partyId, otpCode))
                return (false, "Mã OTP không đúng hoặc đã hết hạn.");
        }

        if (method == SignMethod.Otp)
        {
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

        // Biz LIVE QContract.1.cs:5057-5087: chỉ đánh CONFIRMED cho ô ký được chọn; chỉ MarkSigned khi còn 0 ô ký pending
        var elements = await db.ContractElements.Where(e => e.ContractId == c.Id).ToListAsync();
        var partySignElements = elements.Where(e =>
            SigningElementTypes.Contains(e.ElementType) &&
            (e.PartyId == p!.Id || string.Equals(e.PartyCode, p.PartyCode, StringComparison.OrdinalIgnoreCase))).ToList();

        var pendingPartyEls = partySignElements.Where(e => !IsElementConfirmed(e.ElementSignStatus)).ToList();
        List<ContractElement> matchedEls;
        if (elementIds != null && elementIds.Count > 0)
        {
            matchedEls = pendingPartyEls.Where(e => elementIds.Contains(e.Id)).ToList();
            if (matchedEls.Count == 0)
                return (false, "Không tìm thấy vị trí ô ký chờ ký phù hợp với danh sách ElementIds đã chọn.");
        }
        else
        {
            matchedEls = pendingPartyEls;
        }

        int pageIdx = matchedEls.FirstOrDefault()?.PageIdx ?? 1;
        foreach (var el in matchedEls)
        {
            el.ElementSignStatus = "CONFIRMED";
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

        // Cập nhật ApprAt/ApprBy + tăng ContractFileVersion (QContract.1.cs:4989-4992)
        if (c.ApprAt == null)
        {
            c.ApprAt = now;
            c.ApprBy = p.Name;
        }
        c.ContractFileVersion = BumpVersion(c.ContractFileVersion);
        if (!string.IsNullOrWhiteSpace(batchGuid)) c.BatchGuid = batchGuid;

        // Kiểm tra còn ô ký nào của bên này chưa CONFIRMED không (QContract.1.cs:5057-5087)
        int remainingPendingCount = partySignElements.Count(e => !IsElementConfirmed(e.ElementSignStatus));
        if (remainingPendingCount == 0)
        {
            MarkSigned(c, p, now);
            // Biz LIVE QContract.1.cs:5208-5270: mở khóa UserSignStatus = "PENDING" cho bên tiếp theo
            if (c.FlagCheckOrderSign)
            {
                var nextParty = OrderPartiesForSigning(c).FirstOrDefault(x => !x.HasSigned && string.Equals(x.UserSignStatus, "NONE", StringComparison.OrdinalIgnoreCase));
                if (nextParty != null) nextParty.UserSignStatus = "PENDING";
            }
        }
        else
        {
            c.Status = ContractStatus.PartiallySigned;
        }

        await db.SaveChangesAsync();

        var methodLabel = method == SignMethod.Otp ? "OTP" : $"số ({Ui.SignTypeLabel(normSignType)})";
        if (remainingPendingCount > 0)
            return (true, $"{p.Name} đã ký {matchedEls.Count} vị trí ({methodLabel}) — còn {remainingPendingCount} vị trí chờ ký.");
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

    private async Task<string?> ValidateAnnexRefAsync(bool flagContractAnnex, string? contractRefNo, int? selfContractId)
    {
        if (!flagContractAnnex) return null;
        if (string.IsNullOrWhiteSpace(contractRefNo))
            return "Là phụ lục thì HĐ/TL tham chiếu (ContractRefNo) không được trống.";

        var refVal = contractRefNo.Trim().ToLower();
        var refContract = await db.Contracts.FirstOrDefaultAsync(x =>
            (x.Code.ToLower() == refVal || (x.ContractNo != null && x.ContractNo.ToLower() == refVal)) &&
            (!selfContractId.HasValue || x.Id != selfContractId.Value));

        if (refContract == null)
            return $"HĐ/TL tham chiếu '{contractRefNo.Trim()}' không tồn tại trong hệ thống (Contract_Contract_SaveX_Invalid_ContractRefNo).";
        if (refContract.Status != ContractStatus.Completed)
            return $"HĐ/TL tham chiếu '{contractRefNo.Trim()}' chưa ở trạng thái Đã ký hoàn tất (CONFIRMED).";
        if (refContract.FlagContractAnnex || !string.IsNullOrWhiteSpace(refContract.ContractRefNo))
            return $"HĐ/TL tham chiếu '{contractRefNo.Trim()}' đã là phụ lục — không được tạo phụ lục lồng phụ lục (Contract_Contract_SaveX_Invalid_ContractRefNo).";
        return null;
    }

    private static string? ValidatePartyChannels(IEnumerable<ContractParty> parties, string? chContract, string? chOtp, bool requireEmail)
    {
        bool needSms = HasChannel(chContract, "SMS") || HasChannel(chOtp, "SMS");
        bool needZalo = HasChannel(chContract, "ZALO") || HasChannel(chOtp, "ZALO");
        foreach (var p in parties)
        {
            if (requireEmail && (string.IsNullOrWhiteSpace(p.Email) || !EmailRegex.IsMatch(p.Email.Trim())))
                return $"Bên '{p.Name}': Email không được trống hoặc không hợp lệ.";
            if (needSms && string.IsNullOrWhiteSpace(p.Phone))
                return $"Bên '{p.Name}': Kênh gửi SMS bắt buộc phải có số điện thoại (Phone).";
            if (needZalo && string.IsNullOrWhiteSpace(p.ZaloUserID) && string.IsNullOrWhiteSpace(p.Phone))
                return $"Bên '{p.Name}': Kênh gửi ZALO bắt buộc phải có ZaloUserID hoặc số điện thoại.";
        }
        return null;
    }

    private static string? ValidateAccessKeys(IEnumerable<ContractParty> parties)
    {
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var p in parties)
        {
            if (string.IsNullOrWhiteSpace(p.AccessKey)) continue;
            var ak = p.AccessKey.Trim();
            if (ak.Length < 6 || ak.Length > 50)
                return $"Bên '{p.Name}': AccessKey '{ak}' phải có độ dài từ 6 đến 50 ký tự.";
            if (!seen.Add(ak))
                return $"Trùng AccessKey '{ak}' giữa các bên trong cùng hợp đồng.";
        }
        return null;
    }

    private static List<ContractParty> OrderPartiesForSigning(Contract c)
    {
        if (c.FlagCreatePartnerSignFirst)
            return c.Parties.OrderBy(p => p.FlagOrgCreate ? 1 : 0).ThenBy(p => p.SignOrder).ToList();
        return c.Parties.OrderBy(p => p.SignOrder).ToList();
    }

    private static bool HasChannel(string? channels, string target) =>
        (channels ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Any(x => string.Equals(x, target, StringComparison.OrdinalIgnoreCase));

    private static bool IsElementConfirmed(string? status) =>
        string.Equals(status, "CONFIRMED", StringComparison.OrdinalIgnoreCase);

    private static string NormalizeElementStatus(string? status) =>
        IsElementConfirmed(status) ? "CONFIRMED" : "PENDING";

    private static string BumpVersion(string? current)
    {
        if (string.IsNullOrWhiteSpace(current)) return "1.1";
        var parts = current.Trim().Split('.');
        if (parts.Length == 2 && int.TryParse(parts[0], out var maj) && int.TryParse(parts[1], out var min))
            return $"{maj}.{min + 1}";
        return "1.1";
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

    // ═══════════════════════════════════════════════════════════════════
    // WAVE 6 — 12 MÀN CONTRACT_CONTRACT (ESign, SendHist, Pdf, Multi)
    // ═══════════════════════════════════════════════════════════════════

    public Task<List<ParamContractElement>> GetParamContractElementsAsync() =>
        db.ParamContractElements
            .Where(x => x.FlagActive)
            .OrderBy(x => x.Id)
            .ToListAsync();

    public async Task<(bool ok, string msg, List<ContractElement> elements)> SaveContractElementsAsync(
        int contractId, List<ContractElementUpsertInput> elements, bool replaceAll = true)
    {
        var c = await GetAsync(contractId);
        if (c == null)
            return (false, "Không tìm thấy hợp đồng (ErridQContract.Contract_Contract_Get).", []);
        if (c.Status != ContractStatus.Draft)
            return (false, "Chỉ được cập nhật vị trí ký/tham số khi hợp đồng ở trạng thái Bản nháp (ErridQContract.Contract_Contract_CheckDB_CheckDB_ContractStatusNotMatched).", []);

        var inputs = elements ?? [];
        for (int i = 0; i < inputs.Count; i++)
        {
            var et = (inputs[i].ElementType ?? "DIGITAL").Trim().ToUpperInvariant();
            if (!AllElementTypes.Contains(et))
                return (false, $"Ô #{i + 1}: Loại ô '{inputs[i].ElementType}' không hợp lệ (ErridQContract.Contract_Contract_Save).", []);
        }

        if (replaceAll)
        {
            db.ContractElements.RemoveRange(c.Elements);
            c.Elements.Clear();
        }

        int seq = c.Elements.Count + 1;
        foreach (var el in inputs)
        {
            var et = (el.ElementType ?? "DIGITAL").Trim().ToUpperInvariant();
            var elId = string.IsNullOrWhiteSpace(el.ElementId) ? $"{c.Code}-EL-{seq++}" : el.ElementId.Trim();
            var existingEl = !replaceAll
                ? c.Elements.FirstOrDefault(x => x.ElementId == elId)
                : null;

            if (existingEl != null)
            {
                if (el.PartyCode != null) existingEl.PartyCode = el.PartyCode.Trim();
                if (el.UserCodeSysSign != null) existingEl.UserCodeSysSign = el.UserCodeSysSign.Trim();
                existingEl.ElementType = et;
                if (el.ParamContractCode != null) existingEl.ParamContractCode = el.ParamContractCode.Trim();
                if (el.DataType != null) existingEl.DataType = el.DataType.Trim();
                if (el.ElementCode != null) existingEl.ElementCode = el.ElementCode.Trim();
                if (el.ElementName != null) existingEl.ElementName = el.ElementName.Trim();
                if (el.ElementDes != null) existingEl.ElementDes = el.ElementDes.Trim();
                if (el.ElementTypeValue != null) existingEl.ElementTypeValue = el.ElementTypeValue.Trim();
                existingEl.PageIdx = el.PageIdx <= 0 ? existingEl.PageIdx : el.PageIdx;
                existingEl.ElementX = el.ElementX;
                existingEl.ElementY = el.ElementY;
                if (el.ElementWidth > 0) existingEl.ElementWidth = el.ElementWidth;
                if (el.ElementHeight > 0) existingEl.ElementHeight = el.ElementHeight;
                if (el.PageWidth > 0) existingEl.PageWidth = el.PageWidth;
                if (el.PageHeight > 0) existingEl.PageHeight = el.PageHeight;
                if (el.FontSize1 != null) existingEl.FontSize1 = el.FontSize1.Trim();
                if (el.FontSize2 != null) existingEl.FontSize2 = el.FontSize2.Trim();
                existingEl.ElementJson = System.Text.Json.JsonSerializer.Serialize(new
                {
                    ElementID = existingEl.ElementId,
                    existingEl.ElementType,
                    existingEl.ElementCode,
                    existingEl.ElementName,
                    existingEl.ParamContractCode,
                    SignByCode = existingEl.UserCodeSysSign ?? existingEl.PartyCode,
                    existingEl.ElementTypeValue,
                    existingEl.PageIdx,
                    existingEl.ElementX,
                    existingEl.ElementY,
                    existingEl.ElementWidth,
                    existingEl.ElementHeight,
                    existingEl.PageWidth,
                    existingEl.PageHeight,
                    existingEl.FontSize1,
                    existingEl.FontSize2
                });
            }
            else
            {
                var createdEl = new ContractElement
                {
                    ContractId = c.Id,
                    ElementId = elId,
                    PartyCode = string.IsNullOrWhiteSpace(el.PartyCode) ? "PARTY_A" : el.PartyCode.Trim(),
                    UserCodeSysSign = string.IsNullOrWhiteSpace(el.UserCodeSysSign) ? (el.PartyCode ?? "PARTY_A").Trim() : el.UserCodeSysSign.Trim(),
                    ElementType = et,
                    ParamContractCode = el.ParamContractCode?.Trim(),
                    DataType = el.DataType?.Trim(),
                    ElementCode = el.ElementCode?.Trim(),
                    ElementName = string.IsNullOrWhiteSpace(el.ElementName) ? Ui.ElementTypeLabel(et) : el.ElementName.Trim(),
                    ElementDes = el.ElementDes?.Trim(),
                    ElementTypeValue = el.ElementTypeValue?.Trim(),
                    PageIdx = el.PageIdx <= 0 ? 1 : el.PageIdx,
                    ElementX = el.ElementX,
                    ElementY = el.ElementY,
                    ElementWidth = el.ElementWidth <= 0 ? (SigningElementTypes.Contains(et) ? 180 : 92) : el.ElementWidth,
                    ElementHeight = el.ElementHeight <= 0 ? (SigningElementTypes.Contains(et) ? 60 : 16) : el.ElementHeight,
                    PageWidth = el.PageWidth <= 0 ? 595 : el.PageWidth,
                    PageHeight = el.PageHeight <= 0 ? 842 : el.PageHeight,
                    ElementImageSpec = el.ElementImageSpec,
                    ElementImageName = el.ElementImageName,
                    ElementImageBGSpec = el.ElementImageBGSpec,
                    FlagIsFilePath = el.FlagIsFilePath ?? "Addnull",
                    FontSize1 = el.FontSize1,
                    FontSize2 = el.FontSize2,
                    ElementSignStatus = "PENDING",
                    FlagActive = true
                };
                createdEl.ElementJson = System.Text.Json.JsonSerializer.Serialize(new
                {
                    ElementID = createdEl.ElementId,
                    createdEl.ElementType,
                    createdEl.ElementCode,
                    createdEl.ElementName,
                    createdEl.ParamContractCode,
                    SignByCode = createdEl.UserCodeSysSign ?? createdEl.PartyCode,
                    createdEl.ElementTypeValue,
                    createdEl.PageIdx,
                    createdEl.ElementX,
                    createdEl.ElementY,
                    createdEl.ElementWidth,
                    createdEl.ElementHeight,
                    createdEl.PageWidth,
                    createdEl.PageHeight,
                    createdEl.FontSize1,
                    createdEl.FontSize2
                });
                c.Elements.Add(createdEl);
            }
        }

        c.FlagElement = c.Elements.Count > 0;
        c.UpdatedAt = DateTime.Now;
        await db.SaveChangesAsync();
        return (true, $"Đã lưu {c.Elements.Count} vị trí ô ký/tham số cho hợp đồng {c.DisplayNo}.", c.Elements.OrderBy(e => e.PageIdx).ThenBy(e => e.Id).ToList());
    }

    public async Task<(Contract? contract, List<ContractSendHist> items)> GetSendHistPopupAsync(
        int contractId, string? bulletinType, bool canSend)
    {
        var c = await GetAsync(contractId);
        if (c == null) return (null, []);

        var bt = string.IsNullOrWhiteSpace(bulletinType) ? "" : bulletinType.Trim().ToUpperInvariant();
        if (bt == "OTP") canSend = false;

        var query = db.ContractSendHists.Where(x => x.ContractId == contractId);
        if (!string.IsNullOrWhiteSpace(bt))
            query = query.Where(x => x.BulletinType == bt);

        var items = await query.OrderByDescending(x => x.DTimeSend).ToListAsync();

        // Port 1:1 Contract_ContractController.cs:11249-11293: khi canSend=true, bổ sung kênh chưa gửi của các bên
        if (canSend)
        {
            var channels = (c.ChannelTypeContract ?? "EMAIL")
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(x => x.ToUpperInvariant())
                .Distinct()
                .ToList();

            foreach (var p in c.Parties.OrderBy(x => x.SignOrder))
            {
                var tok = string.IsNullOrWhiteSpace(p.UserToken) ? $"TK-{c.Id}-{p.Id}" : p.UserToken;
                foreach (var ch in channels)
                {
                    bool exists = items.Any(i =>
                        string.Equals(i.UserToken ?? "", tok, StringComparison.OrdinalIgnoreCase) &&
                        string.Equals(i.ChannelType, ch, StringComparison.OrdinalIgnoreCase));
                    if (!exists)
                    {
                        var info = ch switch
                        {
                            "SMS" => p.Phone ?? "",
                            "ZALO" => !string.IsNullOrWhiteSpace(p.ZaloUserID) ? p.ZaloUserID : (p.Phone ?? ""),
                            _ => p.Email ?? ""
                        };
                        items.Add(new ContractSendHist
                        {
                            ContractId = c.Id,
                            ContractCode = c.Code,
                            PartyCode = p.PartyCode,
                            PartyName = p.CustomerName ?? p.Name,
                            UserName = p.UserNameSign ?? p.Name,
                            UserToken = tok,
                            ChannelType = ch,
                            BulletinType = "CONTRACT",
                            InfoReceive = info,
                            FlagActive = false,
                            Remark = "Chưa gửi"
                        });
                    }
                }
            }
        }

        return (c, items);
    }

    public async Task<(bool ok, string msg, string? errorCode, Contract? data)> ApprovedAndSignAsync(int contractId, ESignRequestInput input)
    {
        var c = await GetAsync(contractId);
        if (c == null)
            return (false, "Không tìm thấy hợp đồng.", "ErridQContract.Contract_Contract_Get", null);

        var mode = (input.ActionMode ?? "approve_send").Trim().ToLowerInvariant();
        if (mode == "finish")
        {
            if (string.IsNullOrWhiteSpace(input.ContractFinishReasonCode))
                return (false, "Vui lòng chọn lý do kết thúc hợp đồng.", "ErridQContract.Contract_Contract_Save", null);
            var finRes = await FinishContractAsync(contractId, new FinishContractInput
            {
                ContractFinishReasonCode = input.ContractFinishReasonCode,
                FinishedAt = input.FinishedAt ?? DateTime.Now,
                FinishDescription = input.FinishDescription,
                ContractFinishReasonFilePath = input.ContractFinishReasonFilePath,
                FinishFileDesc = input.FinishFileDesc,
                SignType = input.SignType
            });
            if (!finRes.ok)
                return (false, finRes.msg, "ErridQContract.Contract_Contract_Approved", null);
            var updatedFinish = await GetAsync(contractId);
            return (true, finRes.msg, null, updatedFinish);
        }

        if (!string.IsNullOrWhiteSpace(input.ExpectedFileVersion) &&
            !string.Equals(c.ContractFileVersion ?? "1.0", input.ExpectedFileVersion.Trim(), StringComparison.Ordinal))
        {
            return (false, $"Phiên bản file đã thay đổi ({c.ContractFileVersion}).", "ErridQContract.Contract_Contract_PartySignX_Invalid_ContractFileVersion", null);
        }

        await using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            if (c.Status == ContractStatus.Draft)
            {
                if (mode is "approve_send" or "approve")
                {
                    await SendAsync(contractId);
                    c = await GetAsync(contractId);
                }
                else
                {
                    await tx.RollbackAsync();
                    db.ChangeTracker.Clear();
                    return (false, "Hợp đồng ở trạng thái Nháp không thể ký.", "ErridQContract.Contract_Contract_CheckDB_CheckDB_ContractStatusNotMatched", null);
                }
            }
            if (c!.Status is ContractStatus.Completed or ContractStatus.Cancelled)
            {
                await tx.RollbackAsync();
                db.ChangeTracker.Clear();
                return (false, "Hợp đồng đã hoàn tất hoặc đã hủy.", "ErridQContract.Contract_Contract_CheckDB_CheckDB_ContractStatusNotMatched", null);
            }

            if (!string.IsNullOrWhiteSpace(input.InfoToken))
                c.InfoToken = input.InfoToken.Trim();

            if (input.Elements is { Count: > 0 })
            {
                foreach (var elIn in input.Elements)
                {
                    var match = c.Elements.FirstOrDefault(x =>
                        !string.IsNullOrWhiteSpace(elIn.ElementId) && x.ElementId == elIn.ElementId.Trim());
                    if (match != null)
                    {
                        if (!string.IsNullOrWhiteSpace(elIn.ElementOpSys)) match.ElementOpSys = elIn.ElementOpSys.Trim();
                        if (!string.IsNullOrWhiteSpace(elIn.ElementBrowser)) match.ElementBrowser = elIn.ElementBrowser.Trim();
                        if (!string.IsNullOrWhiteSpace(elIn.SignFrom)) match.SignFrom = elIn.SignFrom.Trim();
                        if (!string.IsNullOrWhiteSpace(elIn.ElementIP)) match.ElementIP = elIn.ElementIP.Trim();
                        if (!string.IsNullOrWhiteSpace(elIn.InfoToken)) match.InfoToken = elIn.InfoToken.Trim();
                        if (!string.IsNullOrWhiteSpace(elIn.ElementImageSpec)) match.ElementImageSpec = elIn.ElementImageSpec;
                        if (!string.IsNullOrWhiteSpace(elIn.ElementImageName)) match.ElementImageName = elIn.ElementImageName.Trim();
                        if (!string.IsNullOrWhiteSpace(elIn.ElementImageBGSpec)) match.ElementImageBGSpec = elIn.ElementImageBGSpec;
                        if (!string.IsNullOrWhiteSpace(elIn.FlagIsFilePath)) match.FlagIsFilePath = elIn.FlagIsFilePath.Trim();
                        if (!string.IsNullOrWhiteSpace(elIn.FontSize1)) match.FontSize1 = elIn.FontSize1.Trim();
                        if (!string.IsNullOrWhiteSpace(elIn.FontSize2)) match.FontSize2 = elIn.FontSize2.Trim();
                        match.ConfirmDTimeUTC = DateTime.Now;
                    }
                }
                await db.SaveChangesAsync();
            }

            var targetParty = input.PartyId.HasValue
                ? c.Parties.FirstOrDefault(p => p.Id == input.PartyId.Value)
                : OrderPartiesForSigning(c).FirstOrDefault(p => !p.HasSigned);
            if (targetParty == null)
            {
                await tx.RollbackAsync();
                db.ChangeTracker.Clear();
                return (false, "Không tìm thấy người ký hợp lệ.", "ErridQContract.Contract_ContractUser_CheckDB_ContractUserNotFound", null);
            }

            var (ok, msg) = await SignPartyInternalAsync(
                c.Id, targetParty.Id, input.Method, input.OtpCode,
                input.SignType, input.ElementType, input.SigningReason ?? "Ký duyệt ESign",
                input.SerialNumberCA, null, null, null);
            if (!ok)
            {
                await tx.RollbackAsync();
                db.ChangeTracker.Clear();
                return (false, msg, "ErridQContract.Contract_Contract_Approved", null);
            }

            // Stamp browser/OS/IP onto newly confirmed elements & signature if provided
            var signedContract = await GetAsync(c.Id);
            if (signedContract != null)
            {
                foreach (var el in signedContract.Elements.Where(e => e.ElementSignStatus == "CONFIRMED"))
                {
                    if (!string.IsNullOrWhiteSpace(input.ElementOpSys)) el.ElementOpSys ??= input.ElementOpSys.Trim();
                    if (!string.IsNullOrWhiteSpace(input.ElementBrowser)) el.ElementBrowser ??= input.ElementBrowser.Trim();
                    if (!string.IsNullOrWhiteSpace(input.SignFrom)) el.SignFrom = input.SignFrom.Trim();
                    if (!string.IsNullOrWhiteSpace(input.ElementIP)) el.ElementIP ??= input.ElementIP.Trim();
                    if (!string.IsNullOrWhiteSpace(input.InfoToken)) el.InfoToken ??= input.InfoToken.Trim();
                    el.ConfirmDTimeUTC ??= DateTime.Now;
                }
                var lastSig = signedContract.Signatures.OrderByDescending(s => s.Id).FirstOrDefault();
                if (lastSig != null && !string.IsNullOrWhiteSpace(input.SignFrom))
                    lastSig.SignFrom = input.SignFrom.Trim();
                await db.SaveChangesAsync();
            }

            await tx.CommitAsync();
            return (true, msg, null, await GetAsync(c.Id));
        }
        catch (Exception ex)
        {
            await tx.RollbackAsync();
            db.ChangeTracker.Clear();
            return (false, ex.Message, "ErridQContract.Contract_Contract_Approved", null);
        }
    }

    public async Task<ESignBatchResult> ApprovedSignAndSendMessageBatchAsync(ESignMultiInput input, bool isRemote)
    {
        var batchGuid = string.IsNullOrWhiteSpace(input.BatchGuid) ? Guid.NewGuid().ToString("N") : input.BatchGuid.Trim();
        var effectiveSignType = isRemote ? "REMOTE" : (string.IsNullOrWhiteSpace(input.SignType) ? "USBTOKEN" : input.SignType.Trim().ToUpperInvariant());
        var effectiveReason = string.IsNullOrWhiteSpace(input.SigningReason)
            ? (isRemote ? "Ký từ xa Remote Signing hàng loạt" : "Ký số USBToken hàng loạt")
            : input.SigningReason.Trim();

        var signResult = await SignMultiAsync(new SignMultiInput
        {
            BatchGuid = batchGuid,
            ContractIds = input.ContractIds,
            Method = input.Method,
            OtpCode = input.OtpCode,
            SignType = effectiveSignType,
            ElementType = input.ElementType,
            SigningReason = effectiveReason,
            SerialNumberCA = input.SerialNumberCA,
            SendAfterSign = input.SendAfterSign,
            SignAllParties = input.SignAllParties
        });

        // Bổ sung metadata môi trường ký ESign_Multi / ESign_MultiRemote cho các HĐ đã ký thành công
        var okIds = signResult.Items.Where(i => i.Ok).Select(i => i.ContractId).ToList();
        if (okIds.Count > 0)
        {
            var els = await db.ContractElements
                .Where(e => okIds.Contains(e.ContractId) && e.ElementSignStatus == "CONFIRMED")
                .ToListAsync();
            foreach (var el in els)
            {
                if (!string.IsNullOrWhiteSpace(input.ElementOpSys)) el.ElementOpSys = input.ElementOpSys.Trim();
                if (!string.IsNullOrWhiteSpace(input.ElementBrowser)) el.ElementBrowser = input.ElementBrowser.Trim();
                el.SignFrom = string.IsNullOrWhiteSpace(input.SignFrom)
                    ? (isRemote ? "Remote Signing Web" : "Đăng nhập từ web QContract")
                    : input.SignFrom.Trim();
                if (!string.IsNullOrWhiteSpace(input.ElementIP)) el.ElementIP = input.ElementIP.Trim();
                if (isRemote && !string.IsNullOrWhiteSpace(input.SupplierCode))
                    el.InfoToken = $"REMOTE:{input.SupplierCode.Trim()}:{input.RemoteSignAgreementUUID?.Trim()}";
                el.ConfirmDTimeUTC ??= DateTime.Now;
            }
            await db.SaveChangesAsync();
        }

        return new ESignBatchResult(
            signResult.BatchGuid,
            isRemote,
            signResult.Total,
            signResult.SignedCount,
            signResult.FailedCount,
            signResult.Total,
            signResult.Items);
    }

    public async Task<SeqContractNoGenResult> GenerateContractNosAsync(SeqContractNoGenInput input)
    {
        var count = Math.Clamp(input.Count, 1, 200);
        var len = Math.Clamp(input.SeqNumberLength, 1, 9);
        var start = Math.Max(1, input.NumberStart);
        var prefix = (input.TypefixInput ?? "").Trim();
        var mode = (input.TypefixCode ?? "PREFIX").Trim().ToUpperInvariant();
        if (string.IsNullOrWhiteSpace(prefix))
            return new(false, "Tiền tố/Hậu tố (TypefixInput) không được trống.", []);

        var existingNos = (await db.Contracts
            .Where(c => c.ContractNo != null)
            .Select(c => c.ContractNo!)
            .ToListAsync())
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var result = new List<string>();
        int seq = start;
        while (result.Count < count)
        {
            var numStr = seq.ToString($"D{len}");
            var candidate = mode == "POSTFIX" ? $"{numStr}{prefix}" : $"{prefix}{numStr}";
            if (!existingNos.Contains(candidate) && !result.Contains(candidate, StringComparer.OrdinalIgnoreCase))
                result.Add(candidate);
            seq++;
            if (seq - start > 5000) break;
        }
        return new(true, $"Đã sinh {result.Count} số hợp đồng tự động.", result);
    }

    public async Task<ValidateMultiResult> ValidateCreateMultiBatchAsync(CreateMultiInput input)
    {
        var errors = new List<string>();
        if (string.IsNullOrWhiteSpace(input.ContractName))
            errors.Add("Tên hợp đồng không được trống.");
        if (string.IsNullOrWhiteSpace(input.ChannelTypeContract))
            errors.Add("Chưa chọn kênh gửi HĐ/TL.");
        if (string.IsNullOrWhiteSpace(input.ChannelTypeOTP))
            errors.Add("Chưa chọn kênh gửi OTP.");
        if (input.Rows == null || input.Rows.Count == 0)
            errors.Add("Lưới bên tham gia trống.");

        var rows = input.Rows ?? [];
        var seenNos = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var seenMst = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var seenEmail = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var seenPhone = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var seenZalo = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var channels = NormalizeChannels(input.ChannelTypeContract).Split(',', StringSplitOptions.RemoveEmptyEntries);

        for (int i = 0; i < rows.Count; i++)
        {
            var r = rows[i];
            if (!string.IsNullOrWhiteSpace(r.ContractNo))
            {
                var no = r.ContractNo.Trim();
                if (!seenNos.Add(no))
                    errors.Add($"Số hợp đồng '{no}' bị trùng trong danh sách.");
                else if (await db.Contracts.AnyAsync(c => c.ContractNo != null && c.ContractNo.ToLower() == no.ToLower()))
                    errors.Add($"Số hợp đồng '{no}' đã tồn tại trong DB.");
            }
            if (string.IsNullOrWhiteSpace(r.CustomerName))
                errors.Add($"Dòng #{i + 1}: Tên đối tác không được trống.");
            if (string.IsNullOrWhiteSpace(r.TaxCode))
                errors.Add($"Dòng #{i + 1}: MST/CCCD không được trống.");
            else if (!seenMst.Add(r.TaxCode.Trim()))
                errors.Add($"MST/CCCD '{r.TaxCode.Trim()}' bị trùng.");

            if (channels.Contains("EMAIL"))
            {
                if (string.IsNullOrWhiteSpace(r.Email) || !EmailRegex.IsMatch(r.Email.Trim()))
                    errors.Add($"Dòng #{i + 1}: Email '{r.Email}' không hợp lệ.");
                else if (!seenEmail.Add(r.Email.Trim()))
                    errors.Add($"Email '{r.Email.Trim()}' bị trùng.");
            }
            if (channels.Contains("SMS"))
            {
                if (string.IsNullOrWhiteSpace(r.Phone))
                    errors.Add($"Dòng #{i + 1}: Điện thoại không được trống khi gửi SMS.");
                else if (!seenPhone.Add(r.Phone.Trim()))
                    errors.Add($"Điện thoại '{r.Phone.Trim()}' bị trùng.");
            }
            if (channels.Contains("ZALO"))
            {
                var z = !string.IsNullOrWhiteSpace(r.ZaloUserID) ? r.ZaloUserID.Trim() : (r.Phone?.Trim() ?? "");
                if (string.IsNullOrWhiteSpace(z))
                    errors.Add($"Dòng #{i + 1}: Zalo và SĐT không được đồng thời trống.");
                else if (!seenZalo.Add(z))
                    errors.Add($"Zalo '{z}' bị trùng.");
            }
            if (!string.IsNullOrWhiteSpace(r.AccessKey))
            {
                var ak = r.AccessKey.Trim();
                if (ak.Length < 6 || ak.Length > 18)
                    errors.Add($"Dòng #{i + 1}: AccessKey phải nhập >= 6 ký tự và <= 18 ký tự.");
            }
        }

        return new(errors.Count == 0, errors);
    }

    public async Task<ContractTypeChannelDefaultsVm?> ChangeContractTypeDefaultsAsync(int? typeId, string? contractTypeCode)
    {
        ContractType? ct = null;
        if (typeId.HasValue)
            ct = await db.ContractTypes.FirstOrDefaultAsync(x => x.Id == typeId.Value);
        else if (!string.IsNullOrWhiteSpace(contractTypeCode))
        {
            var code = contractTypeCode.Trim();
            ct = await db.ContractTypes.FirstOrDefaultAsync(x => x.Code == code);
        }
        if (ct == null) return null;

        var chContract = new List<string>();
        if (ct.FlagEmailContract) chContract.Add("EMAIL");
        if (ct.FlagSMSContract) chContract.Add("SMS");
        if (ct.FlagZaloContract) chContract.Add("ZALO");
        if (chContract.Count == 0) chContract.Add("EMAIL");

        var chOtp = new List<string>();
        if (ct.FlagEmailOTP) chOtp.Add("EMAIL");
        if (ct.FlagSMSOTP) chOtp.Add("SMS");
        if (ct.FlagZaloOTP) chOtp.Add("ZALO");
        if (chOtp.Count == 0) chOtp.Add("EMAIL");

        return new(
            ct.Id, ct.Code, ct.Name, ct.FlagGenContractNo, ct.TypefixCode, ct.TypefixInput, ct.SeqNumberLength,
            string.Join(",", chContract), string.Join(",", chOtp));
    }
}
