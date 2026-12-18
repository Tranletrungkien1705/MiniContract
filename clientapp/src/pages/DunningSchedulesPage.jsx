import React, { useCallback, useEffect, useMemo, useState } from 'react'
import { api, exportTablePdf, exportTableXlsx, fmtDate, fmtDateTime, fmtMoney, fmtNum } from '../api'
import { Flash, Modal, Pager, StatusBadge } from '../components/UiKit'
import { VinaKpiStrip, useVinaPageExport } from '../vinacore-ui/index.js'

const POLICY_LABELS = {
  STANDARD: 'Chuẩn B2B (Ân hạn 3 ngày · 0.05%/ngày)',
  STRICT: 'Nghiêm ngặt SaaS (Ân hạn 1 ngày · 0.08%/ngày)',
  ENTERPRISE_GRACE: 'Enterprise (Ân hạn 7 ngày · 0.03%/ngày)',
}

const CHANNEL_LABELS = {
  EMAIL: 'Email tự động',
  SMS: 'SMS Brandname',
  ZALO: 'Zalo ZNS',
  MULTI: 'Đa kênh (Email + Zalo)',
}

/**
 * Bộ chỉnh sửa các mốc ngày nhắc nợ (+3/+7/+14/+30d) & tham số tính phí chậm trả.
 */
export function DunningCadenceEditor({ value, onChange, policies = [] }) {
  const [newDay, setNewDay] = useState('')
  const cadenceList = useMemo(() => {
    return String(value?.cadenceDaysCsv || '')
      .split(',')
      .map(s => Number(s.trim()))
      .filter(n => Number.isInteger(n) && n > 0)
      .sort((a, b) => a - b)
  }, [value?.cadenceDaysCsv])

  const addDay = () => {
    const n = Number(newDay)
    if (!Number.isInteger(n) || n <= 0 || n > 365) return
    const next = Array.from(new Set([...cadenceList, n])).sort((a, b) => a - b)
    onChange({ ...value, cadenceDaysCsv: next.join(',') })
    setNewDay('')
  }

  const removeDay = (d) => {
    const next = cadenceList.filter(x => x !== d)
    onChange({ ...value, cadenceDaysCsv: next.join(',') })
  }

  const applyPolicyPreset = (code) => {
    const matched = policies.find(p => p.code === code)
    if (!matched) {
      onChange({ ...value, policyCode: code })
      return
    }
    onChange({
      ...value,
      policyCode: matched.code,
      gracePeriodDays: matched.gracePeriodDays,
      dailyLateFeePct: matched.dailyLateFeePct,
      flatLateFeeVnd: matched.flatLateFeeVnd,
      maxLateFeePct: matched.maxLateFeePct,
    })
  }

  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: 12 }}>
      <div className="form-grid" style={{ marginBottom: 0 }}>
        <div>
          <label>Chính sách nhắc nợ (DunningPolicy)</label>
          <select value={value.policyCode || 'STANDARD'} onChange={e => applyPolicyPreset(e.target.value)}>
            <option value="STANDARD">{POLICY_LABELS.STANDARD}</option>
            <option value="STRICT">{POLICY_LABELS.STRICT}</option>
            <option value="ENTERPRISE_GRACE">{POLICY_LABELS.ENTERPRISE_GRACE}</option>
          </select>
        </div>
        <div>
          <label>Kênh nhắc nợ</label>
          <select value={value.channel || 'EMAIL'} onChange={e => onChange({ ...value, channel: e.target.value })}>
            <option value="EMAIL">{CHANNEL_LABELS.EMAIL}</option>
            <option value="ZALO">{CHANNEL_LABELS.ZALO}</option>
            <option value="SMS">{CHANNEL_LABELS.SMS}</option>
            <option value="MULTI">{CHANNEL_LABELS.MULTI}</option>
          </select>
        </div>
      </div>

      <div>
        <label>Mốc ngày quá hạn gửi nhắc (Cadence Days)</label>
        <div className="row" style={{ gap: 6, flexWrap: 'wrap', marginBottom: 8 }}>
          {cadenceList.map(d => (
            <span key={d} className="pill" style={{ gap: 6 }}>
              <b>+{d} ngày</b>
              <button
                type="button"
                className="btn xs gray"
                style={{ padding: '0 5px', minWidth: 20 }}
                onClick={() => removeDay(d)}
                aria-label={`Xóa mốc +${d} ngày`}
              >
                ×
              </button>
            </span>
          ))}
          {cadenceList.length === 0 && <span className="muted">Chưa có mốc ngày nào</span>}
        </div>
        <div className="row" style={{ gap: 6 }}>
          <input
            type="number"
            min="1"
            max="365"
            placeholder="Thêm mốc ngày (VD: 45)"
            value={newDay}
            onChange={e => setNewDay(e.target.value)}
            style={{ maxWidth: 200 }}
          />
          <button type="button" className="btn ghost sm" onClick={addDay}>+ Thêm mốc</button>
        </div>
      </div>

      <div className="form-grid" style={{ marginBottom: 0 }}>
        <div>
          <label>Số ngày ân hạn (Grace Period)</label>
          <input
            type="number"
            min="0"
            max="90"
            value={value.gracePeriodDays}
            onChange={e => onChange({ ...value, gracePeriodDays: Number(e.target.value) || 0 })}
          />
        </div>
        <div>
          <label>Lãi phạt theo ngày (%/ngày)</label>
          <input
            type="number"
            min="0"
            max="5"
            step="0.01"
            value={value.dailyLateFeePct}
            onChange={e => onChange({ ...value, dailyLateFeePct: Number(e.target.value) || 0 })}
          />
        </div>
        <div>
          <label>Phí phạt cố định (VND)</label>
          <input
            type="number"
            min="0"
            step="10000"
            value={value.flatLateFeeVnd}
            onChange={e => onChange({ ...value, flatLateFeeVnd: Number(e.target.value) || 0 })}
          />
        </div>
        <div>
          <label>Trần phí phạt tối đa (%)</label>
          <input
            type="number"
            min="0"
            max="100"
            step="0.5"
            value={value.maxLateFeePct}
            onChange={e => onChange({ ...value, maxLateFeePct: Number(e.target.value) || 0 })}
          />
        </div>
      </div>
    </div>
  )
}

/**
 * Nút tạm dừng / mở lại nhắc nợ trên từng Hợp đồng hoặc Hóa đơn quá hạn.
 */
export function PauseDunningToggle({ target, busy, onToggle }) {
  const isPaused = Boolean(target?.isPaused)
  return (
    <button
      type="button"
      className={`btn xs ${isPaused ? 'success' : 'warning'}`}
      disabled={busy}
      onClick={() => onToggle(target, !isPaused)}
      title={isPaused ? 'Mở lại luồng nhắc nợ tự động' : 'Tạm dừng nhắc nợ (đang đối soát/tranh chấp)'}
    >
      {busy ? 'Đang xử lý...' : (isPaused ? 'Mở lại nhắc nợ' : 'Tạm dừng nhắc nợ')}
    </button>
  )
}

/**
 * Ngăn trượt xem lịch sử nhắc nợ chi tiết của một đối tượng (Hợp đồng / Hóa đơn).
 */
export function ChaseHistoryDrawer({ open, target, logs, loading, onClose }) {
  if (!open) return null
  return (
    <div className="drawer-bg" onClick={onClose}>
      <div className="drawer wide" onClick={e => e.stopPropagation()}>
        <div className="drawer-head">
          <div>
            <h2 className="drawer-title">
              Lịch sử nhắc nợ — {target?.targetCode || 'Tất cả'}
            </h2>
            <div className="drawer-sub">
              {target ? `${target.targetType} · ${target.customerName}` : 'Nhật ký thực thi & tính phí chậm trả'}
            </div>
          </div>
          <button type="button" className="btn gray sm" onClick={onClose}>Đóng</button>
        </div>
        <div className="drawer-body">
          {loading ? (
            <div className="muted">Đang tải lịch sử nhắc nợ...</div>
          ) : logs.length === 0 ? (
            <div className="muted">Chưa có nhật ký nhắc nợ nào cho mục này.</div>
          ) : (
            <div style={{ display: 'flex', flexDirection: 'column', gap: 10 }}>
              {logs.map(l => (
                <div key={l.id} className="card" style={{ marginBottom: 0, padding: 12 }}>
                  <div className="row" style={{ justifyContent: 'space-between', marginBottom: 6 }}>
                    <div className="row" style={{ gap: 6 }}>
                      <StatusBadge value={l.status} />
                      <span className="mono" style={{ fontWeight: 700 }}>{l.scheduleCode || 'SYSTEM'}</span>
                      {l.cadenceDay > 0 && <span className="pill">Mốc +{l.cadenceDay} ngày</span>}
                    </div>
                    <span className="muted" style={{ fontSize: 12 }}>{fmtDateTime(l.executedAtUtc)}</span>
                  </div>
                  <div style={{ fontSize: 13, marginBottom: 6 }}>{l.message}</div>
                  <div className="row" style={{ gap: 14, fontSize: 12 }} >
                    <span>Gốc: <b>{fmtMoney(l.principalVnd)}</b></span>
                    <span>Phí chậm trả: <b style={{ color: 'var(--warn)' }}>{fmtMoney(l.lateFeeVnd)}</b></span>
                    <span>Tổng thu: <b style={{ color: 'var(--brand)' }}>{fmtMoney(l.totalDueVnd)}</b></span>
                    <span className="muted">Kênh: {l.channel}</span>
                  </div>
                </div>
              ))}
            </div>
          )}
        </div>
      </div>
    </div>
  )
}

function emptyScheduleForm() {
  return {
    id: null,
    scheduleCode: '',
    name: '',
    policyCode: 'STANDARD',
    cadenceDaysCsv: '3,7,14,30',
    gracePeriodDays: 3,
    dailyLateFeePct: 0.05,
    flatLateFeeVnd: 0,
    maxLateFeePct: 8,
    channel: 'EMAIL',
    subjectTemplate: '[VinaCore] Nhắc thanh toán quá hạn {{TargetCode}}',
    bodyTemplate: 'Kính gửi {{CustomerName}}, khoản công nợ {{TargetCode}} đã quá hạn {{DaysOverdue}} ngày. Tổng phải thu: {{TotalDueVnd}}.',
    isActive: true,
  }
}

export default function DunningSchedulesPage() {
  const [tab, setTab] = useState('schedules')
  const [q, setQ] = useState('')
  const [page, setPage] = useState(1)
  const [pageSize, setPageSize] = useState(15)
  const [schedData, setSchedData] = useState({ totalCount: 0, summary: null, policies: [], items: [] })
  const [overdue, setOverdue] = useState([])
  const [logsData, setLogsData] = useState({ totalCount: 0, items: [] })
  const [logsPage, setLogsPage] = useState(1)
  const [logsPageSize, setLogsPageSize] = useState(20)
  const [previewResult, setPreviewResult] = useState(null)

  const [loading, setLoading] = useState(false)
  const [previewBusy, setPreviewBusy] = useState(false)
  const [pauseBusyKey, setPauseBusyKey] = useState('')
  const [msg, setMsg] = useState(null)

  const [modalOpen, setModalOpen] = useState(false)
  const [saving, setSaving] = useState(false)
  const [form, setForm] = useState(emptyScheduleForm)

  const [drawerOpen, setDrawerOpen] = useState(false)
  const [drawerTarget, setDrawerTarget] = useState(null)
  const [drawerLogs, setDrawerLogs] = useState([])
  const [drawerLoading, setDrawerLoading] = useState(false)

  const flash = (ok, text) => {
    setMsg({ ok, text })
    if (ok) setTimeout(() => setMsg(null), 5000)
  }

  const loadAll = useCallback(async (p = page, ps = pageSize, kw = q, lp = logsPage, lps = logsPageSize) => {
    setLoading(true)
    try {
      const [sRes, oRes, lRes] = await Promise.all([
        api.dunningSchedules({ q: kw || undefined, page: p, pageSize: ps }),
        api.dunningOverdue(),
        api.dunningLogs({ q: kw || undefined, page: lp, pageSize: lps }),
      ])
      setSchedData({
        totalCount: sRes?.totalCount ?? 0,
        summary: sRes?.summary || null,
        policies: Array.isArray(sRes?.policies) ? sRes.policies : [],
        items: Array.isArray(sRes?.items) ? sRes.items : [],
      })
      setOverdue(Array.isArray(oRes?.items) ? oRes.items : [])
      setLogsData({
        totalCount: lRes?.totalCount ?? 0,
        items: Array.isArray(lRes?.items) ? lRes.items : [],
      })
    } catch (e) {
      flash(false, e.message)
    } finally {
      setLoading(false)
    }
  }, [page, pageSize, q, logsPage, logsPageSize])

  useEffect(() => {
    loadAll(page, pageSize, q, logsPage, logsPageSize)
  }, [page, pageSize, q, logsPage, logsPageSize, loadAll])

  const summary = schedData.summary
  const kpiItems = useMemo(() => ([
    {
      key: 'sched',
      label: 'Lịch nhắc nợ đang bật',
      value: `${summary?.activeSchedules ?? 0}/${summary?.totalSchedules ?? 0}`,
      tone: 'brand',
      subtext: 'Cadence +3/+7/+14/+30d',
      onClick: () => setTab('schedules'),
    },
    {
      key: 'overdue',
      label: 'HĐ / Hóa đơn quá hạn',
      value: summary?.overdueTargetsCount ?? overdue.length,
      tone: (summary?.overdueTargetsCount ?? 0) > 0 ? 'warning' : 'success',
      subtext: 'Cần theo dõi & thu hồi',
      onClick: () => setTab('overdue'),
    },
    {
      key: 'principal',
      label: 'Dư nợ gốc quá hạn',
      value: fmtMoney(summary?.totalPrincipalOverdueVnd ?? 0),
      tone: 'info',
      subtext: 'Tổng công nợ chưa thu',
    },
    {
      key: 'latefee',
      label: 'Phí chậm trả dự kiến',
      value: fmtMoney(summary?.totalAccruedLateFeeVnd ?? 0),
      tone: 'danger',
      subtext: `${summary?.pausedTargetsCount ?? 0} mục đang tạm dừng`,
    },
    {
      key: 'logs',
      label: 'Nhật ký thực thi',
      value: summary?.totalLogsCount ?? logsData.totalCount,
      tone: 'success',
      subtext: 'Email / Zalo / Audit',
      onClick: () => setTab('logs'),
    },
  ]), [summary, overdue.length, logsData.totalCount])

  const buildExportPayload = () => {
    if (tab === 'overdue') {
      return {
        title: 'Danh sách Công nợ Hợp đồng & Hóa đơn Quá hạn',
        subtitle: `Tổng ${overdue.length} khoản quá hạn`,
        fileName: 'CongNoQuaHan_NhacNo',
        columns: [
          { key: 'targetType', label: 'Loại' },
          { key: 'targetCode', label: 'Mã chứng từ' },
          { key: 'customerName', label: 'Khách hàng' },
          { key: 'dueDateUtc', label: 'Hạn thanh toán' },
          { key: 'daysOverdue', label: 'Số ngày quá hạn' },
          { key: 'principalVnd', label: 'Nợ gốc (VND)' },
          { key: 'lateFeeVnd', label: 'Phí chậm trả (VND)' },
          { key: 'totalDueVnd', label: 'Tổng phải thu (VND)' },
          { key: 'isPaused', label: 'Tạm dừng' },
        ],
        rows: overdue,
      }
    }
    if (tab === 'logs') {
      return {
        title: 'Nhật ký Thực thi Nhắc nợ Tự động',
        subtitle: `Tổng ${logsData.totalCount} bản ghi`,
        fileName: 'NhatKyNhacNo',
        columns: [
          { key: 'scheduleCode', label: 'Mã lịch' },
          { key: 'targetType', label: 'Loại' },
          { key: 'targetCode', label: 'Mã chứng từ' },
          { key: 'customerName', label: 'Khách hàng' },
          { key: 'daysOverdue', label: 'Ngày quá hạn' },
          { key: 'lateFeeVnd', label: 'Phí chậm trả' },
          { key: 'totalDueVnd', label: 'Tổng thu' },
          { key: 'status', label: 'Trạng thái' },
          { key: 'executedAtUtc', label: 'Thời điểm' },
        ],
        rows: logsData.items,
      }
    }
    return {
      title: 'Cấu hình Lịch Nhắc nợ Tự động (Dunning Schedules)',
      subtitle: `Tổng ${schedData.totalCount} lịch nhắc nợ`,
      fileName: 'LichNhacNoTuDong',
      columns: [
        { key: 'scheduleCode', label: 'Mã lịch' },
        { key: 'name', label: 'Tên lịch nhắc nợ' },
        { key: 'policyCode', label: 'Chính sách' },
        { key: 'cadenceDaysCsv', label: 'Mốc ngày' },
        { key: 'gracePeriodDays', label: 'Ân hạn (ngày)' },
        { key: 'dailyLateFeePct', label: 'Phí %/ngày' },
        { key: 'maxLateFeePct', label: 'Trần phí (%)' },
        { key: 'channel', label: 'Kênh gửi' },
        { key: 'isActive', label: 'Hoạt động' },
      ],
      rows: schedData.items,
    }
  }

  useVinaPageExport({
    title: 'Nhắc nợ tự động & Công nợ quá hạn',
    onExcel: () => exportTableXlsx(buildExportPayload()),
    onPdf: () => exportTablePdf(buildExportPayload()),
  }, [tab, schedData, overdue, logsData])

  const handleRunPreview = async (commit = false) => {
    setPreviewBusy(true)
    try {
      const res = await api.runDunningPreview({ commit, includeAllOverdue: true })
      setPreviewResult(res?.result || null)
      flash(true, res?.msg || (commit ? 'Đã thực thi gửi nhắc nợ.' : 'Đã chạy xem trước nhắc nợ.'))
      if (commit) await loadAll(page, pageSize, q, 1, logsPageSize)
    } catch (e) {
      flash(false, e.message)
    } finally {
      setPreviewBusy(false)
    }
  }

  const handleTogglePause = async (target, nextPaused) => {
    const key = `${target.targetType}-${target.targetId}`
    setPauseBusyKey(key)
    try {
      const payload = {
        isPaused: nextPaused,
        reason: nextPaused ? 'Tạm dừng nhắc nợ để đối soát công nợ' : 'Mở lại luồng nhắc nợ tự động',
      }
      const res = target.targetType === 'CONTRACT'
        ? await api.pauseContractDunning(target.targetId, payload)
        : await api.pauseInvoiceDunning(target.targetId, payload)
      flash(true, res?.msg || 'Đã cập nhật trạng thái tạm dừng nhắc nợ.')
      await loadAll(page, pageSize, q, logsPage, logsPageSize)
    } catch (e) {
      flash(false, e.message)
    } finally {
      setPauseBusyKey('')
    }
  }

  const openTargetHistory = async (target) => {
    setDrawerTarget(target)
    setDrawerOpen(true)
    setDrawerLoading(true)
    try {
      const res = await api.dunningLogs({
        targetType: target.targetType,
        targetId: target.targetId,
        page: 1,
        pageSize: 50,
      })
      setDrawerLogs(Array.isArray(res?.items) ? res.items : [])
    } catch (e) {
      flash(false, e.message)
      setDrawerLogs([])
    } finally {
      setDrawerLoading(false)
    }
  }

  const saveSchedule = async (e) => {
    e.preventDefault()
    setSaving(true)
    try {
      const payload = {
        scheduleCode: form.scheduleCode.trim(),
        name: form.name.trim(),
        policyCode: form.policyCode,
        cadenceDaysCsv: form.cadenceDaysCsv,
        gracePeriodDays: Number(form.gracePeriodDays) || 0,
        dailyLateFeePct: Number(form.dailyLateFeePct) || 0,
        flatLateFeeVnd: Number(form.flatLateFeeVnd) || 0,
        maxLateFeePct: Number(form.maxLateFeePct) || 0,
        channel: form.channel,
        subjectTemplate: form.subjectTemplate,
        bodyTemplate: form.bodyTemplate,
        isActive: Boolean(form.isActive),
      }
      const res = form.id
        ? await api.updateDunningSchedule(form.id, payload)
        : await api.createDunningSchedule(payload)
      setModalOpen(false)
      flash(true, res?.msg || 'Đã lưu lịch nhắc nợ.')
      await loadAll(1, pageSize, q, logsPage, logsPageSize)
      setPage(1)
    } catch (err) {
      flash(false, err.message)
    } finally {
      setSaving(false)
    }
  }

  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: 14 }}>
      <div className="card" style={{ marginBottom: 0 }}>
        <div className="card-header" style={{ flexWrap: 'wrap', gap: 12 }}>
          <div>
            <h1 className="card-title">Nhắc nợ Tự động &amp; Quản lý Quá hạn (Automated Dunning)</h1>
            <div className="muted">
              Cấu hình lịch nhắc nợ đa mốc (+3/+7/+14/+30 ngày), tính phí chậm trả minh bạch và tạm dừng theo Hợp đồng/Hóa đơn.
            </div>
          </div>
          <div className="row" style={{ flexWrap: 'wrap', gap: 8 }}>
            <button type="button" className="btn ghost sm" disabled={previewBusy} onClick={() => handleRunPreview(false)}>
              {previewBusy ? 'Đang tính toán...' : 'Xem trước nhắc nợ (Preview)'}
            </button>
            <button type="button" className="btn warning sm" disabled={previewBusy} onClick={() => handleRunPreview(true)}>
              Chạy &amp; Gửi nhắc nợ ngay
            </button>
            <button
              type="button"
              className="btn sm"
              onClick={() => { setForm(emptyScheduleForm()); setModalOpen(true) }}
            >
              + Tạo lịch nhắc nợ
            </button>
          </div>
        </div>
        {msg && <Flash msg={msg} onClose={() => setMsg(null)} />}
      </div>

      <VinaKpiStrip items={kpiItems} loading={loading && !summary} />

      {previewResult && (
        <div className="card" style={{ marginBottom: 0, background: '#fffbeb', borderColor: '#fde68a' }}>
          <div className="row" style={{ justifyContent: 'space-between', marginBottom: 10 }}>
            <div>
              <b>Kết quả {previewResult.committed ? 'Thực thi' : 'Xem trước'} ({previewResult.scheduleCode})</b>
              <div className="muted">
                Ứng viên: {previewResult.candidateCount} · Đủ điều kiện gửi: {previewResult.actionableCount} · Tạm dừng bỏ qua: {previewResult.pausedSkippedCount} · Tổng phí chậm trả: <b>{fmtMoney(previewResult.totalLateFeeVnd)}</b>
              </div>
            </div>
            <button type="button" className="btn gray xs" onClick={() => setPreviewResult(null)}>Ẩn kết quả</button>
          </div>
          {previewResult.items?.length > 0 && (
            <div className="table-wrap">
              <table>
                <thead>
                  <tr>
                    <th>Loại</th>
                    <th>Mã chứng từ</th>
                    <th>Khách hàng</th>
                    <th className="right">Quá hạn</th>
                    <th className="right">Nợ gốc</th>
                    <th className="right">Phí chậm trả</th>
                    <th className="right">Tổng thu</th>
                    <th>Trạng thái</th>
                    <th>Ghi chú</th>
                  </tr>
                </thead>
                <tbody>
                  {previewResult.items.map((it, idx) => (
                    <tr key={`${it.targetType}-${it.targetId}-${idx}`}>
                      <td><span className="pill">{it.targetType}</span></td>
                      <td className="mono"><b>{it.targetCode}</b></td>
                      <td>{it.customerName}</td>
                      <td className="right tnum">+{it.daysOverdue} ngày</td>
                      <td className="right tnum">{fmtMoney(it.principalVnd)}</td>
                      <td className="right tnum" style={{ color: 'var(--warn)', fontWeight: 600 }}>{fmtMoney(it.lateFeeVnd)}</td>
                      <td className="right tnum" style={{ fontWeight: 700 }}>{fmtMoney(it.totalDueVnd)}</td>
                      <td><StatusBadge value={it.action} /></td>
                      <td className="muted">{it.reason}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          )}
        </div>
      )}

      <div className="tabs" role="tablist" aria-label="Phân hệ nhắc nợ quá hạn">
        <button type="button" role="tab" aria-selected={tab === 'schedules'} className={`tab-btn ${tab === 'schedules' ? 'active' : ''}`} onClick={() => setTab('schedules')}>
          Lịch &amp; Chính sách nhắc nợ ({schedData.totalCount})
        </button>
        <button type="button" role="tab" aria-selected={tab === 'overdue'} className={`tab-btn ${tab === 'overdue' ? 'active' : ''}`} onClick={() => setTab('overdue')}>
          Công nợ quá hạn &amp; Tạm dừng ({overdue.length})
        </button>
        <button type="button" role="tab" aria-selected={tab === 'logs'} className={`tab-btn ${tab === 'logs' ? 'active' : ''}`} onClick={() => setTab('logs')}>
          Nhật ký thực thi ({logsData.totalCount})
        </button>
      </div>

      {tab === 'schedules' && (
        <div className="card" style={{ marginBottom: 0 }}>
          <div className="row" style={{ gap: 10, marginBottom: 12 }}>
            <input
              type="search"
              placeholder="Tìm mã lịch, tên chính sách nhắc nợ..."
              value={q}
              onChange={e => { setPage(1); setQ(e.target.value) }}
              style={{ flex: '1 1 240px', minWidth: 0 }}
            />
          </div>
          <div className="table-wrap">
            <table>
              <thead>
                <tr>
                  <th>Mã lịch</th>
                  <th>Tên cấu hình nhắc nợ</th>
                  <th>Chính sách</th>
                  <th>Mốc ngày quá hạn</th>
                  <th className="right">Ân hạn</th>
                  <th className="right">Phí %/ngày</th>
                  <th className="right">Trần %</th>
                  <th>Kênh</th>
                  <th>Trạng thái</th>
                  <th>Thao tác</th>
                </tr>
              </thead>
              <tbody>
                {schedData.items.length === 0 ? (
                  <tr><td colSpan={10} className="center muted">Chưa có lịch nhắc nợ nào.</td></tr>
                ) : schedData.items.map(s => (
                  <tr key={s.id}>
                    <td className="mono" style={{ fontWeight: 700 }}>{s.scheduleCode}</td>
                    <td><b>{s.name}</b></td>
                    <td><span className="pill">{s.policyCode}</span></td>
                    <td className="mono">
                      {String(s.cadenceDaysCsv || '').split(',').filter(Boolean).map(d => `+${d}d`).join(' · ')}
                    </td>
                    <td className="right tnum">{s.gracePeriodDays} ngày</td>
                    <td className="right tnum">{fmtNum(s.dailyLateFeePct)}%</td>
                    <td className="right tnum">{fmtNum(s.maxLateFeePct)}%</td>
                    <td>{CHANNEL_LABELS[s.channel] || s.channel}</td>
                    <td><StatusBadge value={s.isActive} /></td>
                    <td>
                      <button
                        type="button"
                        className="btn ghost xs"
                        onClick={() => { setForm({ ...s }); setModalOpen(true) }}
                      >
                        Chỉnh sửa
                      </button>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
          <Pager
            page={page - 1}
            pageSize={pageSize}
            total={schedData.totalCount}
            onPage={p0 => setPage(p0 + 1)}
            onPageSize={ps => { setPageSize(ps); setPage(1) }}
          />
        </div>
      )}

      {tab === 'overdue' && (
        <div className="card" style={{ marginBottom: 0 }}>
          <div className="table-wrap">
            <table>
              <thead>
                <tr>
                  <th>Loại</th>
                  <th>Mã chứng từ</th>
                  <th>Khách hàng</th>
                  <th>Hạn TT</th>
                  <th className="right">Quá hạn</th>
                  <th className="right">Nợ gốc</th>
                  <th className="right">Phí chậm trả</th>
                  <th className="right">Tổng phải thu</th>
                  <th>Trạng thái</th>
                  <th>Thao tác</th>
                </tr>
              </thead>
              <tbody>
                {overdue.length === 0 ? (
                  <tr><td colSpan={10} className="center muted">Không có hợp đồng hay hóa đơn quá hạn.</td></tr>
                ) : overdue.map(t => {
                  const key = `${t.targetType}-${t.targetId}`
                  return (
                    <tr key={key}>
                      <td><span className="pill">{t.targetType}</span></td>
                      <td className="mono" style={{ fontWeight: 700 }}>{t.targetCode}</td>
                      <td>
                        <div><b>{t.customerName}</b></div>
                        <div className="muted" style={{ fontSize: 11.5 }}>{t.customerEmail}</div>
                      </td>
                      <td>{fmtDate(t.dueDateUtc)}</td>
                      <td className="right tnum" style={{ color: 'var(--err)', fontWeight: 700 }}>+{t.daysOverdue} ngày</td>
                      <td className="right tnum">{fmtMoney(t.principalVnd)}</td>
                      <td className="right tnum" style={{ color: 'var(--warn)', fontWeight: 600 }}>{fmtMoney(t.lateFeeVnd)}</td>
                      <td className="right tnum" style={{ fontWeight: 700 }}>{fmtMoney(t.totalDueVnd)}</td>
                      <td>
                        {t.isPaused ? <StatusBadge value="PAUSED" /> : <StatusBadge value="ACTIVE" />}
                        {t.pauseReason && <div className="muted" style={{ fontSize: 11 }}>{t.pauseReason}</div>}
                      </td>
                      <td>
                        <div className="row" style={{ gap: 6, flexWrap: 'nowrap' }}>
                          <PauseDunningToggle
                            target={t}
                            busy={pauseBusyKey === key}
                            onToggle={handleTogglePause}
                          />
                          <button type="button" className="btn ghost xs" onClick={() => openTargetHistory(t)}>
                            Lịch sử
                          </button>
                        </div>
                      </td>
                    </tr>
                  )
                })}
              </tbody>
            </table>
          </div>
        </div>
      )}

      {tab === 'logs' && (
        <div className="card" style={{ marginBottom: 0 }}>
          <div className="table-wrap">
            <table>
              <thead>
                <tr>
                  <th>Thời điểm</th>
                  <th>Mã lịch</th>
                  <th>Loại</th>
                  <th>Mã chứng từ</th>
                  <th>Khách hàng</th>
                  <th className="right">Phí chậm trả</th>
                  <th className="right">Tổng thu</th>
                  <th>Kênh</th>
                  <th>Trạng thái</th>
                  <th>Nội dung</th>
                </tr>
              </thead>
              <tbody>
                {logsData.items.length === 0 ? (
                  <tr><td colSpan={10} className="center muted">Chưa có nhật ký nhắc nợ nào.</td></tr>
                ) : logsData.items.map(l => (
                  <tr key={l.id}>
                    <td style={{ whiteSpace: 'nowrap' }}>{fmtDateTime(l.executedAtUtc)}</td>
                    <td className="mono">{l.scheduleCode}</td>
                    <td><span className="pill">{l.targetType}</span></td>
                    <td className="mono" style={{ fontWeight: 700 }}>{l.targetCode}</td>
                    <td>{l.customerName}</td>
                    <td className="right tnum">{fmtMoney(l.lateFeeVnd)}</td>
                    <td className="right tnum" style={{ fontWeight: 700 }}>{fmtMoney(l.totalDueVnd)}</td>
                    <td>{l.channel}</td>
                    <td><StatusBadge value={l.status} /></td>
                    <td className="muted">{l.message}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
          <Pager
            page={logsPage - 1}
            pageSize={logsPageSize}
            total={logsData.totalCount}
            onPage={p0 => setLogsPage(p0 + 1)}
            onPageSize={ps => { setLogsPageSize(ps); setLogsPage(1) }}
          />
        </div>
      )}

      {modalOpen && (
        <Modal
          title={form.id ? `Cập nhật lịch nhắc nợ ${form.scheduleCode}` : 'Tạo lịch nhắc nợ tự động'}
          size="wide"
          onClose={() => setModalOpen(false)}
          footer={
            <>
              <button type="button" className="btn gray" onClick={() => setModalOpen(false)}>Hủy</button>
              <button type="submit" form="mc-dunning-form" className="btn" disabled={saving}>
                {saving ? 'Đang lưu...' : 'Lưu lịch nhắc nợ'}
              </button>
            </>
          }
        >
          <form id="mc-dunning-form" onSubmit={saveSchedule}>
            <div className="form-grid" style={{ marginBottom: 12 }}>
              <div>
                <label>Mã lịch nhắc nợ *</label>
                <input
                  required
                  disabled={Boolean(form.id)}
                  placeholder="VD: DUN-B2B-2026"
                  value={form.scheduleCode}
                  onChange={e => setForm(f => ({ ...f, scheduleCode: e.target.value }))}
                />
              </div>
              <div>
                <label>Tên lịch nhắc nợ *</label>
                <input
                  required
                  placeholder="VD: Nhắc nợ B2B +3/+7/+14/+30d"
                  value={form.name}
                  onChange={e => setForm(f => ({ ...f, name: e.target.value }))}
                />
              </div>
            </div>

            <DunningCadenceEditor
              value={form}
              onChange={setForm}
              policies={schedData.policies}
            />

            <div className="form-grid" style={{ marginTop: 12 }}>
              <div style={{ gridColumn: '1 / -1' }}>
                <label>Tiêu đề thông báo</label>
                <input value={form.subjectTemplate} onChange={e => setForm(f => ({ ...f, subjectTemplate: e.target.value }))} />
              </div>
              <div style={{ gridColumn: '1 / -1' }}>
                <label>Mẫu nội dung nhắc nợ</label>
                <textarea rows={3} value={form.bodyTemplate} onChange={e => setForm(f => ({ ...f, bodyTemplate: e.target.value }))} />
              </div>
              <div style={{ display: 'flex', alignItems: 'center', gap: 8 }}>
                <input
                  id="dun-active"
                  type="checkbox"
                  checked={Boolean(form.isActive)}
                  onChange={e => setForm(f => ({ ...f, isActive: e.target.checked }))}
                />
                <label htmlFor="dun-active" style={{ margin: 0 }}>Kích hoạt lịch nhắc nợ tự động</label>
              </div>
            </div>
          </form>
        </Modal>
      )}

      <ChaseHistoryDrawer
        open={drawerOpen}
        target={drawerTarget}
        logs={drawerLogs}
        loading={drawerLoading}
        onClose={() => setDrawerOpen(false)}
      />
    </div>
  )
}
