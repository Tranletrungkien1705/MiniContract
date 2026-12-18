import React, { useCallback, useEffect, useMemo, useState } from 'react'
import { api, exportTablePdf, exportTableXlsx, fmtDateTime, fmtNum } from '../api'
import { Flash, Modal, Pager, StatusBadge } from '../components/UiKit'
import { VinaKpiStrip, useVinaPageExport } from '../vinacore-ui/index.js'

/**
 * Trình xem JSON Payload & chữ ký HMAC-SHA256 kèm nút sao chép nhanh.
 */
export function PayloadJsonViewer({ payloadJson, hmacSignature, eventId, targetUrl }) {
  const [copied, setCopied] = useState(false)
  const prettyJson = useMemo(() => {
    if (!payloadJson) return '{}'
    try {
      return JSON.stringify(JSON.parse(payloadJson), null, 2)
    } catch {
      return String(payloadJson)
    }
  }, [payloadJson])

  const copyText = async () => {
    try {
      await navigator.clipboard.writeText(prettyJson)
      setCopied(true)
      setTimeout(() => setCopied(false), 1800)
    } catch {
      setCopied(false)
    }
  }

  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: 10 }}>
      <div className="dl" style={{ marginBottom: 0 }}>
        <div className="dl-item">
          <span className="k">Event ID</span>
          <span className="v mono">{eventId || '—'}</span>
        </div>
        <div className="dl-item">
          <span className="k">Target URL</span>
          <span className="v mono" style={{ fontSize: 12 }}>{targetUrl || '—'}</span>
        </div>
        <div className="dl-item" style={{ gridColumn: '1 / -1' }}>
          <span className="k">X-VinaCore-Signature (HMAC-SHA256)</span>
          <span className="v mono" style={{ fontSize: 12, color: 'var(--brand)' }}>{hmacSignature || '—'}</span>
        </div>
      </div>

      <div>
        <div className="row" style={{ justifyContent: 'space-between', marginBottom: 6 }}>
          <label style={{ margin: 0 }}>Payload JSON</label>
          <button type="button" className="btn ghost xs" onClick={copyText}>
            {copied ? 'Đã sao chép' : 'Sao chép JSON'}
          </button>
        </div>
        <pre
          className="mono"
          style={{
            margin: 0,
            padding: 12,
            borderRadius: 8,
            background: '#0f172a',
            color: '#e2e8f0',
            fontSize: 12,
            overflowX: 'auto',
            maxHeight: 280,
          }}
        >
          {prettyJson}
        </pre>
      </div>
    </div>
  )
}

/**
 * Nút gửi lại (Replay) một sự kiện Webhook từ lịch sử giao nhận hoặc DLQ.
 */
export function WebhookReplayButton({ id, busy, onReplay, label = 'Replay' }) {
  return (
    <button
      type="button"
      className="btn xs"
      disabled={busy}
      onClick={() => onReplay(id)}
    >
      {busy ? 'Đang gửi...' : label}
    </button>
  )
}

/**
 * Thanh thao tác Replay hàng loạt cho các mục đang chọn trong Dead Letter Queue.
 */
export function BulkReplayBar({ selectedIds = [], busy, onReplayBatch, onClear }) {
  if (!selectedIds || selectedIds.length === 0) return null
  return (
    <div
      className="card"
      style={{
        marginBottom: 0,
        padding: '10px 14px',
        background: '#ecfdf5',
        borderColor: '#a7f3d0',
        display: 'flex',
        alignItems: 'center',
        justifyContent: 'space-between',
        flexWrap: 'wrap',
        gap: 10,
      }}
    >
      <span>
        Đã chọn <b>{selectedIds.length}</b> sự kiện DLQ để gửi lại hàng loạt
      </span>
      <div className="row" style={{ gap: 8 }}>
        <button type="button" className="btn gray xs" onClick={onClear}>Bỏ chọn</button>
        <button type="button" className="btn xs" disabled={busy} onClick={() => onReplayBatch(selectedIds)}>
          {busy ? 'Đang replay hàng loạt...' : `Replay ${selectedIds.length} mục đã chọn`}
        </button>
      </div>
    </div>
  )
}

/**
 * Ngăn trượt kiểm tra chi tiết giao nhận Webhook / DLQ & thực thi Replay.
 */
export function WebhookDeliveryDrawer({ open, item, busy, onClose, onReplay }) {
  if (!open || !item) return null
  const replayId = item.deliveryAttemptId || item.id
  return (
    <div className="drawer-bg" onClick={onClose}>
      <div className="drawer wide" onClick={e => e.stopPropagation()}>
        <div className="drawer-head">
          <div>
            <h2 className="drawer-title">Chi tiết Webhook — {item.eventType}</h2>
            <div className="drawer-sub">{item.endpointCode} · {fmtDateTime(item.attemptedAtUtc || item.quarantinedAtUtc)}</div>
          </div>
          <button type="button" className="btn gray sm" onClick={onClose}>Đóng</button>
        </div>
        <div className="drawer-body" style={{ display: 'flex', flexDirection: 'column', gap: 12 }}>
          <div className="row" style={{ gap: 8 }}>
            <StatusBadge value={item.status} />
            <span className="pill">HTTP {item.httpStatusCode ?? item.lastHttpStatusCode ?? 0}</span>
            {item.latencyMs !== undefined && <span className="pill">{item.latencyMs} ms</span>}
          </div>

          {(item.errorMessage || item.failureReason) && (
            <div className="flash err" style={{ marginBottom: 0 }}>
              <span>{item.errorMessage || item.failureReason}</span>
            </div>
          )}

          <PayloadJsonViewer
            payloadJson={item.payloadJson}
            hmacSignature={item.hmacSignature}
            eventId={item.eventId}
            targetUrl={item.targetUrl}
          />

          {item.responseBody && (
            <div>
              <label>Phản hồi từ Endpoint</label>
              <pre className="mono" style={{ margin: 0, padding: 10, borderRadius: 8, background: '#f1f5f9', overflowX: 'auto', fontSize: 12 }}>
                {item.responseBody}
              </pre>
            </div>
          )}
        </div>
        <div className="drawer-foot">
          <button type="button" className="btn gray" onClick={onClose}>Đóng</button>
          <WebhookReplayButton id={replayId} busy={busy} onReplay={onReplay} label="Replay sự kiện này" />
        </div>
      </div>
    </div>
  )
}

function emptyEndpointForm() {
  return {
    id: null,
    endpointCode: '',
    name: '',
    targetUrl: '',
    secretKey: '',
    eventsCsv: 'contract.signed,invoice.issued,dunning.overdue',
    isActive: true,
    timeoutSeconds: 10,
    maxRetries: 3,
  }
}

export default function DlqInspectorPage() {
  const [tab, setTab] = useState('dlq')
  const [q, setQ] = useState('')
  const [statusFilter, setStatusFilter] = useState('')
  const [dlqPage, setDlqPage] = useState(1)
  const [dlqPageSize, setDlqPageSize] = useState(15)
  const [delPage, setDelPage] = useState(1)
  const [delPageSize, setDelPageSize] = useState(15)

  const [endpoints, setEndpoints] = useState([])
  const [deliveriesData, setDeliveriesData] = useState({ totalCount: 0, summary: null, items: [] })
  const [dlqData, setDlqData] = useState({ totalCount: 0, items: [] })
  const [selectedIds, setSelectedIds] = useState([])
  const [simulateReplay, setSimulateReplay] = useState(true)

  const [loading, setLoading] = useState(false)
  const [busyId, setBusyId] = useState(null)
  const [batchBusy, setBatchBusy] = useState(false)
  const [pingBusyId, setPingBusyId] = useState(null)
  const [msg, setMsg] = useState(null)

  const [drawerItem, setDrawerItem] = useState(null)
  const [epModalOpen, setEpModalOpen] = useState(false)
  const [epSaving, setEpSaving] = useState(false)
  const [epForm, setEpForm] = useState(emptyEndpointForm)

  const flash = (ok, text) => {
    setMsg({ ok, text })
    if (ok) setTimeout(() => setMsg(null), 5000)
  }

  const loadAll = useCallback(async () => {
    setLoading(true)
    try {
      const [epRes, delRes, dlqRes] = await Promise.all([
        api.webhookEndpoints(),
        api.webhookDeliveries({
          q: q || undefined,
          status: statusFilter || undefined,
          page: delPage,
          pageSize: delPageSize,
        }),
        api.webhookDlq({
          q: q || undefined,
          status: statusFilter || undefined,
          page: dlqPage,
          pageSize: dlqPageSize,
        }),
      ])
      setEndpoints(Array.isArray(epRes?.items) ? epRes.items : [])
      setDeliveriesData({
        totalCount: delRes?.totalCount ?? 0,
        summary: delRes?.summary || null,
        items: Array.isArray(delRes?.items) ? delRes.items : [],
      })
      setDlqData({
        totalCount: dlqRes?.totalCount ?? 0,
        items: Array.isArray(dlqRes?.items) ? dlqRes.items : [],
      })
    } catch (e) {
      flash(false, e.message)
    } finally {
      setLoading(false)
    }
  }, [q, statusFilter, delPage, delPageSize, dlqPage, dlqPageSize])

  useEffect(() => {
    loadAll()
  }, [loadAll])

  const summary = deliveriesData.summary
  const kpiItems = useMemo(() => ([
    {
      key: 'dlq',
      label: 'Thư chết (DLQ chờ xử lý)',
      value: summary?.dlqPendingCount ?? 0,
      tone: (summary?.dlqPendingCount ?? 0) > 0 ? 'danger' : 'success',
      subtext: 'Cần inspect & replay',
      onClick: () => setTab('dlq'),
    },
    {
      key: 'deliveries',
      label: 'Tổng lượt gửi Webhook',
      value: summary?.totalDeliveries ?? deliveriesData.totalCount,
      tone: 'brand',
      subtext: `${summary?.deliveredCount ?? 0} thành công`,
      onClick: () => setTab('deliveries'),
    },
    {
      key: 'replayed',
      label: 'Đã Replay thành công',
      value: summary?.replayedCount ?? 0,
      tone: 'info',
      subtext: 'Ký lại HMAC-SHA256',
    },
    {
      key: 'latency',
      label: 'Độ trễ trung bình',
      value: `${fmtNum(summary?.avgLatencyMs ?? 0)} ms`,
      tone: 'warning',
      subtext: `${summary?.activeEndpoints ?? 0}/${summary?.totalEndpoints ?? 0} endpoint bật`,
      onClick: () => setTab('endpoints'),
    },
  ]), [summary, deliveriesData.totalCount])

  const buildExportPayload = () => {
    if (tab === 'deliveries') {
      return {
        title: 'Lịch sử Giao nhận Webhook & Chữ ký HMAC',
        subtitle: `Tổng ${deliveriesData.totalCount} bản ghi`,
        fileName: 'LichSuWebhook',
        columns: [
          { key: 'eventId', label: 'Event ID' },
          { key: 'endpointCode', label: 'Endpoint' },
          { key: 'eventType', label: 'Sự kiện' },
          { key: 'attemptNo', label: 'Lần thử' },
          { key: 'httpStatusCode', label: 'HTTP' },
          { key: 'latencyMs', label: 'Độ trễ (ms)' },
          { key: 'status', label: 'Trạng thái' },
          { key: 'attemptedAtUtc', label: 'Thời điểm' },
        ],
        rows: deliveriesData.items,
      }
    }
    return {
      title: 'Danh sách Hàng đợi Thư chết (Webhook DLQ)',
      subtitle: `Tổng ${dlqData.totalCount} sự kiện`,
      fileName: 'WebhookDLQ',
      columns: [
        { key: 'eventId', label: 'Event ID' },
        { key: 'endpointCode', label: 'Endpoint' },
        { key: 'eventType', label: 'Sự kiện' },
        { key: 'retryCount', label: 'Số lần thử' },
        { key: 'lastHttpStatusCode', label: 'HTTP cuối' },
        { key: 'failureReason', label: 'Nguyên nhân lỗi' },
        { key: 'status', label: 'Trạng thái' },
        { key: 'quarantinedAtUtc', label: 'Thời điểm vào DLQ' },
      ],
      rows: dlqData.items,
    }
  }

  useVinaPageExport({
    title: 'Webhook DLQ & Replay Inspector',
    onExcel: () => exportTableXlsx(buildExportPayload()),
    onPdf: () => exportTablePdf(buildExportPayload()),
  }, [tab, dlqData, deliveriesData])

  const handleReplayOne = async (id) => {
    setBusyId(id)
    try {
      const res = await api.replayWebhookDelivery(id, { simulateSuccess: simulateReplay })
      flash(Boolean(res?.ok), res?.msg || 'Đã thực thi replay webhook.')
      setDrawerItem(null)
      await loadAll()
    } catch (e) {
      flash(false, e.message)
    } finally {
      setBusyId(null)
    }
  }

  const handleReplayBatch = async (ids) => {
    setBatchBusy(true)
    try {
      const res = await api.replayWebhookDlqBatch({ ids, simulateSuccess: simulateReplay })
      flash(Boolean(res?.ok), res?.msg || 'Đã hoàn tất replay hàng loạt.')
      setSelectedIds([])
      await loadAll()
    } catch (e) {
      flash(false, e.message)
    } finally {
      setBatchBusy(false)
    }
  }

  const handleTestPing = async (ep) => {
    setPingBusyId(ep.id)
    try {
      const res = await api.testPingWebhookEndpoint(ep.id, { eventType: 'webhook.ping', simulateSuccess: simulateReplay })
      flash(Boolean(res?.ok), res?.msg || `Đã gửi test-ping tới ${ep.endpointCode}.`)
      await loadAll()
    } catch (e) {
      flash(false, e.message)
    } finally {
      setPingBusyId(null)
    }
  }

  const saveEndpoint = async (e) => {
    e.preventDefault()
    setEpSaving(true)
    try {
      const payload = {
        endpointCode: epForm.endpointCode.trim(),
        name: epForm.name.trim(),
        targetUrl: epForm.targetUrl.trim(),
        secretKey: epForm.secretKey.trim() || undefined,
        eventsCsv: epForm.eventsCsv.trim(),
        isActive: Boolean(epForm.isActive),
        timeoutSeconds: Number(epForm.timeoutSeconds) || 10,
        maxRetries: Number(epForm.maxRetries) || 3,
      }
      const res = epForm.id
        ? await api.updateWebhookEndpoint(epForm.id, payload)
        : await api.createWebhookEndpoint(payload)
      setEpModalOpen(false)
      flash(true, res?.msg || 'Đã lưu Webhook Endpoint.')
      await loadAll()
    } catch (err) {
      flash(false, err.message)
    } finally {
      setEpSaving(false)
    }
  }

  const toggleSelect = (id) => {
    setSelectedIds(prev => (prev.includes(id) ? prev.filter(x => x !== id) : [...prev, id]))
  }

  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: 14 }}>
      <div className="card" style={{ marginBottom: 0 }}>
        <div className="card-header" style={{ flexWrap: 'wrap', gap: 12 }}>
          <div>
            <h1 className="card-title">Webhook Delivery &amp; Dead Letter Queue (DLQ) Inspector</h1>
            <div className="muted">
              Kiểm tra payload JSON, chữ ký HMAC-SHA256, nhật ký giao nhận và gửi lại (Replay) từng mục hoặc hàng loạt.
            </div>
          </div>
          <div className="row" style={{ flexWrap: 'wrap', gap: 10 }}>
            <label style={{ display: 'inline-flex', alignItems: 'center', gap: 6, margin: 0, cursor: 'pointer' }}>
              <input
                type="checkbox"
                checked={simulateReplay}
                onChange={e => setSimulateReplay(e.target.checked)}
              />
              <span>Chế độ Sandbox Replay (không gọi mạng ngoài)</span>
            </label>
            <button
              type="button"
              className="btn sm"
              onClick={() => { setEpForm(emptyEndpointForm()); setEpModalOpen(true) }}
            >
              + Thêm Endpoint
            </button>
          </div>
        </div>
        {msg && <Flash msg={msg} onClose={() => setMsg(null)} />}
      </div>

      <VinaKpiStrip items={kpiItems} loading={loading && !summary} />

      <BulkReplayBar
        selectedIds={selectedIds}
        busy={batchBusy}
        onReplayBatch={handleReplayBatch}
        onClear={() => setSelectedIds([])}
      />

      <div className="tabs" role="tablist" aria-label="Phân hệ Webhook DLQ">
        <button type="button" role="tab" aria-selected={tab === 'dlq'} className={`tab-btn ${tab === 'dlq' ? 'active' : ''}`} onClick={() => setTab('dlq')}>
          Hàng đợi Thư chết (DLQ · {dlqData.totalCount})
        </button>
        <button type="button" role="tab" aria-selected={tab === 'deliveries'} className={`tab-btn ${tab === 'deliveries' ? 'active' : ''}`} onClick={() => setTab('deliveries')}>
          Lịch sử giao nhận ({deliveriesData.totalCount})
        </button>
        <button type="button" role="tab" aria-selected={tab === 'endpoints'} className={`tab-btn ${tab === 'endpoints' ? 'active' : ''}`} onClick={() => setTab('endpoints')}>
          Webhook Endpoints ({endpoints.length})
        </button>
      </div>

      {tab !== 'endpoints' && (
        <div className="card" style={{ marginBottom: 0 }}>
          <div className="row" style={{ gap: 10, marginBottom: 12, flexWrap: 'wrap' }}>
            <input
              type="search"
              placeholder="Tìm Event ID, loại sự kiện, endpoint, payload..."
              value={q}
              onChange={e => { setDlqPage(1); setDelPage(1); setQ(e.target.value) }}
              style={{ flex: '1 1 240px', minWidth: 0 }}
            />
            <select
              aria-label="Lọc trạng thái Webhook"
              value={statusFilter}
              onChange={e => { setDlqPage(1); setDelPage(1); setStatusFilter(e.target.value) }}
              style={{ width: 'auto', minWidth: 160 }}
            >
              <option value="">Tất cả trạng thái</option>
              <option value="DeadLetter">DeadLetter</option>
              <option value="Replayed">Replayed</option>
              <option value="Delivered">Delivered</option>
              <option value="Failed">Failed</option>
            </select>
          </div>

          {tab === 'dlq' && (
            <>
              <div className="table-wrap">
                <table>
                  <thead>
                    <tr>
                      <th style={{ width: 36 }}>
                        <input
                          type="checkbox"
                          aria-label="Chọn tất cả DLQ"
                          checked={dlqData.items.length > 0 && dlqData.items.every(x => selectedIds.includes(x.deliveryAttemptId || x.id))}
                          onChange={(e) => {
                            if (e.target.checked) setSelectedIds(dlqData.items.map(x => x.deliveryAttemptId || x.id))
                            else setSelectedIds([])
                          }}
                        />
                      </th>
                      <th>Event ID</th>
                      <th>Endpoint</th>
                      <th>Sự kiện</th>
                      <th className="right">Thử lại</th>
                      <th className="right">HTTP cuối</th>
                      <th>Lỗi</th>
                      <th>Trạng thái</th>
                      <th>Thời điểm vào DLQ</th>
                      <th>Thao tác</th>
                    </tr>
                  </thead>
                  <tbody>
                    {dlqData.items.length === 0 ? (
                      <tr><td colSpan={10} className="center muted">Không có bản ghi DLQ phù hợp.</td></tr>
                    ) : dlqData.items.map(item => {
                      const rid = item.deliveryAttemptId || item.id
                      return (
                        <tr key={item.id}>
                          <td>
                            <input
                              type="checkbox"
                              checked={selectedIds.includes(rid)}
                              onChange={() => toggleSelect(rid)}
                              aria-label={`Chọn ${item.eventId}`}
                            />
                          </td>
                          <td className="mono" style={{ fontWeight: 700 }}>{item.eventId}</td>
                          <td className="mono">{item.endpointCode}</td>
                          <td><span className="pill">{item.eventType}</span></td>
                          <td className="right tnum">{item.retryCount}</td>
                          <td className="right tnum">{item.lastHttpStatusCode}</td>
                          <td className="muted">{item.failureReason || '—'}</td>
                          <td><StatusBadge value={item.status} /></td>
                          <td style={{ whiteSpace: 'nowrap' }}>{fmtDateTime(item.quarantinedAtUtc)}</td>
                          <td>
                            <div className="row" style={{ gap: 6, flexWrap: 'nowrap' }}>
                              <button type="button" className="btn ghost xs" onClick={() => setDrawerItem(item)}>
                                Inspect
                              </button>
                              <WebhookReplayButton id={rid} busy={busyId === rid} onReplay={handleReplayOne} />
                            </div>
                          </td>
                        </tr>
                      )
                    })}
                  </tbody>
                </table>
              </div>
              <Pager
                page={dlqPage - 1}
                pageSize={dlqPageSize}
                total={dlqData.totalCount}
                onPage={p0 => setDlqPage(p0 + 1)}
                onPageSize={ps => { setDlqPageSize(ps); setDlqPage(1) }}
              />
            </>
          )}

          {tab === 'deliveries' && (
            <>
              <div className="table-wrap">
                <table>
                  <thead>
                    <tr>
                      <th>Event ID</th>
                      <th>Endpoint</th>
                      <th>Sự kiện</th>
                      <th className="right">Lần</th>
                      <th className="right">HTTP</th>
                      <th className="right">Độ trễ</th>
                      <th>Chữ ký HMAC</th>
                      <th>Trạng thái</th>
                      <th>Thời điểm</th>
                      <th>Thao tác</th>
                    </tr>
                  </thead>
                  <tbody>
                    {deliveriesData.items.length === 0 ? (
                      <tr><td colSpan={10} className="center muted">Chưa có lịch sử giao nhận Webhook.</td></tr>
                    ) : deliveriesData.items.map(att => (
                      <tr key={att.id}>
                        <td className="mono" style={{ fontWeight: 700 }}>{att.eventId}</td>
                        <td className="mono">{att.endpointCode}</td>
                        <td><span className="pill">{att.eventType}</span></td>
                        <td className="right tnum">#{att.attemptNo}</td>
                        <td className="right tnum">{att.httpStatusCode}</td>
                        <td className="right tnum">{att.latencyMs} ms</td>
                        <td className="mono" style={{ fontSize: 11 }}>{(att.hmacSignature || '').slice(0, 20)}...</td>
                        <td><StatusBadge value={att.status} /></td>
                        <td style={{ whiteSpace: 'nowrap' }}>{fmtDateTime(att.attemptedAtUtc)}</td>
                        <td>
                          <div className="row" style={{ gap: 6, flexWrap: 'nowrap' }}>
                            <button type="button" className="btn ghost xs" onClick={() => setDrawerItem(att)}>
                              Inspect
                            </button>
                            <WebhookReplayButton id={att.id} busy={busyId === att.id} onReplay={handleReplayOne} />
                          </div>
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
              <Pager
                page={delPage - 1}
                pageSize={delPageSize}
                total={deliveriesData.totalCount}
                onPage={p0 => setDelPage(p0 + 1)}
                onPageSize={ps => { setDelPageSize(ps); setDelPage(1) }}
              />
            </>
          )}
        </div>
      )}

      {tab === 'endpoints' && (
        <div className="card" style={{ marginBottom: 0 }}>
          <div className="table-wrap">
            <table>
              <thead>
                <tr>
                  <th>Mã Endpoint</th>
                  <th>Tên kết nối</th>
                  <th>Target URL</th>
                  <th>Sự kiện đăng ký</th>
                  <th>Secret HMAC</th>
                  <th>Trạng thái</th>
                  <th>Thao tác</th>
                </tr>
              </thead>
              <tbody>
                {endpoints.length === 0 ? (
                  <tr><td colSpan={7} className="center muted">Chưa có Webhook Endpoint nào.</td></tr>
                ) : endpoints.map(ep => (
                  <tr key={ep.id}>
                    <td className="mono" style={{ fontWeight: 700 }}>{ep.endpointCode}</td>
                    <td><b>{ep.name}</b></td>
                    <td className="mono" style={{ fontSize: 12 }}>{ep.targetUrl}</td>
                    <td className="mono" style={{ fontSize: 11.5 }}>{ep.eventsCsv}</td>
                    <td className="mono">{ep.maskedSecret}</td>
                    <td><StatusBadge value={ep.isActive} /></td>
                    <td>
                      <div className="row" style={{ gap: 6, flexWrap: 'nowrap' }}>
                        <button
                          type="button"
                          className="btn ghost xs"
                          disabled={pingBusyId === ep.id}
                          onClick={() => handleTestPing(ep)}
                        >
                          {pingBusyId === ep.id ? 'Đang ping...' : 'Test-Ping'}
                        </button>
                        <button
                          type="button"
                          className="btn gray xs"
                          onClick={() => { setEpForm({ ...ep, secretKey: '' }); setEpModalOpen(true) }}
                        >
                          Sửa
                        </button>
                      </div>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </div>
      )}

      <WebhookDeliveryDrawer
        open={Boolean(drawerItem)}
        item={drawerItem}
        busy={busyId === (drawerItem?.deliveryAttemptId || drawerItem?.id)}
        onClose={() => setDrawerItem(null)}
        onReplay={handleReplayOne}
      />

      {epModalOpen && (
        <Modal
          title={epForm.id ? `Cập nhật Endpoint ${epForm.endpointCode}` : 'Thêm Webhook Endpoint mới'}
          onClose={() => setEpModalOpen(false)}
          footer={
            <>
              <button type="button" className="btn gray" onClick={() => setEpModalOpen(false)}>Hủy</button>
              <button type="submit" form="mc-wh-ep-form" className="btn" disabled={epSaving}>
                {epSaving ? 'Đang lưu...' : 'Lưu Endpoint'}
              </button>
            </>
          }
        >
          <form id="mc-wh-ep-form" onSubmit={saveEndpoint}>
            <div className="form-grid" style={{ gap: 12 }}>
              <div>
                <label>Mã Endpoint *</label>
                <input
                  required
                  disabled={Boolean(epForm.id)}
                  placeholder="VD: WH-ERP-01"
                  value={epForm.endpointCode}
                  onChange={e => setEpForm(f => ({ ...f, endpointCode: e.target.value }))}
                />
              </div>
              <div>
                <label>Tên kết nối *</label>
                <input
                  required
                  placeholder="VD: ERP Kế toán SAP"
                  value={epForm.name}
                  onChange={e => setEpForm(f => ({ ...f, name: e.target.value }))}
                />
              </div>
              <div style={{ gridColumn: '1 / -1' }}>
                <label>Target URL (HTTPS) *</label>
                <input
                  required
                  type="url"
                  placeholder="https://hooks.partner.vn/v1/events"
                  value={epForm.targetUrl}
                  onChange={e => setEpForm(f => ({ ...f, targetUrl: e.target.value }))}
                />
              </div>
              <div style={{ gridColumn: '1 / -1' }}>
                <label>Secret Key HMAC (để trống nếu giữ nguyên / tự sinh)</label>
                <input
                  placeholder="whsec_..."
                  value={epForm.secretKey}
                  onChange={e => setEpForm(f => ({ ...f, secretKey: e.target.value }))}
                />
              </div>
              <div style={{ gridColumn: '1 / -1' }}>
                <label>Danh sách sự kiện (CSV)</label>
                <input
                  value={epForm.eventsCsv}
                  onChange={e => setEpForm(f => ({ ...f, eventsCsv: e.target.value }))}
                />
              </div>
              <div>
                <label>Timeout (giây)</label>
                <input type="number" min="2" max="30" value={epForm.timeoutSeconds} onChange={e => setEpForm(f => ({ ...f, timeoutSeconds: e.target.value }))} />
              </div>
              <div>
                <label>Số lần thử lại tối đa</label>
                <input type="number" min="1" max="10" value={epForm.maxRetries} onChange={e => setEpForm(f => ({ ...f, maxRetries: e.target.value }))} />
              </div>
              <div style={{ gridColumn: '1 / -1', display: 'flex', alignItems: 'center', gap: 8 }}>
                <input id="wh-ep-active" type="checkbox" checked={Boolean(epForm.isActive)} onChange={e => setEpForm(f => ({ ...f, isActive: e.target.checked }))} />
                <label htmlFor="wh-ep-active" style={{ margin: 0 }}>Kích hoạt nhận sự kiện</label>
              </div>
            </div>
          </form>
        </Modal>
      )}
    </div>
  )
}
