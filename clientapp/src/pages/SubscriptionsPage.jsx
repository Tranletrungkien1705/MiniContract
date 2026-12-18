import React, { useCallback, useEffect, useMemo, useState } from 'react'
import { api, exportTablePdf, exportTableXlsx, fmtDate, fmtDateTime, fmtMoney, fmtNum } from '../api'
import { Flash, Modal, Pager, StatusBadge } from '../components/UiKit'
import {
  VinaKpiStrip,
  VinaSavedViewsBar,
  useVinaPageExport,
} from '../vinacore-ui/index.js'

const CYCLE_LABELS = {
  Monthly: 'Hàng tháng',
  Quarterly: 'Hàng quý',
  Yearly: 'Hàng năm',
}

const DEFAULT_SAVED_VIEWS = [
  { id: 'sv-active', name: 'Đang hoạt động', filters: { status: 'Active', cycle: '', q: '' }, isPinned: true },
  { id: 'sv-paused', name: 'Đang tạm ngưng', filters: { status: 'Paused', cycle: '', q: '' } },
  { id: 'sv-monthly', name: 'Chu kỳ Tháng', filters: { status: '', cycle: 'Monthly', q: '' } },
  { id: 'sv-quarterly', name: 'Chu kỳ Quý', filters: { status: '', cycle: 'Quarterly', q: '' } },
  { id: 'sv-yearly', name: 'Chu kỳ Năm', filters: { status: '', cycle: 'Yearly', q: '' } },
]

function emptyCreateForm() {
  const nextDate = new Date()
  nextDate.setUTCHours(0, 0, 0, 0)
  return {
    subscriptionCode: '',
    contractCode: '',
    customerCode: '',
    customerName: '',
    planName: '',
    billingCycle: 'Monthly',
    amountVnd: '10000000',
    vatRatePct: '10',
    nextRunDateUtc: nextDate.toISOString().slice(0, 10),
    autoIssueTt78: true,
  }
}

export default function SubscriptionsPage() {
  const [tab, setTab] = useState('schedules')
  const [filters, setFilters] = useState({ status: '', cycle: '', q: '' })
  const [page, setPage] = useState(1)
  const [pageSize, setPageSize] = useState(15)
  const [schedulesData, setSchedulesData] = useState({ totalCount: 0, summary: null, items: [] })
  const [runsData, setRunsData] = useState({ totalCount: 0, items: [] })
  const [runsPage, setRunsPage] = useState(1)
  const [runsPageSize, setRunsPageSize] = useState(20)
  const [selectedSubId, setSelectedSubId] = useState(null)
  const [loading, setLoading] = useState(false)
  const [runningDue, setRunningDue] = useState(false)
  const [busyId, setBusyId] = useState(null)
  const [msg, setMsg] = useState(null)
  const [createOpen, setCreateOpen] = useState(false)
  const [savingCreate, setSavingCreate] = useState(false)
  const [form, setForm] = useState(emptyCreateForm)

  const flash = (ok, text) => {
    setMsg({ ok, text })
    if (ok) setTimeout(() => setMsg(null), 5000)
  }

  const loadSchedules = useCallback(async (p = page, ps = pageSize, f = filters) => {
    setLoading(true)
    try {
      const res = await api.subscriptions({
        status: f.status || undefined,
        cycle: f.cycle || undefined,
        q: f.q || undefined,
        page: p,
        pageSize: ps,
      })
      setSchedulesData({
        totalCount: res?.totalCount ?? 0,
        summary: res?.summary || null,
        items: Array.isArray(res?.items) ? res.items : [],
      })
    } catch (e) {
      flash(false, e.message)
    } finally {
      setLoading(false)
    }
  }, [page, pageSize, filters])

  const loadRuns = useCallback(async (subId = selectedSubId, p = runsPage, ps = runsPageSize) => {
    try {
      const res = await api.subscriptionRuns({
        subscriptionId: subId || undefined,
        page: p,
        pageSize: ps,
      })
      setRunsData({
        totalCount: res?.totalCount ?? 0,
        items: Array.isArray(res?.items) ? res.items : [],
      })
    } catch (e) {
      flash(false, e.message)
    }
  }, [selectedSubId, runsPage, runsPageSize])

  useEffect(() => {
    loadSchedules(page, pageSize, filters)
  }, [page, pageSize, filters, loadSchedules])

  useEffect(() => {
    loadRuns(selectedSubId, runsPage, runsPageSize)
  }, [selectedSubId, runsPage, runsPageSize, loadRuns])

  const summary = schedulesData.summary
  const kpiItems = useMemo(() => ([
    {
      key: 'total',
      label: 'Tổng lịch định kỳ',
      value: summary?.totalSchedules ?? 0,
      tone: 'brand',
      subtext: 'Theo hợp đồng B2B',
      onClick: () => { setTab('schedules'); setPage(1); setFilters({ status: '', cycle: '', q: '' }) },
    },
    {
      key: 'active',
      label: 'Đang hoạt động',
      value: summary?.activeCount ?? 0,
      tone: 'success',
      subtext: `${summary?.pausedCount ?? 0} tạm ngưng`,
      onClick: () => { setTab('schedules'); setPage(1); setFilters(f => ({ ...f, status: 'Active' })) },
    },
    {
      key: 'due',
      label: 'Kỳ cước đến hạn',
      value: summary?.dueCount ?? 0,
      tone: (summary?.dueCount ?? 0) > 0 ? 'warning' : 'brand',
      subtext: 'Sẵn sàng xuất TT78',
    },
    {
      key: 'mrr',
      label: 'Doanh thu định kỳ (MRR)',
      value: fmtMoney(summary?.mrrVnd ?? 0),
      tone: 'info',
      subtext: 'Quy đổi theo tháng',
    },
    {
      key: 'runs',
      label: 'Hóa đơn ĐT đã xuất',
      value: summary?.totalIssuedRuns ?? 0,
      tone: 'success',
      subtext: 'Chuẩn TT78 không trùng kỳ',
      onClick: () => setTab('runs'),
    },
  ]), [summary])

  const buildExportPayload = () => {
    if (tab === 'runs') {
      return {
        title: 'Lịch sử xuất Hóa đơn ĐT theo kỳ cước định kỳ',
        subtitle: `Tổng ${runsData.totalCount} hóa đơn`,
        fileName: 'LichSuHoaDonDinhKyTT78',
        columns: [
          { key: 'invoiceNo', label: 'Số Hóa đơn ĐT' },
          { key: 'subscriptionCode', label: 'Mã lịch' },
          { key: 'periodKey', label: 'Kỳ cước' },
          { key: 'netAmountVnd', label: 'Tiền chưa VAT' },
          { key: 'vatAmountVnd', label: 'Thuế VAT' },
          { key: 'totalAmountVnd', label: 'Tổng thanh toán' },
          { key: 'status', label: 'Trạng thái' },
          { key: 'issuedAtUtc', label: 'Thời điểm xuất' },
        ],
        rows: runsData.items,
      }
    }
    return {
      title: 'Danh sách Lịch thu cước & Hợp đồng định kỳ',
      subtitle: `Đang hoạt động: ${summary?.activeCount ?? 0} · Đến hạn: ${summary?.dueCount ?? 0}`,
      fileName: 'LichThuCuocDinhKy',
      columns: [
        { key: 'subscriptionCode', label: 'Mã lịch' },
        { key: 'contractCode', label: 'Số HĐ' },
        { key: 'customerCode', label: 'Mã KH' },
        { key: 'customerName', label: 'Khách hàng' },
        { key: 'planName', label: 'Gói dịch vụ' },
        { key: 'billingCycle', label: 'Chu kỳ' },
        { key: 'amountVnd', label: 'Giá trị (VND)' },
        { key: 'vatRatePct', label: 'VAT (%)' },
        { key: 'nextRunDateUtc', label: 'Kỳ chạy kế tiếp' },
        { key: 'lastInvoicedPeriod', label: 'Kỳ gần nhất' },
        { key: 'issuedCount', label: 'Số lần xuất' },
        { key: 'status', label: 'Trạng thái' },
      ],
      rows: schedulesData.items,
    }
  }

  useVinaPageExport({
    title: tab === 'runs' ? 'Lịch sử xuất Hóa đơn ĐT định kỳ' : 'Thu cước định kỳ & Hóa đơn ĐT TT78',
    onExcel: () => exportTableXlsx(buildExportPayload()),
    onPdf: () => exportTablePdf(buildExportPayload()),
  }, [tab, schedulesData, runsData, summary])

  const handleRunDue = async () => {
    setRunningDue(true)
    try {
      const res = await api.runDueSubscriptions()
      const r = res?.result
      flash(true, res?.msg || `Đã xử lý ${r?.issuedCount ?? 0} kỳ cước đến hạn.`)
      await Promise.all([loadSchedules(page, pageSize, filters), loadRuns(selectedSubId, 1, runsPageSize)])
      setRunsPage(1)
    } catch (e) {
      flash(false, e.message)
    } finally {
      setRunningDue(false)
    }
  }

  const handleStatusChange = async (row, nextStatus) => {
    setBusyId(row.id)
    try {
      const res = await api.updateSubscriptionStatus(row.id, nextStatus)
      flash(true, res?.msg || `Đã cập nhật trạng thái ${row.subscriptionCode}.`)
      await loadSchedules(page, pageSize, filters)
    } catch (e) {
      flash(false, e.message)
    } finally {
      setBusyId(null)
    }
  }

  const handleCreate = async (e) => {
    e.preventDefault()
    setSavingCreate(true)
    try {
      const res = await api.createSubscription({
        subscriptionCode: form.subscriptionCode.trim(),
        contractCode: form.contractCode.trim(),
        customerCode: form.customerCode.trim() || undefined,
        customerName: form.customerName.trim(),
        planName: form.planName.trim(),
        billingCycle: form.billingCycle,
        amountVnd: Number(form.amountVnd),
        vatRatePct: Number(form.vatRatePct),
        nextRunDateUtc: form.nextRunDateUtc ? new Date(`${form.nextRunDateUtc}T00:00:00Z`).toISOString() : undefined,
        autoIssueTt78: Boolean(form.autoIssueTt78),
      })
      setCreateOpen(false)
      setForm(emptyCreateForm())
      setPage(1)
      flash(true, res?.msg || 'Đã tạo lịch định kỳ mới.')
      await loadSchedules(1, pageSize, filters)
    } catch (err) {
      flash(false, err.message)
    } finally {
      setSavingCreate(false)
    }
  }

  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: 14 }}>
      <div className="card" style={{ marginBottom: 0 }}>
        <div className="card-header" style={{ flexWrap: 'wrap', gap: 12 }}>
          <div>
            <h1 className="card-title">Thanh toán Định kỳ &amp; Tự động Xuất Hóa đơn ĐT TT78</h1>
            <div className="muted">
              Quản lý lịch thu cước theo Hợp đồng (Tháng / Quý / Năm), chống xuất trùng kỳ và tự động phát hành Hóa đơn ĐT chuẩn TT78.
            </div>
          </div>
          <div className="row" style={{ flexWrap: 'wrap', gap: 8 }}>
            <button
              type="button"
              className="btn ghost sm"
              disabled={runningDue}
              onClick={handleRunDue}
            >
              {runningDue ? 'Đang chạy kỳ cước...' : 'Chạy kỳ cước đến hạn'}
            </button>
            <button
              type="button"
              className="btn sm"
              onClick={() => { setForm(emptyCreateForm()); setCreateOpen(true) }}
            >
              + Tạo lịch định kỳ
            </button>
          </div>
        </div>
        {msg && <Flash msg={msg} onClose={() => setMsg(null)} />}
      </div>

      <VinaKpiStrip items={kpiItems} loading={loading && !summary} />

      <VinaSavedViewsBar
        appCode="minicontract"
        screenKey="subscriptions"
        apiBaseUrl="/api/v1/saved-views"
        currentFilters={filters}
        defaultViews={DEFAULT_SAVED_VIEWS}
        onApplyView={(f) => {
          setTab('schedules')
          setPage(1)
          setFilters({
            status: f?.status || '',
            cycle: f?.cycle || '',
            q: typeof f?.q === 'string' ? f.q : '',
          })
        }}
        onResetFilters={() => {
          setPage(1)
          setFilters({ status: '', cycle: '', q: '' })
        }}
      />

      <div className="tabs" role="tablist" aria-label="Phân hệ thu cước định kỳ">
        <button
          type="button"
          role="tab"
          aria-selected={tab === 'schedules'}
          className={`tab-btn ${tab === 'schedules' ? 'active' : ''}`}
          onClick={() => setTab('schedules')}
        >
          Lịch thanh toán định kỳ ({summary?.totalSchedules ?? schedulesData.totalCount})
        </button>
        <button
          type="button"
          role="tab"
          aria-selected={tab === 'runs'}
          className={`tab-btn ${tab === 'runs' ? 'active' : ''}`}
          onClick={() => setTab('runs')}
        >
          Lịch sử xuất Hóa đơn ĐT ({summary?.totalIssuedRuns ?? runsData.totalCount})
        </button>
      </div>

      {tab === 'schedules' && (
        <div className="card" style={{ marginBottom: 0 }}>
          <div className="row" style={{ flexWrap: 'wrap', gap: 10, marginBottom: 14, alignItems: 'center' }}>
            <input
              type="search"
              placeholder="Tìm mã lịch, số HĐ, khách hàng, gói dịch vụ..."
              value={filters.q}
              onChange={(e) => { setPage(1); setFilters(f => ({ ...f, q: e.target.value })) }}
              style={{ flex: '1 1 240px', minWidth: 0 }}
            />
            <select
              aria-label="Lọc trạng thái"
              value={filters.status}
              onChange={(e) => { setPage(1); setFilters(f => ({ ...f, status: e.target.value })) }}
              style={{ width: 'auto', minWidth: 150 }}
            >
              <option value="">Tất cả trạng thái</option>
              <option value="Active">Đang hoạt động (Active)</option>
              <option value="Paused">Tạm ngưng (Paused)</option>
              <option value="Cancelled">Đã hủy (Cancelled)</option>
            </select>
            <select
              aria-label="Lọc chu kỳ"
              value={filters.cycle}
              onChange={(e) => { setPage(1); setFilters(f => ({ ...f, cycle: e.target.value })) }}
              style={{ width: 'auto', minWidth: 150 }}
            >
              <option value="">Tất cả chu kỳ</option>
              <option value="Monthly">Hàng tháng (Monthly)</option>
              <option value="Quarterly">Hàng quý (Quarterly)</option>
              <option value="Yearly">Hàng năm (Yearly)</option>
            </select>
            {(filters.status || filters.cycle || filters.q) && (
              <button
                type="button"
                className="btn gray sm"
                onClick={() => { setPage(1); setFilters({ status: '', cycle: '', q: '' }) }}
              >
                Xóa lọc
              </button>
            )}
          </div>

          <div className="table-wrap">
            <table>
              <thead>
                <tr>
                  <th>Mã lịch</th>
                  <th>Số HĐ</th>
                  <th>Khách hàng</th>
                  <th>Gói dịch vụ</th>
                  <th>Chu kỳ</th>
                  <th style={{ textAlign: 'right' }}>Giá trị chưa VAT</th>
                  <th style={{ textAlign: 'right' }}>VAT</th>
                  <th>Kỳ kế tiếp</th>
                  <th>Kỳ gần nhất</th>
                  <th style={{ textAlign: 'right' }}>Đã xuất</th>
                  <th>TT78</th>
                  <th>Trạng thái</th>
                  <th>Thao tác</th>
                </tr>
              </thead>
              <tbody>
                {schedulesData.items.length === 0 ? (
                  <tr>
                    <td colSpan={13} style={{ textAlign: 'center', padding: 24 }} className="muted">
                      {loading ? 'Đang tải danh sách lịch định kỳ...' : 'Không có lịch định kỳ phù hợp bộ lọc.'}
                    </td>
                  </tr>
                ) : schedulesData.items.map((row) => (
                  <tr key={row.id}>
                    <td className="mono" style={{ fontWeight: 700, whiteSpace: 'nowrap' }}>{row.subscriptionCode}</td>
                    <td className="mono" style={{ whiteSpace: 'nowrap' }}>{row.contractCode}</td>
                    <td>
                      <div style={{ fontWeight: 600 }}>{row.customerName}</div>
                      <div className="muted" style={{ fontSize: 12 }}>{row.customerCode}</div>
                    </td>
                    <td>{row.planName}</td>
                    <td style={{ whiteSpace: 'nowrap' }}>
                      <span className="pill">{CYCLE_LABELS[row.billingCycle] || row.billingCycle}</span>
                    </td>
                    <td className="tnum" style={{ textAlign: 'right', fontWeight: 600, whiteSpace: 'nowrap' }}>
                      {fmtMoney(row.amountVnd)}
                    </td>
                    <td className="tnum" style={{ textAlign: 'right', whiteSpace: 'nowrap' }}>
                      {fmtNum(row.vatRatePct)}%
                    </td>
                    <td style={{ whiteSpace: 'nowrap' }}>{fmtDate(row.nextRunDateUtc)}</td>
                    <td className="mono" style={{ whiteSpace: 'nowrap' }}>{row.lastInvoicedPeriod || '—'}</td>
                    <td className="tnum" style={{ textAlign: 'right' }}>{fmtNum(row.issuedCount)}</td>
                    <td style={{ whiteSpace: 'nowrap' }}>
                      <span className={`badge ${row.autoIssueTt78 ? 'info' : 'secondary'}`}>
                        {row.autoIssueTt78 ? 'Tự xuất TT78' : 'Thủ công'}
                      </span>
                    </td>
                    <td><StatusBadge value={row.status} /></td>
                    <td>
                      <div className="row" style={{ gap: 6, flexWrap: 'nowrap' }}>
                        {row.status === 'Active' && (
                          <button
                            type="button"
                            className="btn gray xs"
                            disabled={busyId === row.id}
                            onClick={() => handleStatusChange(row, 'Paused')}
                          >
                            Tạm ngưng
                          </button>
                        )}
                        {row.status === 'Paused' && (
                          <button
                            type="button"
                            className="btn xs"
                            disabled={busyId === row.id}
                            onClick={() => handleStatusChange(row, 'Active')}
                          >
                            Kích hoạt lại
                          </button>
                        )}
                        {row.status !== 'Cancelled' && (
                          <button
                            type="button"
                            className="btn danger xs"
                            disabled={busyId === row.id}
                            onClick={() => handleStatusChange(row, 'Cancelled')}
                          >
                            Hủy
                          </button>
                        )}
                        <button
                          type="button"
                          className="btn ghost xs"
                          onClick={() => { setSelectedSubId(row.id); setRunsPage(1); setTab('runs') }}
                        >
                          HĐĐT
                        </button>
                      </div>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>

          <Pager
            page={page - 1}
            pageSize={pageSize}
            total={schedulesData.totalCount}
            onPage={(p0) => setPage(p0 + 1)}
            onPageSize={(ps) => { setPageSize(ps); setPage(1) }}
          />
        </div>
      )}

      {tab === 'runs' && (
        <div className="card" style={{ marginBottom: 0 }}>
          <div className="row" style={{ justifyContent: 'space-between', alignItems: 'center', flexWrap: 'wrap', gap: 10, marginBottom: 14 }}>
            <div>
              <h2 className="card-title" style={{ marginBottom: 2 }}>Lịch sử xuất Hóa đơn Điện tử TT78 theo kỳ</h2>
              <div className="muted">
                {selectedSubId
                  ? `Đang lọc theo lịch ID #${selectedSubId}`
                  : 'Toàn bộ các lần chạy kỳ cước & phát hành Hóa đơn ĐT'}
              </div>
            </div>
            <div className="row" style={{ gap: 8 }}>
              {selectedSubId && (
                <button
                  type="button"
                  className="btn gray sm"
                  onClick={() => { setSelectedSubId(null); setRunsPage(1) }}
                >
                  Xem tất cả lịch
                </button>
              )}
              <button
                type="button"
                className="btn ghost sm"
                onClick={() => loadRuns(selectedSubId, runsPage, runsPageSize)}
              >
                Làm mới
              </button>
            </div>
          </div>

          <div className="table-wrap">
            <table>
              <thead>
                <tr>
                  <th>Số Hóa đơn ĐT</th>
                  <th>Mã lịch</th>
                  <th>Kỳ cước</th>
                  <th style={{ textAlign: 'right' }}>Tiền chưa VAT</th>
                  <th style={{ textAlign: 'right' }}>Tiền VAT</th>
                  <th style={{ textAlign: 'right' }}>Tổng thanh toán</th>
                  <th>Trạng thái</th>
                  <th>Thời điểm phát hành</th>
                </tr>
              </thead>
              <tbody>
                {runsData.items.length === 0 ? (
                  <tr>
                    <td colSpan={8} style={{ textAlign: 'center', padding: 24 }} className="muted">
                      Chưa có bản ghi phát hành Hóa đơn ĐT nào.
                    </td>
                  </tr>
                ) : runsData.items.map((r) => (
                  <tr key={r.id}>
                    <td className="mono" style={{ fontWeight: 700, whiteSpace: 'nowrap' }}>{r.invoiceNo}</td>
                    <td className="mono" style={{ whiteSpace: 'nowrap' }}>{r.subscriptionCode}</td>
                    <td className="mono" style={{ whiteSpace: 'nowrap' }}>{r.periodKey}</td>
                    <td className="tnum" style={{ textAlign: 'right', whiteSpace: 'nowrap' }}>{fmtMoney(r.netAmountVnd)}</td>
                    <td className="tnum" style={{ textAlign: 'right', whiteSpace: 'nowrap' }}>{fmtMoney(r.vatAmountVnd)}</td>
                    <td className="tnum" style={{ textAlign: 'right', fontWeight: 700, whiteSpace: 'nowrap' }}>{fmtMoney(r.totalAmountVnd)}</td>
                    <td><StatusBadge value={r.status} /></td>
                    <td style={{ whiteSpace: 'nowrap' }}>{fmtDateTime(r.issuedAtUtc)}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>

          <Pager
            page={runsPage - 1}
            pageSize={runsPageSize}
            total={runsData.totalCount}
            onPage={(p0) => setRunsPage(p0 + 1)}
            onPageSize={(ps) => { setRunsPageSize(ps); setRunsPage(1) }}
          />
        </div>
      )}

      {createOpen && (
        <Modal
          title="Tạo lịch thu cước định kỳ"
          onClose={() => setCreateOpen(false)}
          footer={
            <>
              <button type="button" className="btn gray" onClick={() => setCreateOpen(false)}>Hủy</button>
              <button type="submit" form="mc-sub-create-form" className="btn" disabled={savingCreate}>
                {savingCreate ? 'Đang lưu...' : 'Lưu lịch định kỳ'}
              </button>
            </>
          }
        >
          <form id="mc-sub-create-form" onSubmit={handleCreate}>
            <div className="form-grid" style={{ gap: 12 }}>
              <div>
                <label>Mã lịch định kỳ *</label>
                <input
                  required
                  placeholder="VD: SUB-2026-005"
                  value={form.subscriptionCode}
                  onChange={e => setForm(f => ({ ...f, subscriptionCode: e.target.value }))}
                />
              </div>
              <div>
                <label>Số hợp đồng liên kết *</label>
                <input
                  required
                  placeholder="VD: HD2605-0005"
                  value={form.contractCode}
                  onChange={e => setForm(f => ({ ...f, contractCode: e.target.value }))}
                />
              </div>
              <div>
                <label>Mã khách hàng</label>
                <input
                  placeholder="VD: KH-VINATECH"
                  value={form.customerCode}
                  onChange={e => setForm(f => ({ ...f, customerCode: e.target.value }))}
                />
              </div>
              <div>
                <label>Tên khách hàng *</label>
                <input
                  required
                  placeholder="Công ty TNHH..."
                  value={form.customerName}
                  onChange={e => setForm(f => ({ ...f, customerName: e.target.value }))}
                />
              </div>
              <div style={{ gridColumn: '1 / -1' }}>
                <label>Tên gói dịch vụ / Nội dung thu cước *</label>
                <input
                  required
                  placeholder="VD: Gói eSign & Lưu trữ hợp đồng định kỳ"
                  value={form.planName}
                  onChange={e => setForm(f => ({ ...f, planName: e.target.value }))}
                />
              </div>
              <div>
                <label>Chu kỳ thanh toán *</label>
                <select
                  value={form.billingCycle}
                  onChange={e => setForm(f => ({ ...f, billingCycle: e.target.value }))}
                >
                  <option value="Monthly">Hàng tháng (Monthly)</option>
                  <option value="Quarterly">Hàng quý (Quarterly)</option>
                  <option value="Yearly">Hàng năm (Yearly)</option>
                </select>
              </div>
              <div>
                <label>Ngày chạy kỳ đầu (UTC) *</label>
                <input
                  type="date"
                  required
                  value={form.nextRunDateUtc}
                  onChange={e => setForm(f => ({ ...f, nextRunDateUtc: e.target.value }))}
                />
              </div>
              <div>
                <label>Số tiền trước VAT (VND) *</label>
                <input
                  type="number"
                  min="1"
                  step="1000"
                  required
                  value={form.amountVnd}
                  onChange={e => setForm(f => ({ ...f, amountVnd: e.target.value }))}
                />
              </div>
              <div>
                <label>Thuế suất VAT (%)</label>
                <input
                  type="number"
                  min="0"
                  max="100"
                  step="0.5"
                  value={form.vatRatePct}
                  onChange={e => setForm(f => ({ ...f, vatRatePct: e.target.value }))}
                />
              </div>
              <div style={{ gridColumn: '1 / -1', display: 'flex', alignItems: 'center', gap: 8, marginTop: 4 }}>
                <input
                  id="sub-auto-tt78"
                  type="checkbox"
                  checked={form.autoIssueTt78}
                  onChange={e => setForm(f => ({ ...f, autoIssueTt78: e.target.checked }))}
                  style={{ width: 'auto' }}
                />
                <label htmlFor="sub-auto-tt78" style={{ margin: 0, cursor: 'pointer' }}>
                  Tự động phát hành Hóa đơn Điện tử TT78 khi chạy kỳ cước đến hạn
                </label>
              </div>
            </div>
          </form>
        </Modal>
      )}
    </div>
  )
}
