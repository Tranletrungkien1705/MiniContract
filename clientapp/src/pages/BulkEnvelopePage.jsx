import React, { useCallback, useEffect, useMemo, useState } from 'react';
import {
  VinaAuditDiffDrawer,
  VinaFloatingBulkBar,
  VinaKpiStrip,
  VinaListToolbar,
  VinaSavedViewsBar,
  useVinaPageExport,
} from '../vinacore-ui/index.js';
import { buildQs, exportTablePdf, exportTableXlsx, reqData } from '../api';
import { Flash, Modal } from '../components/UiKit';

const BATCH_STATUS_META = {
  Draft: { label: 'Nháp (Chưa phát hành)', bg: '#f8fafc', fg: '#475569', border: '#cbd5e1' },
  Dispatched: { label: 'Đã phát hành', bg: '#eff6ff', fg: '#1d4ed8', border: '#bfdbfe' },
  InProgress: { label: 'Đang ký kết', bg: '#fffbeb', fg: '#b45309', border: '#fde68a' },
  Completed: { label: 'Hoàn tất 100%', bg: '#ecfdf5', fg: '#047857', border: '#a7f3d0' },
  Expired: { label: 'Quá hạn / Đã thu hồi', bg: '#fef2f2', fg: '#b91c1c', border: '#fecaca' },
};

const REC_STATUS_META = {
  Draft: { label: 'Nháp', bg: '#f8fafc', fg: '#475569', border: '#cbd5e1' },
  Sent: { label: 'Đã gửi', bg: '#eff6ff', fg: '#1d4ed8', border: '#bfdbfe' },
  Opened: { label: 'Đã mở xem', bg: '#f5f3ff', fg: '#6d28d9', border: '#ddd6fe' },
  Reminded: { label: 'Đã nhắc ký', bg: '#fffbeb', fg: '#b45309', border: '#fde68a' },
  Signed: { label: 'Đã ký số', bg: '#ecfdf5', fg: '#047857', border: '#a7f3d0' },
  Expired: { label: 'Quá hạn', bg: '#fef2f2', fg: '#b91c1c', border: '#fecaca' },
};

const JOB_STATUS_META = {
  Queued: { label: 'Chờ phát hành', bg: '#f8fafc', fg: '#475569', border: '#cbd5e1' },
  Running: { label: 'Đang chạy', bg: '#eff6ff', fg: '#1d4ed8', border: '#bfdbfe' },
  Reminding: { label: 'Đang tự nhắc ký', bg: '#fffbeb', fg: '#b45309', border: '#fde68a' },
  Completed: { label: 'Hoàn tất', bg: '#ecfdf5', fg: '#047857', border: '#a7f3d0' },
  Expired: { label: 'Hết hạn (Thu hồi)', bg: '#fef2f2', fg: '#b91c1c', border: '#fecaca' },
  Failed: { label: 'Lỗi xử lý', bg: '#fef2f2', fg: '#b91c1c', border: '#fecaca' },
};

const AUDIT_FIELD_LABELS = {
  batchCode: 'Mã lô ký',
  batchStatus: 'Trạng thái lô',
  totalRecipients: 'Tổng người nhận',
  duplicateSkipped: 'Loại trùng CSV',
  sentCount: 'Số lượng Đã gửi',
  draftCount: 'Số lượng Nháp',
  remindedCount: 'Số lượng Đã nhắc',
  dispatchedAtUtc: 'Thời điểm phát hành',
  envelopeCode: 'Mã phong bì ký',
  fullName: 'Người nhận ký',
  status: 'Trạng thái ký',
  remindCount: 'Số lần nhắc ký',
  lastRemindedAtUtc: 'Lần nhắc gần nhất',
};

const SAMPLE_CSV_SMALL = `FullName,Email,TaxOrCccd,Position,SalaryVnd
Nguyễn Văn An,an.nv@vinacore.vn,001093001122,Kỹ sư Hệ thống,36000000
Trần Thị Bình,binh.tt@vinacore.vn,001195002233,Chuyên viên Kinh doanh,28500000
Lê Hoàng Cường,cuong.lh@vinacore.vn,079092003344,Trưởng phòng Dự án,48000000
Phạm Minh Duy,duy.pm@vinacore.vn,048094004455,Kỹ sư Frontend React,34000000
Nguyễn Văn An (Trùng Email),an.nv@vinacore.vn,001093001122,Kỹ sư Hệ thống,36000000
Hoàng Thị Yến,yen.ht@vinacore.vn,031196005566,Chuyên viên Nhân sự C&B,25000000`;

function fmtMoney(v) {
  const n = Number(v || 0);
  if (!Number.isFinite(n)) return '0 đ';
  return `${n.toLocaleString('vi-VN')} đ`;
}

function fmtDateTime(val) {
  if (!val) return '—';
  try {
    const d = new Date(val);
    if (Number.isNaN(d.getTime())) return String(val);
    return d.toLocaleString('vi-VN', {
      day: '2-digit',
      month: '2-digit',
      year: 'numeric',
      hour: '2-digit',
      minute: '2-digit',
    });
  } catch {
    return String(val);
  }
}

function previewCsvLines(rawText) {
  const lines = String(rawText || '')
    .replace(/^\uFEFF/, '')
    .replace(/\r\n/g, '\n')
    .replace(/\r/g, '\n')
    .split('\n');
  const seenEmails = new Set();
  const seenIds = new Set();
  const rows = [];
  let validCount = 0;
  let dupCount = 0;
  let invalidCount = 0;
  let totalSalary = 0;

  lines.forEach((rawLine, idx) => {
    const line = rawLine.trim();
    if (!line) return;
    const delim = line.includes('\t') ? '\t' : line.split(';').length > line.split(',').length ? ';' : ',';
    const cols = line.split(delim).map((c) => c.trim().replace(/^"|"$/g, ''));
    if (idx === 0 && cols.length >= 2 && (/fullname|họ tên/i.test(cols[0]) || /email/i.test(cols[1]))) {
      return;
    }
    const fullName = cols[0] || '';
    const email = (cols[1] || '').toLowerCase();
    const taxOrCccd = (cols[2] || '').toUpperCase();
    const position = cols[3] || 'Chuyên viên';
    const salaryNum = Number(String(cols[4] || '0').replace(/[^\d.]/g, '')) || 0;

    let state = 'valid';
    let note = 'Hợp lệ';
    if (!fullName || !email || !email.includes('@') || cols.length < 3) {
      state = 'invalid';
      note = 'Thiếu họ tên / Email không hợp lệ';
      invalidCount += 1;
    } else if (seenEmails.has(email) || (taxOrCccd && seenIds.has(taxOrCccd))) {
      state = 'duplicate';
      note = 'Trùng Email/CCCD — loại tự động';
      dupCount += 1;
    } else {
      seenEmails.add(email);
      if (taxOrCccd) seenIds.add(taxOrCccd);
      validCount += 1;
      totalSalary += salaryNum;
    }

    rows.push({ lineNo: idx + 1, fullName, email, taxOrCccd, position, salaryVnd: salaryNum, state, note });
  });

  return { rows, validCount, dupCount, invalidCount, totalSalary };
}

function buildGeneratedSampleCsv(count) {
  const header = 'FullName,Email,TaxOrCccd,Position,SalaryVnd';
  const depts = ['Kỹ sư Phần mềm', 'Chuyên viên Kinh doanh', 'Kế toán viên', 'Pháp chế Doanh nghiệp', 'Vận hành Hệ thống'];
  const lines = [header];
  for (let i = 1; i <= count; i += 1) {
    const pad = String(i).padStart(4, '0');
    const pos = depts[i % depts.length];
    const sal = 22000000 + (i % 10) * 2500000;
    lines.push(`Nhân sự Lô ${pad},ns.${pad}@vinacore.vn,00109500${pad},${pos},${sal}`);
  }
  return lines.join('\n');
}

export default function BulkEnvelopePage() {
  const [summary, setSummary] = useState(null);
  const [batches, setBatches] = useState([]);
  const [recipients, setRecipients] = useState([]);
  const [jobs, setJobs] = useState([]);
  const [workerStatus, setWorkerStatus] = useState(null);
  const [workerBusy, setWorkerBusy] = useState(false);
  const [loading, setLoading] = useState(true);
  const [flash, setFlash] = useState(null);

  const [search, setSearch] = useState('');
  const [statusFilter, setStatusFilter] = useState('all');
  const [selectedBatchId, setSelectedBatchId] = useState(null);
  const [page, setPage] = useState(1);
  const [pageSize, setPageSize] = useState(15);

  const [selectedRecipientIds, setSelectedRecipientIds] = useState([]);
  const [dispatchBusyId, setDispatchBusyId] = useState(null);
  const [remindBusy, setRemindBusy] = useState(false);

  const [importOpen, setImportOpen] = useState(false);
  const [importTitle, setImportTitle] = useState('Lô ký Gia hạn HĐLĐ Đợt 2/2026');
  const [importTemplate, setImportTemplate] = useState('HDLD-2026-STD');
  const [importCategory, setImportCategory] = useState('HĐLĐ');
  const [importReminderHours, setImportReminderHours] = useState(24);
  const [importExpiresDays, setImportExpiresDays] = useState(7);
  const [csvText, setCsvText] = useState(SAMPLE_CSV_SMALL);
  const [importBusy, setImportBusy] = useState(false);

  const [auditDrawer, setAuditDrawer] = useState({ open: false, title: '', subtitle: '', entries: [] });

  const showFlash = (ok, text) => {
    setFlash({ ok, text });
  };

  const loadData = useCallback(async () => {
    setLoading(true);
    try {
      const qs = buildQs({
        q: search.trim() || undefined,
        status: statusFilter !== 'all' ? statusFilter : undefined,
      });
      const [sumRes, listRes, jobsRes] = await Promise.all([
        reqData('/bulk-envelope/summary'),
        reqData(`/bulk-envelope/batches${qs}`),
        reqData('/bulk-envelope/jobs').catch(() => ({ items: [], workerStatus: null })),
      ]);
      setSummary(sumRes);
      setBatches(Array.isArray(listRes?.batches) ? listRes.batches : []);
      setRecipients(Array.isArray(listRes?.recipients) ? listRes.recipients : []);
      setJobs(Array.isArray(jobsRes?.items) ? jobsRes.items : []);
      setWorkerStatus(jobsRes?.workerStatus || null);
    } catch (e) {
      showFlash(false, e?.message || 'Không thể tải dữ liệu Lô ký hàng loạt.');
    } finally {
      setLoading(false);
    }
  }, [search, statusFilter]);

  useEffect(() => {
    void loadData();
  }, [loadData]);

  const visibleRecipients = useMemo(() => {
    if (!selectedBatchId) return recipients;
    return recipients.filter((r) => r.batchId === selectedBatchId);
  }, [recipients, selectedBatchId]);

  useEffect(() => {
    setPage(1);
  }, [selectedBatchId, search, statusFilter, pageSize]);

  const totalPages = Math.max(1, Math.ceil(visibleRecipients.length / pageSize));
  const pagedRecipients = useMemo(() => {
    const start = (page - 1) * pageSize;
    return visibleRecipients.slice(start, start + pageSize);
  }, [visibleRecipients, page, pageSize]);

  const csvPreview = useMemo(() => previewCsvLines(csvText), [csvText]);

  const exportPayload = useMemo(
    () => ({
      title: 'Gửi Ký Hàng loạt theo Lô CSV Mail-Merge',
      subtitle: `Tổng ${batches.length} lô · ${visibleRecipients.length} người nhận · Tỷ lệ hoàn tất ${summary?.completionRatePct ?? 0}%`,
      fileName: 'GuiKyHangLoatTheoLoCSV',
      columns: [
        { key: 'envelopeCode', label: 'Mã phong bì' },
        { key: 'batchCode', label: 'Mã lô' },
        { key: 'fullName', label: 'Người ký' },
        { key: 'email', label: 'Email' },
        { key: 'taxOrCccd', label: 'MST / CCCD' },
        { key: 'position', label: 'Chức danh / Vai trò' },
        { key: 'salaryVnd', label: 'Giá trị / Lương (VND)' },
        { key: 'status', label: 'Trạng thái' },
        { key: 'remindCount', label: 'Số lần nhắc' },
      ],
      rows: visibleRecipients.map((r) => ({
        envelopeCode: r.envelopeCode,
        batchCode: r.batchCode,
        fullName: r.fullName,
        email: r.email,
        taxOrCccd: r.taxOrCccd,
        position: r.position,
        salaryVnd: r.salaryVnd,
        status: REC_STATUS_META[r.status]?.label || r.status,
        remindCount: r.remindCount,
      })),
    }),
    [batches.length, visibleRecipients, summary]
  );

  useVinaPageExport(
    {
      title: 'Ký Hàng loạt theo Lô',
      onExcel: () => exportTableXlsx(exportPayload),
      onPdf: () => exportTablePdf(exportPayload),
    },
    [exportPayload]
  );

  const handleImportCsv = async (e) => {
    e.preventDefault();
    if (!csvText.trim()) return;
    setImportBusy(true);
    try {
      const res = await reqData('/envelopes/bulk-send/import-csv', {
        method: 'POST',
        body: {
          title: importTitle,
          templateCode: importTemplate,
          category: importCategory,
          reminderIntervalHours: Number(importReminderHours),
          expiresInDays: Number(importExpiresDays),
          csvText,
        },
      });
      setImportOpen(false);
      showFlash(
        true,
        `Đã tạo lô ${res?.batch?.batchCode}: nhập thành công ${res?.importedCount} hồ sơ, loại trùng ${res?.duplicateSkippedCount} dòng, bỏ qua lỗi ${res?.invalidSkippedCount} dòng.`
      );
      if (res?.batch?.id) setSelectedBatchId(res.batch.id);
      await loadData();
    } catch (err) {
      showFlash(false, err?.message || 'Nhập CSV Mail-Merge thất bại.');
    } finally {
      setImportBusy(false);
    }
  };

  const handleDispatchBatch = async (batch) => {
    setDispatchBusyId(batch.id);
    try {
      const res = await reqData(`/bulk-envelope/batches/${batch.id}/dispatch`, {
        method: 'POST',
        body: { note: `Phát hành lô ${batch.batchCode} qua cổng Ký số điện tử.` },
      });
      showFlash(true, `Đã phát hành thành công ${res?.dispatchedCount ?? 0} phong bì ký trong lô ${batch.batchCode}.`);
      await loadData();
    } catch (err) {
      showFlash(false, err?.message || 'Phát hành lô ký thất bại.');
    } finally {
      setDispatchBusyId(null);
    }
  };

  const handleBatchRemind = async () => {
    if (selectedRecipientIds.length === 0) return;
    setRemindBusy(true);
    try {
      const res = await reqData('/bulk-envelope/batches/recipients/batch-remind', {
        method: 'POST',
        body: {
          recipientIds: selectedRecipientIds,
          channel: 'Email + Zalo ZNS',
          message: 'Kính đề nghị Quý Anh/Chị hoàn tất ký số hợp đồng điện tử trong hôm nay.',
        },
      });
      showFlash(
        true,
        `Nhắc ký hàng loạt hoàn tất: đã gửi nhắc ${res?.remindedCount ?? 0} người chưa ký (bỏ qua ${res?.skippedSignedCount ?? 0} người đã ký).`
      );
      if (Array.isArray(res?.auditEntries) && res.auditEntries.length > 0) {
        setAuditDrawer({
          open: true,
          title: `Audit Nhắc ký hàng loạt (${res.remindedCount} người nhận)`,
          subtitle: 'Ghi nhận thay đổi trạng thái & số lần nhắc ký cấp trường',
          entries: res.auditEntries,
        });
      }
      setSelectedRecipientIds([]);
      await loadData();
    } catch (err) {
      showFlash(false, err?.message || 'Nhắc ký hàng loạt thất bại.');
    } finally {
      setRemindBusy(false);
    }
  };

  const handleRunWorkerCycle = async () => {
    setWorkerBusy(true);
    try {
      const res = await reqData('/bulk-envelope/jobs/run-worker-cycle', {
        method: 'POST',
        body: {},
      });
      showFlash(
        true,
        `Worker nhắc ký & thu hồi đã quét xong: nhắc tự động ${res?.remindedCount ?? 0} hồ sơ · thu hồi quá hạn ${res?.expiredBatchesCount ?? 0} lô / ${res?.expiredContractsCount ?? 0} hợp đồng.`
      );
      await loadData();
    } catch (err) {
      showFlash(false, err?.message || 'Chạy Worker nhắc ký/hết hạn thất bại.');
    } finally {
      setWorkerBusy(false);
    }
  };

  const toggleRecipient = (id) => {
    setSelectedRecipientIds((prev) => (prev.includes(id) ? prev.filter((x) => x !== id) : [...prev, id]));
  };

  const togglePageRecipients = (checked) => {
    const ids = pagedRecipients.filter((r) => r.status !== 'Signed').map((r) => r.id);
    if (checked) setSelectedRecipientIds((prev) => Array.from(new Set([...prev, ...ids])));
    else setSelectedRecipientIds((prev) => prev.filter((id) => !ids.includes(id)));
  };

  const kpiItems = useMemo(
    () => [
      {
        key: 'all',
        label: 'Tổng lô ký hàng loạt',
        value: summary?.totalBatches ?? batches.length,
        subtext: `${summary?.totalRecipients ?? recipients.length} phong bì Mail-Merge`,
        tone: 'brand',
        onClick: () => {
          setStatusFilter('all');
          setSelectedBatchId(null);
        },
      },
      {
        key: 'Draft',
        label: 'Chưa phát hành (Draft)',
        value: summary?.draftCount ?? 0,
        subtext: 'Chờ duyệt & phát hành lô',
        tone: 'warning',
        active: statusFilter === 'Draft',
        onClick: () => setStatusFilter((prev) => (prev === 'Draft' ? 'all' : 'Draft')),
      },
      {
        key: 'unsigned',
        label: 'Đang chờ ký / Đã nhắc',
        value: summary?.unsignedCount ?? 0,
        delta: `${summary?.remindedCount ?? 0} đã nhắc ký`,
        deltaType: (summary?.unsignedCount ?? 0) > 0 ? 'down' : 'up',
        subtext: `${summary?.openedCount ?? 0} đã mở · ${summary?.sentCount ?? 0} đã gửi`,
        tone: 'info',
        active: statusFilter === 'InProgress',
        onClick: () => setStatusFilter((prev) => (prev === 'InProgress' ? 'all' : 'InProgress')),
      },
      {
        key: 'Signed',
        label: 'Đã ký hoàn tất',
        value: summary?.signedCount ?? 0,
        delta: `${summary?.completionRatePct ?? 0}% hoàn tất`,
        deltaType: 'up',
        subtext: fmtMoney(summary?.totalValueVnd ?? 0),
        tone: 'success',
        active: statusFilter === 'Completed',
        onClick: () => setStatusFilter((prev) => (prev === 'Completed' ? 'all' : 'Completed')),
      },
    ],
    [summary, batches.length, recipients.length, statusFilter]
  );

  const defaultViews = useMemo(
    () => [
      { id: 'bv_draft', name: 'Lô Nháp (Draft)', filters: { status: 'Draft' } },
      { id: 'bv_inprog', name: 'Đang ký kết', filters: { status: 'InProgress' } },
      { id: 'bv_disp', name: 'Đã phát hành', filters: { status: 'Dispatched' } },
      { id: 'bv_done', name: 'Hoàn tất 100%', filters: { status: 'Completed' } },
    ],
    []
  );

  const unsignedOnPage = pagedRecipients.filter((r) => r.status !== 'Signed');
  const allUnsignedOnPageSelected =
    unsignedOnPage.length > 0 && unsignedOnPage.every((r) => selectedRecipientIds.includes(r.id));

  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: 14, width: '100%' }}>
      <div className="card" style={{ marginBottom: 0 }}>
        <div className="card-header" style={{ flexWrap: 'wrap', gap: 10 }}>
          <div>
            <h1 className="card-title">Gửi Ký Hàng loạt theo Lô CSV / Excel Mail-Merge (500+ HĐ)</h1>
            <div className="muted">
              Trộn tự động hàng trăm HĐLĐ, Phụ lục điều chỉnh lương, NDA &amp; Hợp đồng đại lý từ dữ liệu CSV có chống trùng lặp, phát hành một chạm và nhắc ký hàng loạt kèm Audit Diff.
            </div>
          </div>
          <div className="row" style={{ flexWrap: 'wrap', gap: 8 }}>
            <button type="button" className="btn sm" onClick={() => setImportOpen(true)}>
              + Nhập CSV Mail-Merge (500+ HĐ)
            </button>
            <button type="button" className="btn ghost sm" onClick={() => void handleRunWorkerCycle()} disabled={workerBusy}>
              {workerBusy ? 'Đang quét Worker...' : 'Quét Nhắc ký 24h/72h & Thu hồi Quá hạn'}
            </button>
            <button type="button" className="btn ghost sm" onClick={() => void loadData()} disabled={loading}>
              {loading ? 'Đang tải...' : 'Làm mới'}
            </button>
          </div>
        </div>
        {flash && <Flash msg={flash} onClose={() => setFlash(null)} />}
      </div>

      <VinaKpiStrip items={kpiItems} loading={loading && !summary} />

      <VinaSavedViewsBar
        appCode="minicontract"
        screenKey="bulk-envelope"
        currentFilters={{ status: statusFilter, q: search }}
        defaultViews={defaultViews}
        onApplyView={(f) => {
          setStatusFilter(f?.status || 'all');
          if (typeof f?.q === 'string') setSearch(f.q);
        }}
        onResetFilters={() => {
          setStatusFilter('all');
          setSearch('');
          setSelectedBatchId(null);
        }}
      />

      <VinaListToolbar
        searchValue={search}
        onSearchChange={setSearch}
        searchPlaceholder="Tìm theo mã lô, tiêu đề, họ tên người ký, email, CCCD/MST..."
        filters={[
          { key: 'all', label: 'Tất cả lô', active: statusFilter === 'all', count: batches.length, onClick: () => setStatusFilter('all') },
          { key: 'Draft', label: 'Nháp (Draft)', active: statusFilter === 'Draft', onClick: () => setStatusFilter('Draft') },
          { key: 'InProgress', label: 'Đang ký', active: statusFilter === 'InProgress', onClick: () => setStatusFilter('InProgress') },
          { key: 'Completed', label: 'Hoàn tất', active: statusFilter === 'Completed', onClick: () => setStatusFilter('Completed') },
        ]}
        primaryAction={{
          label: '+ Nhập CSV Mail-Merge',
          onClick: () => setImportOpen(true),
        }}
      />

      {/* Batch Cards Grid */}
      <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(300px, 1fr))', gap: 12 }}>
        {batches.map((b) => {
          const st = BATCH_STATUS_META[b.status] || BATCH_STATUS_META.Draft;
          const isSelected = selectedBatchId === b.id;
          return (
            <div
              key={b.id}
              className="card"
              style={{
                marginBottom: 0,
                border: isSelected ? '2px solid #00703c' : '1px solid #e2e8f0',
                background: isSelected ? '#f0fdf4' : '#ffffff',
                display: 'flex',
                flexDirection: 'column',
                gap: 8,
              }}
            >
              <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'flex-start', gap: 8 }}>
                <div>
                  <div className="mono" style={{ fontSize: 12, color: '#00703c', fontWeight: 700 }}>
                    {b.batchCode} · {b.category}
                  </div>
                  <div style={{ fontWeight: 700, fontSize: 14.5, color: '#0f172a', marginTop: 2 }}>{b.title}</div>
                </div>
                <span
                  style={{
                    fontSize: 11.5,
                    fontWeight: 700,
                    padding: '3px 8px',
                    borderRadius: 999,
                    whiteSpace: 'nowrap',
                    background: st.bg,
                    color: st.fg,
                    border: `1px solid ${st.border}`,
                  }}
                >
                  {st.label}
                </span>
              </div>

              <div style={{ fontSize: 12, color: '#475569' }}>
                Mẫu: <strong className="mono">{b.templateCode}</strong> · Tạo bởi: {b.createdBy}
              </div>

              <div>
                <div style={{ display: 'flex', justifyContent: 'space-between', fontSize: 12, marginBottom: 4 }}>
                  <span>
                    Đã ký: <strong style={{ color: '#047857' }}>{b.signedCount}/{b.totalRecipients}</strong> ({b.completionRatePct}%)
                  </span>
                  <span style={{ color: '#64748b' }}>
                    Nháp: {b.draftCount} · Nhắc: {b.remindedCount}
                  </span>
                </div>
                <div style={{ height: 7, borderRadius: 99, background: '#e2e8f0', overflow: 'hidden' }}>
                  <div
                    style={{
                      width: `${Math.min(100, b.completionRatePct)}%`,
                      height: '100%',
                      background: b.completionRatePct >= 100 ? '#059669' : '#0284c7',
                    }}
                  />
                </div>
              </div>

              <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', flexWrap: 'wrap', gap: 6, marginTop: 4 }}>
                <button
                  type="button"
                  className={isSelected ? 'btn sm' : 'btn ghost sm'}
                  onClick={() => setSelectedBatchId(isSelected ? null : b.id)}
                >
                  {isSelected ? 'Đang lọc lô này (Bỏ lọc)' : `Xem ${b.totalRecipients} người nhận`}
                </button>
                <div style={{ display: 'flex', gap: 6 }}>
                  {b.draftCount > 0 && (
                    <button
                      type="button"
                      className="btn sm"
                      disabled={dispatchBusyId === b.id}
                      onClick={() => void handleDispatchBatch(b)}
                    >
                      {dispatchBusyId === b.id ? 'Đang phát hành...' : `Phát hành (${b.draftCount})`}
                    </button>
                  )}
                  <button
                    type="button"
                    className="btn ghost sm"
                    onClick={() =>
                      setAuditDrawer({
                        open: true,
                        title: `Audit Lô ký ${b.batchCode}`,
                        subtitle: b.title,
                        entries: b.auditEntries || [],
                      })
                    }
                  >
                    Audit ({b.auditEntries?.length || 0})
                  </button>
                </div>
              </div>
            </div>
          );
        })}
      </div>

      {/* BulkEnvelopeJob & Background Worker Progress Table */}
      <div className="card" style={{ padding: 0, overflow: 'hidden', marginBottom: 0 }}>
        <div
          style={{
            padding: '12px 16px',
            borderBottom: '1px solid #e2e8f0',
            display: 'flex',
            flexWrap: 'wrap',
            justifyContent: 'space-between',
            alignItems: 'center',
            gap: 8,
            background: '#f8fafc',
          }}
        >
          <div>
            <strong style={{ fontSize: 14 }}>
              Hàng đợi Tiến độ BulkEnvelopeJob &amp; Worker Nhắc ký Tự động ({jobs.length} job)
            </strong>
            <div style={{ fontSize: 12, color: '#64748b' }}>
              BackgroundService: <strong>EnvelopeExpiryAndReminderWorker</strong> · Lần quét cuối: {workerStatus?.lastCycleAtUtc ? fmtDateTime(workerStatus.lastCycleAtUtc) : 'Đang chạy nền (60s/chu kỳ)'} · Đã tự nhắc: {workerStatus?.totalAutoRemindersSent ?? 0} · Đã thu hồi quá hạn: {workerStatus?.totalAutoExpired ?? 0}
            </div>
          </div>
          <button type="button" className="btn ghost sm" onClick={() => void handleRunWorkerCycle()} disabled={workerBusy}>
            {workerBusy ? 'Đang quét...' : 'Chạy Worker ngay'}
          </button>
        </div>
        <div style={{ overflowX: 'auto', maxWidth: '100%' }}>
          <table style={{ width: '100%', borderCollapse: 'collapse', minWidth: 860, fontSize: 12.5 }}>
            <thead>
              <tr style={{ background: '#f8fafc', borderBottom: '1px solid #e2e8f0', textAlign: 'left', color: '#334155' }}>
                <th style={{ padding: '9px 12px' }}>BatchId / Mã lô</th>
                <th style={{ padding: '9px 12px' }}>TemplateId</th>
                <th style={{ padding: '9px 12px', textAlign: 'right' }}>Tổng dòng</th>
                <th style={{ padding: '9px 12px', textAlign: 'right' }}>Đã gửi</th>
                <th style={{ padding: '9px 12px', textAlign: 'right' }}>Đã ký</th>
                <th style={{ padding: '9px 12px', textAlign: 'right' }}>Lỗi / Hết hạn</th>
                <th style={{ padding: '9px 12px' }}>Chu kỳ nhắc</th>
                <th style={{ padding: '9px 12px' }}>Hạn hết hiệu lực</th>
                <th style={{ padding: '9px 12px' }}>Trạng thái Job</th>
              </tr>
            </thead>
            <tbody>
              {jobs.map((j) => {
                const jm = JOB_STATUS_META[j.status] || JOB_STATUS_META.Queued;
                return (
                  <tr key={j.id} style={{ borderBottom: '1px solid #f1f5f9' }}>
                    <td style={{ padding: '8px 12px' }}>
                      <span className="mono" style={{ fontWeight: 700 }}>#{j.batchId} · {j.batchCode}</span>
                    </td>
                    <td style={{ padding: '8px 12px' }} className="mono">{j.templateId}</td>
                    <td style={{ padding: '8px 12px', textAlign: 'right', fontWeight: 600 }}>{j.totalRows}</td>
                    <td style={{ padding: '8px 12px', textAlign: 'right' }}>{j.sentCount}</td>
                    <td style={{ padding: '8px 12px', textAlign: 'right', color: '#047857', fontWeight: 700 }}>{j.signedCount}</td>
                    <td style={{ padding: '8px 12px', textAlign: 'right', color: j.failedCount > 0 ? '#b91c1c' : '#64748b' }}>{j.failedCount}</td>
                    <td style={{ padding: '8px 12px' }}>
                      <span className="pill">{j.reminderIntervalHours}h tự động</span>
                    </td>
                    <td style={{ padding: '8px 12px', fontSize: 12 }}>{fmtDateTime(j.expiresAt)}</td>
                    <td style={{ padding: '8px 12px' }}>
                      <span style={{ display: 'inline-block', padding: '2px 8px', borderRadius: 999, fontSize: 11.5, fontWeight: 700, background: jm.bg, color: jm.fg, border: `1px solid ${jm.border}` }}>
                        {jm.label}
                      </span>
                    </td>
                  </tr>
                );
              })}
              {jobs.length === 0 && (
                <tr>
                  <td colSpan={9} style={{ padding: 18, textAlign: 'center', color: '#64748b' }}>Chưa có BulkEnvelopeJob nào.</td>
                </tr>
              )}
            </tbody>
          </table>
        </div>
      </div>

      {/* Recipients Table */}
      <div className="card" style={{ padding: 0, overflow: 'hidden' }}>
        <div
          style={{
            padding: '12px 16px',
            borderBottom: '1px solid #e2e8f0',
            display: 'flex',
            flexWrap: 'wrap',
            justifyContent: 'space-between',
            alignItems: 'center',
            gap: 8,
          }}
        >
          <div>
            <strong style={{ fontSize: 14.5 }}>
              Danh sách Người nhận trong Lô ({visibleRecipients.length} phong bì)
            </strong>
            <div style={{ fontSize: 12, color: '#64748b' }}>
              Tick chọn các người nhận chưa ký để hiện thanh <strong>Nhắc ký hàng loạt</strong> nổi phía dưới.
            </div>
          </div>
          {selectedBatchId && (
            <button type="button" className="btn ghost sm" onClick={() => setSelectedBatchId(null)}>
              Hiện toàn bộ các lô
            </button>
          )}
        </div>

        <div style={{ overflowX: 'auto', maxWidth: '100%' }}>
          <table style={{ width: '100%', borderCollapse: 'collapse', minWidth: 960, fontSize: 13 }}>
            <thead>
              <tr style={{ background: '#f8fafc', borderBottom: '1px solid #e2e8f0', textAlign: 'left', color: '#334155' }}>
                <th style={{ padding: '10px 12px', width: 38 }}>
                  <input
                    type="checkbox"
                    aria-label="Chọn tất cả người nhận chưa ký trên trang"
                    checked={allUnsignedOnPageSelected}
                    onChange={(e) => togglePageRecipients(e.target.checked)}
                  />
                </th>
                <th style={{ padding: '10px 12px' }}>Mã phong bì / Lô</th>
                <th style={{ padding: '10px 12px' }}>Người ký &amp; Email</th>
                <th style={{ padding: '10px 12px' }}>MST / CCCD &amp; Chức danh</th>
                <th style={{ padding: '10px 12px', textAlign: 'right' }}>Giá trị / Lương</th>
                <th style={{ padding: '10px 12px' }}>Trạng thái</th>
                <th style={{ padding: '10px 12px' }}>Nhắc ký / Cập nhật</th>
                <th style={{ padding: '10px 12px', textAlign: 'right' }}>Audit</th>
              </tr>
            </thead>
            <tbody>
              {pagedRecipients.length === 0 ? (
                <tr>
                  <td colSpan={8} style={{ padding: 26, textAlign: 'center', color: '#64748b' }}>
                    {loading ? 'Đang tải danh sách người nhận...' : 'Không có dữ liệu người nhận.'}
                  </td>
                </tr>
              ) : (
                pagedRecipients.map((r) => {
                  const rm = REC_STATUS_META[r.status] || REC_STATUS_META.Draft;
                  const isSigned = r.status === 'Signed';
                  const checked = selectedRecipientIds.includes(r.id);
                  return (
                    <tr
                      key={r.id}
                      style={{
                        borderBottom: '1px solid #f1f5f9',
                        background: checked ? '#f0fdf4' : '#ffffff',
                      }}
                    >
                      <td style={{ padding: '10px 12px' }}>
                        <input
                          type="checkbox"
                          disabled={isSigned}
                          aria-label={`Chọn ${r.fullName}`}
                          checked={checked}
                          onChange={() => toggleRecipient(r.id)}
                        />
                      </td>
                      <td style={{ padding: '10px 12px' }}>
                        <div className="mono" style={{ fontWeight: 700 }}>{r.envelopeCode}</div>
                        <div style={{ fontSize: 11.5, color: '#64748b' }}>{r.batchCode} · {r.category}</div>
                      </td>
                      <td style={{ padding: '10px 12px' }}>
                        <div style={{ fontWeight: 600, color: '#0f172a' }}>{r.fullName}</div>
                        <div style={{ fontSize: 12, color: '#475569' }}>{r.email}</div>
                      </td>
                      <td style={{ padding: '10px 12px' }}>
                        <div className="mono" style={{ fontSize: 12 }}>{r.taxOrCccd}</div>
                        <div style={{ fontSize: 12, color: '#64748b' }}>{r.position}</div>
                      </td>
                      <td style={{ padding: '10px 12px', textAlign: 'right', fontWeight: 600 }}>
                        {fmtMoney(r.salaryVnd)}
                      </td>
                      <td style={{ padding: '10px 12px' }}>
                        <span
                          style={{
                            display: 'inline-block',
                            padding: '3px 8px',
                            borderRadius: 999,
                            fontSize: 11.5,
                            fontWeight: 700,
                            background: rm.bg,
                            color: rm.fg,
                            border: `1px solid ${rm.border}`,
                          }}
                        >
                          {rm.label}
                        </span>
                      </td>
                      <td style={{ padding: '10px 12px', fontSize: 12, color: '#475569' }}>
                        <div>Số lần nhắc: <strong>{r.remindCount}</strong></div>
                        <div style={{ fontSize: 11.5, color: '#64748b' }}>
                          {r.signedAtUtc
                            ? `Ký: ${fmtDateTime(r.signedAtUtc)}`
                            : r.lastRemindedAtUtc
                              ? `Nhắc: ${fmtDateTime(r.lastRemindedAtUtc)}`
                              : r.lastSentAtUtc
                                ? `Gửi: ${fmtDateTime(r.lastSentAtUtc)}`
                                : 'Chưa phát hành'}
                        </div>
                      </td>
                      <td style={{ padding: '10px 12px', textAlign: 'right' }}>
                        <button
                          type="button"
                          className="btn ghost sm"
                          onClick={() =>
                            setAuditDrawer({
                              open: true,
                              title: `Audit Phong bì ${r.envelopeCode}`,
                              subtitle: `${r.fullName} (${r.email})`,
                              entries: r.auditEntries || [],
                            })
                          }
                        >
                          Audit ({r.auditEntries?.length || 0})
                        </button>
                      </td>
                    </tr>
                  );
                })
              )}
            </tbody>
          </table>
        </div>

        <div
          style={{
            display: 'flex',
            flexWrap: 'wrap',
            justifyContent: 'space-between',
            alignItems: 'center',
            gap: 10,
            padding: '10px 14px',
            borderTop: '1px solid #e2e8f0',
            background: '#f8fafc',
            fontSize: 12.5,
            color: '#475569',
          }}
        >
          <div>
            Trang <strong>{page} / {totalPages}</strong> · Tổng <strong>{visibleRecipients.length}</strong> bản ghi
          </div>
          <div style={{ display: 'flex', alignItems: 'center', gap: 8 }}>
            <select
              aria-label="Số dòng mỗi trang"
              value={pageSize}
              onChange={(e) => setPageSize(Number(e.target.value))}
              style={{ padding: '4px 8px', borderRadius: 6, border: '1px solid #cbd5e1', fontSize: 13 }}
            >
              <option value={15}>15 dòng/trang</option>
              <option value={25}>25 dòng/trang</option>
              <option value={50}>50 dòng/trang</option>
            </select>
            <button type="button" className="btn ghost sm" disabled={page <= 1} onClick={() => setPage((p) => Math.max(1, p - 1))}>
              Trước
            </button>
            <button type="button" className="btn ghost sm" disabled={page >= totalPages} onClick={() => setPage((p) => Math.min(totalPages, p + 1))}>
              Sau
            </button>
          </div>
        </div>
      </div>

      <VinaFloatingBulkBar
        selectedCount={selectedRecipientIds.length}
        totalCount={visibleRecipients.filter((r) => r.status !== 'Signed').length}
        unitLabel="người nhận chưa ký"
        onClearSelection={() => setSelectedRecipientIds([])}
        onSelectAll={() =>
          setSelectedRecipientIds(visibleRecipients.filter((r) => r.status !== 'Signed').map((r) => r.id))
        }
        actions={[
          {
            key: 'batch-remind',
            label: 'Nhắc ký hàng loạt',
            variant: 'primary',
            loading: remindBusy,
            loadingLabel: 'Đang gửi nhắc ký...',
            onClick: () => void handleBatchRemind(),
          },
        ]}
      />

      {importOpen && (
        <Modal
          title="Nhập CSV Mail-Merge (500+ HĐLĐ / Phụ lục / NDA)"
          onClose={() => setImportOpen(false)}
          footer={
            <>
              <button type="button" className="btn gray" onClick={() => setImportOpen(false)}>
                Hủy
              </button>
              <button
                type="submit"
                form="mc-bulk-csv-form"
                className="btn"
                disabled={importBusy || csvPreview.validCount === 0}
              >
                {importBusy ? 'Đang tạo lô ký...' : `Tạo Lô ký (${csvPreview.validCount} hồ sơ hợp lệ)`}
              </button>
            </>
          }
        >
          <form id="mc-bulk-csv-form" onSubmit={handleImportCsv} style={{ display: 'flex', flexDirection: 'column', gap: 12 }}>
            <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(180px, 1fr))', gap: 10 }}>
              <div>
                <label style={{ display: 'block', fontSize: 12, fontWeight: 600, marginBottom: 4 }}>Tên Lô ký *</label>
                <input
                  value={importTitle}
                  onChange={(e) => setImportTitle(e.target.value)}
                  required
                  style={{ width: '100%', padding: '8px 10px', borderRadius: 8, border: '1px solid #cbd5e1', fontSize: 16 }}
                />
              </div>
              <div>
                <label style={{ display: 'block', fontSize: 12, fontWeight: 600, marginBottom: 4 }}>Mã mẫu trộn *</label>
                <input
                  value={importTemplate}
                  onChange={(e) => setImportTemplate(e.target.value)}
                  required
                  style={{ width: '100%', padding: '8px 10px', borderRadius: 8, border: '1px solid #cbd5e1', fontSize: 16 }}
                />
              </div>
              <div>
                <label style={{ display: 'block', fontSize: 12, fontWeight: 600, marginBottom: 4 }}>Phân loại</label>
                <select
                  value={importCategory}
                  onChange={(e) => setImportCategory(e.target.value)}
                  style={{ width: '100%', padding: '8px 10px', borderRadius: 8, border: '1px solid #cbd5e1', fontSize: 16 }}
                >
                  <option value="HĐLĐ">HĐLĐ</option>
                  <option value="Phụ lục lương">Phụ lục lương</option>
                  <option value="NDA">NDA</option>
                  <option value="HĐ Đại lý">HĐ Đại lý</option>
                </select>
              </div>
              <div>
                <label style={{ display: 'block', fontSize: 12, fontWeight: 600, marginBottom: 4 }}>Nhắc ký tự động</label>
                <select
                  value={importReminderHours}
                  onChange={(e) => setImportReminderHours(Number(e.target.value))}
                  style={{ width: '100%', padding: '8px 10px', borderRadius: 8, border: '1px solid #cbd5e1', fontSize: 16 }}
                >
                  <option value={24}>Sau mỗi 24 giờ</option>
                  <option value={72}>Sau mỗi 72 giờ</option>
                </select>
              </div>
              <div>
                <label style={{ display: 'block', fontSize: 12, fontWeight: 600, marginBottom: 4 }}>Hết hạn sau (ngày)</label>
                <select
                  value={importExpiresDays}
                  onChange={(e) => setImportExpiresDays(Number(e.target.value))}
                  style={{ width: '100%', padding: '8px 10px', borderRadius: 8, border: '1px solid #cbd5e1', fontSize: 16 }}
                >
                  <option value={7}>7 ngày</option>
                  <option value={14}>14 ngày</option>
                  <option value={30}>30 ngày</option>
                </select>
              </div>
            </div>

            <div>
              <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', flexWrap: 'wrap', gap: 6, marginBottom: 6 }}>
                <label style={{ fontSize: 12, fontWeight: 600 }}>
                  Dán dữ liệu CSV/Excel (`FullName,Email,TaxOrCccd,Position,SalaryVnd`)
                </label>
                <div style={{ display: 'flex', gap: 6 }}>
                  <button type="button" className="btn ghost sm" onClick={() => setCsvText(SAMPLE_CSV_SMALL)}>
                    Mẫu 6 dòng (có trùng)
                  </button>
                  <button type="button" className="btn ghost sm" onClick={() => setCsvText(buildGeneratedSampleCsv(50))}>
                    Sinh thử 50 HĐ
                  </button>
                </div>
              </div>
              <textarea
                rows={7}
                value={csvText}
                onChange={(e) => setCsvText(e.target.value)}
                placeholder="FullName,Email,TaxOrCccd,Position,SalaryVnd"
                style={{
                  width: '100%',
                  fontFamily: 'ui-monospace, Consolas, monospace',
                  fontSize: 13,
                  padding: 10,
                  borderRadius: 8,
                  border: '1px solid #cbd5e1',
                }}
              />
            </div>

            <div
              style={{
                display: 'flex',
                flexWrap: 'wrap',
                gap: 10,
                padding: '8px 12px',
                borderRadius: 8,
                background: '#f8fafc',
                border: '1px solid #e2e8f0',
                fontSize: 12.5,
              }}
            >
              <span style={{ color: '#047857', fontWeight: 700 }}>Hợp lệ: {csvPreview.validCount}</span>
              <span style={{ color: '#b45309', fontWeight: 700 }}>Loại trùng lặp: {csvPreview.dupCount}</span>
              <span style={{ color: '#b91c1c', fontWeight: 700 }}>Lỗi định dạng: {csvPreview.invalidCount}</span>
              <span style={{ color: '#0f172a', marginLeft: 'auto' }}>
                Tổng giá trị: <strong>{fmtMoney(csvPreview.totalSalary)}</strong>
              </span>
            </div>

            <div style={{ overflowX: 'auto', maxHeight: 210, border: '1px solid #e2e8f0', borderRadius: 8 }}>
              <table style={{ width: '100%', borderCollapse: 'collapse', fontSize: 12 }}>
                <thead>
                  <tr style={{ background: '#f1f5f9', textAlign: 'left' }}>
                    <th style={{ padding: '6px 8px' }}>#</th>
                    <th style={{ padding: '6px 8px' }}>Họ tên</th>
                    <th style={{ padding: '6px 8px' }}>Email</th>
                    <th style={{ padding: '6px 8px' }}>CCCD/MST</th>
                    <th style={{ padding: '6px 8px' }}>Chức danh</th>
                    <th style={{ padding: '6px 8px', textAlign: 'right' }}>Lương/Giá trị</th>
                    <th style={{ padding: '6px 8px' }}>Kiểm duyệt</th>
                  </tr>
                </thead>
                <tbody>
                  {csvPreview.rows.slice(0, 12).map((row) => (
                    <tr
                      key={`${row.lineNo}-${row.email}`}
                      style={{
                        borderTop: '1px solid #f1f5f9',
                        background:
                          row.state === 'duplicate' ? '#fffbeb' : row.state === 'invalid' ? '#fef2f2' : '#ffffff',
                      }}
                    >
                      <td style={{ padding: '6px 8px' }}>{row.lineNo}</td>
                      <td style={{ padding: '6px 8px', fontWeight: 600 }}>{row.fullName || '—'}</td>
                      <td style={{ padding: '6px 8px' }}>{row.email || '—'}</td>
                      <td style={{ padding: '6px 8px' }} className="mono">{row.taxOrCccd || '—'}</td>
                      <td style={{ padding: '6px 8px' }}>{row.position}</td>
                      <td style={{ padding: '6px 8px', textAlign: 'right' }}>{fmtMoney(row.salaryVnd)}</td>
                      <td style={{ padding: '6px 8px', color: row.state === 'valid' ? '#047857' : row.state === 'duplicate' ? '#b45309' : '#b91c1c', fontWeight: 600 }}>
                        {row.note}
                      </td>
                    </tr>
                  ))}
                  {csvPreview.rows.length > 12 && (
                    <tr>
                      <td colSpan={7} style={{ padding: '6px 8px', textAlign: 'center', color: '#64748b' }}>
                        ... và còn {csvPreview.rows.length - 12} dòng nữa trong dữ liệu CSV.
                      </td>
                    </tr>
                  )}
                </tbody>
              </table>
            </div>
          </form>
        </Modal>
      )}

      <VinaAuditDiffDrawer
        open={auditDrawer.open}
        onClose={() => setAuditDrawer((p) => ({ ...p, open: false }))}
        title={auditDrawer.title}
        subtitle={auditDrawer.subtitle}
        entries={auditDrawer.entries}
        fieldLabels={AUDIT_FIELD_LABELS}
      />
    </div>
  );
}
