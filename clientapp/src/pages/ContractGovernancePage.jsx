import React, { useEffect, useMemo, useState } from 'react'
import { Link, NavLink, useNavigate, useSearchParams } from 'react-router-dom'
import { api, exportTablePdf, exportTableXlsx, fmtDate, fmtDateTime, fmtMoney, fmtNum } from '../api'
import { Icon } from '../components/EnterprisePrimitives'
import { DetailDrawer, DetailFieldGrid, Flash, Modal, Pager, StatusBadge } from '../components/UiKit'
import { useVinaPageExport } from '../vinacore-ui/index.js'

const STAGES = ['Draft', 'LegalReview', 'WaitingPartyA', 'WaitingPartyB', 'FullyExecuted', 'Amended', 'Terminated', 'Expired']
const CATEGORIES = ['PAYMENT', 'CONFIDENTIALITY', 'SLA', 'FORCE_MAJEURE', 'DISPUTE', 'GENERAL']

export default function ContractGovernancePage() {
  const [sp] = useSearchParams()
  const nav = useNavigate()
  const initTab = sp.get('tab') || 'workflow'
  const [tab, setTab] = useState(['workflow', 'renewals', 'bulk', 'clauses'].includes(initTab) ? initTab : 'workflow')
  const [msg, setMsg] = useState(null)

  useEffect(() => {
    const t = sp.get('tab')
    if (t && ['workflow', 'renewals', 'bulk', 'clauses'].includes(t)) setTab(t)
  }, [sp])

  // Workflow state
  const [wfFilters, setWfFilters] = useState({ workflowStage: '', signingMode: '', q: '' })
  const [wfItems, setWfItems] = useState([])
  const [wfPage, setWfPage] = useState(0)
  const [wfPageSize, setWfPageSize] = useState(15)
  const [selectedContract, setSelectedContract] = useState(null)
  const [audits, setAudits] = useState([])
  const [amendModal, setAmendModal] = useState(null)

  // Renewals 30/60/90d state
  const [horizonDays, setHorizonDays] = useState(90)
  const [renewalDash, setRenewalDash] = useState(null)
  const [renPage, setRenPage] = useState(0)
  const [renPageSize, setRenPageSize] = useState(15)
  const [renewModal, setRenewModal] = useState(null)

  // Bulk Audit state
  const [bulkQ, setBulkQ] = useState('')
  const [bulkAudits, setBulkAudits] = useState([])
  const [bulkPage, setBulkPage] = useState(0)
  const [bulkPageSize, setBulkPageSize] = useState(15)

  // Clause Versioning state
  const [clauseFilters, setClauseFilters] = useState({ category: '', q: '', currentOnly: false })
  const [clauses, setClauses] = useState([])
  const [clPage, setClPage] = useState(0)
  const [clPageSize, setClPageSize] = useState(15)
  const [clauseModal, setClauseModal] = useState(null)
  const [detailRow, setDetailRow] = useState(null)

  const flash = (ok, text) => { setMsg({ ok, text }); if (ok) setTimeout(() => setMsg(null), 4500) }

  const loadWorkflows = async (f = wfFilters) => {
    try {
      const r = await api.proWorkflows(f)
      setWfItems(r.items || [])
    } catch (e) { flash(false, e.message) }
  }

  const loadRenewals = async (h = horizonDays) => {
    try {
      setRenewalDash(await api.proRenewals(h))
    } catch (e) { flash(false, e.message) }
  }

  const loadBulkAudits = async (q = bulkQ) => {
    try {
      const r = await api.proBulkAudits(q || undefined)
      setBulkAudits(r.items || [])
    } catch (e) { flash(false, e.message) }
  }

  const loadClauses = async (f = clauseFilters) => {
    try {
      const r = await api.proClauses({
        category: f.category || undefined,
        q: f.q || undefined,
        currentOnly: f.currentOnly ? 'true' : 'false',
      })
      setClauses(r.items || [])
    } catch (e) { flash(false, e.message) }
  }

  useEffect(() => {
    loadWorkflows()
    loadRenewals(90)
    loadBulkAudits()
    loadClauses()
  }, [])

  const openWorkflowDetail = async (c) => {
    setSelectedContract(c)
    try {
      const r = await api.proWorkflowAudits(c.id)
      setAudits(r.items || [])
    } catch { setAudits([]) }
  }

  const doTransition = async (c, targetStage, mode) => {
    try {
      const r = await api.proTransition(c.id, { targetStage, signingMode: mode || c.signingMode, note: `Chuyển bước -> ${targetStage}` })
      flash(true, r.msg || `Đã chuyển trạng thái ${c.code}`)
      await loadWorkflows()
      if (selectedContract?.id === c.id) openWorkflowDetail({ ...c, workflowStage: r.workflowStage, signingMode: r.signingMode })
    } catch (e) { flash(false, e.message) }
  }

  const doSignParty = async (c, partyId) => {
    try {
      const r = await api.proSignParty(c.id, { partyId, method: 0, signingMode: c.signingMode })
      flash(true, r.msg || 'Ký xác nhận thành công!')
      const refreshed = await api.proWorkflows({ q: c.code })
      const updated = (refreshed.items || []).find(x => x.id === c.id)
      await loadWorkflows()
      if (updated) openWorkflowDetail(updated)
    } catch (e) { flash(false, e.message) }
  }

  const submitAmend = async (e) => {
    e.preventDefault()
    try {
      const r = await api.proAmend(amendModal.contractId, {
        title: amendModal.title,
        bodyAppend: amendModal.bodyAppend,
        newValue: amendModal.newValue ? Number(amendModal.newValue) : null,
        reason: amendModal.reason,
      })
      setAmendModal(null)
      flash(true, r.msg || 'Đã lập Phụ lục sửa đổi!')
      loadWorkflows()
    } catch (err) { flash(false, err.message) }
  }

  const submitRenew = async (e) => {
    e.preventDefault()
    try {
      const r = await api.proRenewContract(renewModal.contractId, {
        newEffDateStart: renewModal.start,
        newEffDateEnd: renewModal.end,
        newValue: renewModal.newValue ? Number(renewModal.newValue) : null,
        note: renewModal.note,
      })
      setRenewModal(null)
      flash(true, r.msg || 'Đã tạo hợp đồng gia hạn!')
      loadRenewals(horizonDays)
      loadWorkflows()
    } catch (err) { flash(false, err.message) }
  }

  const submitClauseVersion = async (e) => {
    e.preventDefault()
    try {
      const r = await api.proCreateClause(clauseModal)
      setClauseModal(null)
      flash(true, r.msg || 'Đã phát hành phiên bản điều khoản mới!')
      loadClauses()
    } catch (err) { flash(false, err.message) }
  }

  const alerts = renewalDash?.alerts || []

  const buildGovernancePayload = () => {
    if (tab === 'renewals') {
      return {
        title: `Cảnh báo Gia hạn Hợp đồng (${horizonDays} ngày)`,
        subtitle: `Quá hạn: ${renewalDash?.expiredCount || 0} · Tổng danh sách: ${alerts.length}`,
        fileName: 'CanhBaoGiaHanHopDong',
        columns: [
          { key: 'code', label: 'Mã HĐ' },
          { key: 'contractNo', label: 'Số HĐ' },
          { key: 'title', label: 'Tiêu đề' },
          { key: 'workflowStage', label: 'Quy trình' },
          { key: 'daysRemaining', label: 'Còn lại (ngày)' },
          { key: 'bucket', label: 'Mức cảnh báo' },
          { key: 'value', label: 'Giá trị' },
        ],
        rows: alerts,
      }
    }
    if (tab === 'bulk') {
      return {
        title: 'Nhật ký Kiểm toán Ký số Hàng loạt',
        subtitle: `Tổng ${bulkAudits.length} đợt ký lô`,
        fileName: 'NhatKyKiemToanKyLo',
        columns: [
          { key: 'batchGuid', label: 'Mã lô' },
          { key: 'signMode', label: 'Chế độ ký' },
          { key: 'actor', label: 'Người thực hiện' },
          { key: 'totalContracts', label: 'Tổng HĐ' },
          { key: 'successCount', label: 'Thành công' },
          { key: 'certSerial', label: 'Serial CA' },
          { key: 'executedAtUtc', label: 'Thời điểm' },
        ],
        rows: bulkAudits,
      }
    }
    if (tab === 'clauses') {
      return {
        title: 'Thư viện Phiên bản Điều khoản Hợp đồng',
        subtitle: `Tổng ${clauses.length} phiên bản điều khoản`,
        fileName: 'PhienBanDieuKhoan',
        columns: [
          { key: 'clauseCode', label: 'Mã điều khoản' },
          { key: 'versionTag', label: 'Phiên bản' },
          { key: 'category', label: 'Nhóm' },
          { key: 'title', label: 'Tiêu đề' },
          { key: 'author', label: 'Tác giả' },
          { key: 'isCurrent', label: 'Hiện hành' },
        ],
        rows: clauses,
      }
    }
    return {
      title: 'Ma trận Quy trình Ký Đa bên',
      subtitle: `Tổng ${wfItems.length} hồ sơ đang điều phối`,
      fileName: 'QuyTrinhKyDaBen',
      columns: [
        { key: 'code', label: 'Mã HĐ' },
        { key: 'contractNo', label: 'Số HĐ' },
        { key: 'title', label: 'Tiêu đề' },
        { key: 'workflowStage', label: 'Bước quy trình' },
        { key: 'signingMode', label: 'Chế độ ký' },
        { key: 'value', label: 'Giá trị' },
      ],
      rows: wfItems,
    }
  }

  useVinaPageExport({
    title: tab === 'renewals' ? 'Cảnh báo Gia hạn 30/60/90 ngày' : tab === 'bulk' ? 'Nhật ký Kiểm toán Ký lô' : tab === 'clauses' ? 'Phiên bản Điều khoản' : 'Quy trình Ký Đa bên',
    onExcel: () => exportTableXlsx(buildGovernancePayload()),
    onPdf: () => exportTablePdf(buildGovernancePayload()),
  }, [tab, horizonDays, renewalDash, alerts, bulkAudits, clauses, wfItems])
  const pagedWf = useMemo(() => wfItems.slice(wfPage * wfPageSize, (wfPage + 1) * wfPageSize), [wfItems, wfPage, wfPageSize])
  const pagedRen = useMemo(() => alerts.slice(renPage * renPageSize, (renPage + 1) * renPageSize), [alerts, renPage, renPageSize])
  const pagedBulk = useMemo(() => bulkAudits.slice(bulkPage * bulkPageSize, (bulkPage + 1) * bulkPageSize), [bulkAudits, bulkPage, bulkPageSize])
  const pagedClauses = useMemo(() => clauses.slice(clPage * clPageSize, (clPage + 1) * clPageSize), [clauses, clPage, clPageSize])

  return (
    <div>
      <div className="card">
        <div className="card-header">
          <div>
            <h1 className="card-title">Quản trị Quy trình Ký đa bên · Gia hạn 30/60/90d · Phiên bản Điều khoản</h1>
            <div className="muted">
              Điều phối luồng ký Tuần tự (SEQUENTIAL) / Song song (PARALLEL), thẩm định Pháp chế, cảnh báo hết hạn &amp; kiểm toán ký lô.
            </div>
          </div>
        </div>

        <Flash msg={msg} onClose={() => setMsg(null)} />

        {renewalDash && (
          <div className="kpi-grid">
            <div className="kpi" onClick={() => setTab('renewals')}>
              <div className="kpi-top"><span className="kpi-label">HĐ Đã quá hạn</span><span className="badge danger">Quá hạn</span></div>
              <div className="kpi-val" style={{ color: 'var(--err)' }}>{fmtNum(renewalDash.expiredCount)}</div>
              <div className="kpi-sub"><span>Cần gia hạn / thanh lý</span></div>
            </div>
            <div className="kpi" onClick={() => setTab('renewals')}>
              <div className="kpi-top"><span className="kpi-label">Hạn 0 – 30 ngày</span><span className="badge warning">Ưu tiên cao</span></div>
              <div className="kpi-val" style={{ color: '#ea580c' }}>{fmtNum(renewalDash.within30DaysCount)}</div>
              <div className="kpi-sub"><span>Tái ký trong tháng</span></div>
            </div>
            <div className="kpi" onClick={() => setTab('renewals')}>
              <div className="kpi-top"><span className="kpi-label">Hạn 31 – 90 ngày</span><span className="badge info">Theo dõi</span></div>
              <div className="kpi-val" style={{ color: 'var(--brand)' }}>{fmtNum((renewalDash.within60DaysCount || 0) + (renewalDash.within90DaysCount || 0))}</div>
              <div className="kpi-sub"><span>Tổng rủi ro: {fmtMoney(renewalDash.totalAtRiskValue, 'VND')}</span></div>
            </div>
            <div className="kpi" onClick={() => setTab('clauses')}>
              <div className="kpi-top"><span className="kpi-label">Ký lô &amp; Điều khoản</span><span className="badge success">Sẵn sàng kiểm toán</span></div>
              <div className="kpi-val">{fmtNum(bulkAudits.length)} / {fmtNum(clauses.filter(c => c.isCurrent).length)}</div>
              <div className="kpi-sub"><span>Lô ký kiểm toán / Điều khoản hiệu lực</span></div>
            </div>
          </div>
        )}

        <div className="tabs">
          <button type="button" className={`tab-btn ${tab === 'workflow' ? 'active' : ''}`} onClick={() => setTab('workflow')}>
            Quy trình Ký Đa bên ({wfItems.length})
          </button>
          <button type="button" className={`tab-btn ${tab === 'renewals' ? 'active' : ''}`} onClick={() => setTab('renewals')}>
            Cảnh báo Gia hạn 30/60/90d ({alerts.length})
          </button>
          <button type="button" className={`tab-btn ${tab === 'bulk' ? 'active' : ''}`} onClick={() => setTab('bulk')}>
            Nhật ký Kiểm toán Ký lô ({bulkAudits.length})
          </button>
          <button type="button" className={`tab-btn ${tab === 'clauses' ? 'active' : ''}`} onClick={() => setTab('clauses')}>
            Phiên bản Điều khoản ({clauses.length})
          </button>
        </div>

        {tab === 'workflow' && (
          <>
            <div className="filter-bar">
              <div className="f-item" style={{ flex: 1 }}>
                <label>Tìm mã / tiêu đề hợp đồng</label>
                <input value={wfFilters.q} onChange={e => setWfFilters(p => ({ ...p, q: e.target.value }))}
                  onKeyDown={e => e.key === 'Enter' && (setWfPage(0), loadWorkflows(wfFilters))} placeholder="Mã HĐ, số HĐ..." />
              </div>
              <div className="f-item">
                <label>Bước quy trình</label>
                <select value={wfFilters.workflowStage} onChange={e => setWfFilters(p => ({ ...p, workflowStage: e.target.value }))}>
                  <option value="">Tất cả bước</option>
                  {STAGES.map(s => <option key={s} value={s}>{s}</option>)}
                </select>
              </div>
              <div className="f-item">
                <label>Chế độ ký</label>
                <select value={wfFilters.signingMode} onChange={e => setWfFilters(p => ({ ...p, signingMode: e.target.value }))}>
                  <option value="">Tất cả</option>
                  <option value="SEQUENTIAL">SEQUENTIAL (Tuần tự)</option>
                  <option value="PARALLEL">PARALLEL (Song song)</option>
                </select>
              </div>
              <button type="button" className="btn sm" onClick={() => { setWfPage(0); loadWorkflows(wfFilters) }}>Lọc quy trình</button>
              <button type="button" className="btn gray sm" onClick={() => { const f = { workflowStage: '', signingMode: '', q: '' }; setWfFilters(f); setWfPage(0); loadWorkflows(f) }}>Làm mới</button>
            </div>

            <div className="table-wrap" data-no-row-detail="true">
              <table data-no-row-detail="true">
                <thead>
                  <tr>
                    <th>Mã HĐ</th>
                    <th>Tiêu đề &amp; Pháp chế</th>
                    <th>Quy trình</th>
                    <th>Chế độ ký</th>
                    <th>Tiến độ các bên</th>
                    <th className="right">Giá trị</th>
                    <th>Thao tác quy trình</th>
                  </tr>
                </thead>
                <tbody>
                  {pagedWf.map(c => (
                    <tr key={c.id} className="clickable" title="Nhấp đúp để mở không gian chi tiết hợp đồng" onDoubleClick={() => nav(`/contracts/${c.id}`)}>
                      <td className="mono">
                        <Link to={`/contracts/${c.id}`} className="mc-link-code" onClick={e => e.stopPropagation()}>
                          {c.code}
                        </Link>
                        {c.amendmentNo > 0 && <div className="muted">Phụ lục #{c.amendmentNo}</div>}
                      </td>
                      <td>
                        <div>
                          <Link to={`/contracts/${c.id}`} style={{ color: 'var(--text)', textDecoration: 'none', fontWeight: 700 }} onClick={e => e.stopPropagation()}>
                            {c.title}
                          </Link>
                        </div>
                        <div className="muted" style={{ fontSize: 11.5 }}>
                          {c.legalReviewedBy ? `Pháp chế duyệt: ${c.legalReviewedBy}` : c.typeName}
                        </div>
                      </td>
                      <td><StatusBadge value={c.workflowStage} /></td>
                      <td><StatusBadge value={c.signingMode} /></td>
                      <td>
                        <div className="row" style={{ gap: 4 }}>
                          {(c.parties || []).map(p => (
                            <span key={p.id} className={`badge ${p.hasSigned ? 'success' : 'warning'}`} style={{ fontSize: 11 }}>
                              #{p.signOrder} {p.name}: {p.hasSigned ? 'Đã ký' : 'Chờ'}
                            </span>
                          ))}
                        </div>
                      </td>
                      <td className="right tnum">{fmtMoney(c.value, c.currencyCode)}</td>
                      <td onClick={e => e.stopPropagation()}>
                        <div className="row">
                          <button type="button" className="btn ghost xs" onClick={() => nav(`/contracts/${c.id}`)}>
                            Xem chi tiết
                          </button>
                          {c.workflowStage === 'Draft' && (
                            <button type="button" className="btn sm" onClick={() => doTransition(c, 'LegalReview', c.signingMode)}>
                              Trình Pháp chế
                            </button>
                          )}
                          {(c.workflowStage === 'LegalReview' || c.workflowStage === 'Draft') && (
                            <>
                              <button type="button" className="btn success xs" onClick={() => doTransition(c, 'WaitingPartyA', 'SEQUENTIAL')}>
                                Duyệt Tuần tự
                              </button>
                              <button type="button" className="btn ghost xs" onClick={() => doTransition(c, 'WaitingPartyA', 'PARALLEL')}>
                                Duyệt Song song
                              </button>
                            </>
                          )}
                          {(c.workflowStage === 'WaitingPartyA' || c.workflowStage === 'WaitingPartyB') &&
                            (c.parties || []).filter(p => !p.hasSigned).map(p => (
                              <button key={p.id} type="button" className="btn xs" onClick={() => doSignParty(c, p.id)}>
                                Ký #{p.signOrder} {p.name}
                              </button>
                            ))}
                          {c.workflowStage !== 'Terminated' && c.workflowStage !== 'Expired' && (
                            <button type="button" className="btn ghost xs" onClick={() => nav(`/contracts/${c.id}?tab=annexes`)}>+ Phụ lục</button>
                          )}
                        </div>
                      </td>
                    </tr>
                  ))}
                  {pagedWf.length === 0 && <tr><td colSpan={7} className="center muted">Không có hợp đồng khớp bộ lọc.</td></tr>}
                </tbody>
              </table>
            </div>
            <Pager page={wfPage} pageSize={wfPageSize} total={wfItems.length} onPage={setWfPage} onPageSize={sz => { setWfPage(0); setWfPageSize(sz) }} />
          </>
        )}

        {tab === 'renewals' && (
          <>
            <div className="filter-bar">
              <div className="f-item" style={{ maxWidth: 240 }}>
                <label>Khung ngày cảnh báo hết hạn</label>
                <select value={horizonDays} onChange={e => { const v = Number(e.target.value); setHorizonDays(v); setRenPage(0); loadRenewals(v) }}>
                  <option value={30}>Trong vòng 30 ngày</option>
                  <option value={60}>Trong vòng 60 ngày</option>
                  <option value={90}>Trong vòng 90 ngày</option>
                  <option value={180}>Trong vòng 180 ngày</option>
                </select>
              </div>
              <button type="button" className="btn sm" onClick={() => loadRenewals(horizonDays)}>Làm mới cảnh báo</button>
            </div>

            <div className="table-wrap" data-no-row-detail="true">
              <table data-no-row-detail="true">
                <thead>
                  <tr>
                    <th>Mã HĐ</th>
                    <th>Tiêu đề</th>
                    <th>Quy trình</th>
                    <th>Ngày hết hạn</th>
                    <th className="right">Còn lại</th>
                    <th>Cảnh báo</th>
                    <th className="right">Giá trị</th>
                    <th>Thao tác</th>
                  </tr>
                </thead>
                <tbody>
                  {pagedRen.map(a => (
                    <tr key={a.contractId} className="clickable" title="Nhấp đúp để mở không gian chi tiết hợp đồng" onDoubleClick={() => nav(`/contracts/${a.contractId}`)}>
                      <td className="mono">
                        <Link to={`/contracts/${a.contractId}`} className="mc-link-code" onClick={e => e.stopPropagation()}>
                          {a.code}
                        </Link>
                      </td>
                      <td>
                        <Link to={`/contracts/${a.contractId}`} style={{ color: 'var(--text)', textDecoration: 'none', fontWeight: 700 }} onClick={e => e.stopPropagation()}>
                          {a.title}
                        </Link>
                        <div className="muted" style={{ fontSize: 11.5 }}>{(a.partyNames || []).join(' · ')}</div>
                      </td>
                      <td><StatusBadge value={a.workflowStage} /></td>
                      <td>{fmtDate(a.effDateEnd)}</td>
                      <td className="right mono"><b>{a.daysRemaining} ngày</b></td>
                      <td><StatusBadge value={a.bucket} /></td>
                      <td className="right tnum">{fmtMoney(a.value, a.currencyCode)}</td>
                      <td onClick={e => e.stopPropagation()}>
                        <div className="row" style={{ gap: 4 }}>
                          <button type="button" className="btn ghost xs" onClick={() => nav(`/contracts/${a.contractId}`)}>Xem chi tiết</button>
                          <button type="button" className="btn success xs" onClick={() => nav(`/contracts/${a.contractId}?tab=annexes`)}>Gia hạn (+1 năm)</button>
                        </div>
                      </td>
                    </tr>
                  ))}
                  {pagedRen.length === 0 && <tr><td colSpan={8} className="center muted">Không có hợp đồng sắp hết hạn trong khung ngày này.</td></tr>}
                </tbody>
              </table>
            </div>
            <Pager page={renPage} pageSize={renPageSize} total={alerts.length} onPage={setRenPage} onPageSize={sz => { setRenPage(0); setRenPageSize(sz) }} />
          </>
        )}

        {tab === 'bulk' && (
          <>
            <div className="filter-bar">
              <div className="f-item" style={{ flex: 1 }}>
                <label>Tìm theo mã lô ký, phương thức ký hoặc mã HĐ</label>
                <input value={bulkQ} onChange={e => setBulkQ(e.target.value)} onKeyDown={e => e.key === 'Enter' && loadBulkAudits(bulkQ)} />
              </div>
              <button type="button" className="btn sm" onClick={() => { setBulkPage(0); loadBulkAudits(bulkQ) }}>Tìm kiếm</button>
              <NavLink to="/contracts/sign-multi" className="btn ghost sm">+ Thực hiện Ký lô mới</NavLink>
            </div>

            <div className="table-wrap">
              <table>
                <thead>
                  <tr>
                    <th>Mã lô ký</th>
                    <th>Kiểu ký</th>
                    <th>Kết quả</th>
                    <th>Serial Chứng thư</th>
                    <th>Người thực hiện</th>
                    <th>Các Hợp đồng</th>
                    <th>Thời điểm ký</th>
                  </tr>
                </thead>
                <tbody>
                  {pagedBulk.map(b => (
                    <tr key={b.id} className="clickable" title="Nhấp đúp để xem chi tiết" onDoubleClick={() => setDetailRow({ title: `Nhật ký lô ký ${b.batchGuid}`, row: b })}>
                      <td className="mono">{b.batchGuid}</td>
                      <td><span className="pill">{b.signMode}</span></td>
                      <td><span className="badge success">{b.successCount}/{b.totalContracts} thành công</span></td>
                      <td className="mono">{b.certSerial || '—'}</td>
                      <td>{b.actor}</td>
                      <td>{b.contractCodesSummary || '—'}</td>
                      <td>{fmtDateTime(b.executedAtUtc)}</td>
                    </tr>
                  ))}
                  {pagedBulk.length === 0 && <tr><td colSpan={7} className="center muted">Chưa có nhật ký ký lô.</td></tr>}
                </tbody>
              </table>
            </div>
            <Pager page={bulkPage} pageSize={bulkPageSize} total={bulkAudits.length} onPage={setBulkPage} onPageSize={sz => { setBulkPage(0); setBulkPageSize(sz) }} />
          </>
        )}

        {tab === 'clauses' && (
          <>
            <div className="filter-bar">
              <div className="f-item" style={{ flex: 1 }}>
                <label>Tìm theo mã, tiêu đề hoặc nội dung điều khoản</label>
                <input value={clauseFilters.q} onChange={e => setClauseFilters(p => ({ ...p, q: e.target.value }))} />
              </div>
              <div className="f-item">
                <label>Nhóm điều khoản</label>
                <select value={clauseFilters.category} onChange={e => setClauseFilters(p => ({ ...p, category: e.target.value }))}>
                  <option value="">Tất cả nhóm</option>
                  {CATEGORIES.map(c => <option key={c} value={c}>{c}</option>)}
                </select>
              </div>
              <label style={{ display: 'flex', alignItems: 'center', gap: 6, marginBottom: 8 }}>
                <input type="checkbox" checked={clauseFilters.currentOnly} onChange={e => setClauseFilters(p => ({ ...p, currentOnly: e.target.checked }))} />
                Chỉ bản hiện hành
              </label>
              <button type="button" className="btn sm" onClick={() => { setClPage(0); loadClauses(clauseFilters) }}>Lọc</button>
              <button type="button" className="btn success sm" onClick={() => setClauseModal({
                clauseCode: 'CL-PAY-01', title: 'Điều khoản Thanh toán & Phạt chậm trả', category: 'PAYMENT',
                body: 'Thanh toán chuyển khoản trong 10 ngày làm việc kể từ ngày xuất hóa đơn điện tử.',
                changeSummary: 'Cập nhật thời hạn thanh toán theo chính sách mới',
              })}>+ Phát hành phiên bản mới</button>
            </div>

            <div className="table-wrap">
              <table>
                <thead>
                  <tr>
                    <th>Mã điều khoản</th>
                    <th>Phiên bản</th>
                    <th>Nhóm</th>
                    <th>Tiêu đề &amp; Thay đổi</th>
                    <th>Ngày hiệu lực</th>
                    <th>Trạng thái</th>
                    <th>Thao tác</th>
                  </tr>
                </thead>
                <tbody>
                  {pagedClauses.map(cl => (
                    <tr key={cl.id} className="clickable" title="Nhấp đúp để xem chi tiết" onDoubleClick={() => setDetailRow({ title: `${cl.clauseCode} (${cl.versionTag})`, row: cl })}>
                      <td className="mono"><b>{cl.clauseCode}</b></td>
                      <td><span className="pill">{cl.versionTag}</span></td>
                      <td>{cl.category}</td>
                      <td>
                        <div><b>{cl.title}</b></div>
                        <div className="muted" style={{ fontSize: 11.5 }}>{cl.changeSummary || cl.body}</div>
                      </td>
                      <td>{fmtDate(cl.effectiveFrom)}</td>
                      <td><StatusBadge value={cl.isCurrent ? 'ACTIVE' : 'INACTIVE'} /></td>
                      <td onClick={e => e.stopPropagation()}>
                        <button type="button" className="btn ghost xs" onClick={() => setClauseModal({
                          clauseCode: cl.clauseCode, title: cl.title, category: cl.category,
                          body: cl.body, changeSummary: `Nâng cấp từ ${cl.versionTag}`,
                        })}>Lên phiên bản mới</button>
                      </td>
                    </tr>
                  ))}
                  {pagedClauses.length === 0 && <tr><td colSpan={7} className="center muted">Chưa có điều khoản mẫu.</td></tr>}
                </tbody>
              </table>
            </div>
            <Pager page={clPage} pageSize={clPageSize} total={clauses.length} onPage={setClPage} onPageSize={sz => { setClPage(0); setClPageSize(sz) }} />
          </>
        )}
      </div>

      {selectedContract && (
        <DetailDrawer
          title={`Quy trình Hợp đồng — ${selectedContract.code}`}
          subtitle={`${selectedContract.workflowStage} · Chế độ ${selectedContract.signingMode}`}
          onClose={() => setSelectedContract(null)}
          footer={
            <>
              <button type="button" className="btn gray sm" onClick={() => setSelectedContract(null)}>Đóng</button>
              {selectedContract.workflowStage !== 'Terminated' && (
                <button type="button" className="btn danger sm" onClick={async () => {
                  const r = await api.proTerminate(selectedContract.id, { targetStage: 'Terminated', reason: 'Chấm dứt trên cổng quản trị' })
                  flash(true, r.msg)
                  setSelectedContract(null)
                  loadWorkflows()
                }}>Chấm dứt HĐ</button>
              )}
            </>
          }
        >
          <DetailFieldGrid record={selectedContract} exclude={['parties']} />
          <div className="section-h"><span>Lịch sử chuyển trạng thái quy trình ({audits.length})</span></div>
          {audits.length === 0 ? <div className="muted">Chưa có nhật ký chuyển bước cho hồ sơ này.</div> : (
            <div className="table-wrap">
              <table>
                <thead><tr><th>Thời gian</th><th>Từ → Đến</th><th>Hành động</th><th>Người thực hiện</th><th>Ghi chú</th></tr></thead>
                <tbody>
                  {audits.map(a => (
                    <tr key={a.id}>
                      <td>{fmtDateTime(a.createdAtUtc)}</td>
                      <td className="mono">{a.fromStage} → {a.toStage}</td>
                      <td className="mono">{a.action}</td>
                      <td>{a.actor}</td>
                      <td>{a.note || '—'}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          )}
        </DetailDrawer>
      )}

      {amendModal && (
        <Modal title={`Lập Phụ lục sửa đổi từ ${amendModal.code}`} onClose={() => setAmendModal(null)}
          footer={<><button type="button" className="btn gray" onClick={() => setAmendModal(null)}>Hủy</button><button type="submit" form="amend-form" className="btn">Ban hành Phụ lục</button></>}>
          <form id="amend-form" onSubmit={submitAmend} className="form-grid">
            <div style={{ gridColumn: '1 / -1' }}><label>Tiêu đề phụ lục *</label><input required value={amendModal.title} onChange={e => setAmendModal(p => ({ ...p, title: e.target.value }))} /></div>
            <div><label>Giá trị mới (VND)</label><input type="number" value={amendModal.newValue} onChange={e => setAmendModal(p => ({ ...p, newValue: e.target.value }))} /></div>
            <div><label>Lý do sửa đổi *</label><input required value={amendModal.reason} onChange={e => setAmendModal(p => ({ ...p, reason: e.target.value }))} /></div>
            <div style={{ gridColumn: '1 / -1' }}><label>Điều khoản bổ sung</label><textarea rows={3} value={amendModal.bodyAppend} onChange={e => setAmendModal(p => ({ ...p, bodyAppend: e.target.value }))} /></div>
          </form>
        </Modal>
      )}

      {renewModal && (
        <Modal title={`Gia hạn Hợp đồng — ${renewModal.code}`} onClose={() => setRenewModal(null)}
          footer={<><button type="button" className="btn gray" onClick={() => setRenewModal(null)}>Hủy</button><button type="submit" form="renew-form" className="btn success">Tạo HĐ Gia hạn</button></>}>
          <form id="renew-form" onSubmit={submitRenew} className="form-grid">
            <div><label>Ngày hiệu lực mới</label><input type="date" required value={renewModal.start} onChange={e => setRenewModal(p => ({ ...p, start: e.target.value }))} /></div>
            <div><label>Ngày hết hạn mới</label><input type="date" required value={renewModal.end} onChange={e => setRenewModal(p => ({ ...p, end: e.target.value }))} /></div>
            <div><label>Giá trị tái ký</label><input type="number" value={renewModal.newValue} onChange={e => setRenewModal(p => ({ ...p, newValue: e.target.value }))} /></div>
            <div><label>Ghi chú gia hạn</label><input value={renewModal.note} onChange={e => setRenewModal(p => ({ ...p, note: e.target.value }))} /></div>
          </form>
        </Modal>
      )}

      {clauseModal && (
        <Modal title="Phát hành Phiên bản Điều khoản Chuẩn" onClose={() => setClauseModal(null)}
          footer={<><button type="button" className="btn gray" onClick={() => setClauseModal(null)}>Hủy</button><button type="submit" form="clause-form" className="btn">Phát hành phiên bản</button></>}>
          <form id="clause-form" onSubmit={submitClauseVersion} className="form-grid">
            <div><label>Mã điều khoản *</label><input required value={clauseModal.clauseCode} onChange={e => setClauseModal(p => ({ ...p, clauseCode: e.target.value }))} /></div>
            <div><label>Nhóm</label>
              <select value={clauseModal.category} onChange={e => setClauseModal(p => ({ ...p, category: e.target.value }))}>
                {CATEGORIES.map(c => <option key={c} value={c}>{c}</option>)}
              </select>
            </div>
            <div style={{ gridColumn: '1 / -1' }}><label>Tiêu đề điều khoản *</label><input required value={clauseModal.title} onChange={e => setClauseModal(p => ({ ...p, title: e.target.value }))} /></div>
            <div style={{ gridColumn: '1 / -1' }}><label>Nội dung điều khoản *</label><textarea required rows={3} value={clauseModal.body} onChange={e => setClauseModal(p => ({ ...p, body: e.target.value }))} /></div>
            <div style={{ gridColumn: '1 / -1' }}><label>Tóm tắt thay đổi</label><input value={clauseModal.changeSummary} onChange={e => setClauseModal(p => ({ ...p, changeSummary: e.target.value }))} /></div>
          </form>
        </Modal>
      )}

      {detailRow && (
        <DetailDrawer title={detailRow.title} onClose={() => setDetailRow(null)} footer={<button type="button" className="btn gray sm" onClick={() => setDetailRow(null)}>Đóng</button>}>
          <DetailFieldGrid record={detailRow.row} />
        </DetailDrawer>
      )}
    </div>
  )
}
