import React, { useEffect, useState } from 'react'
import { useNavigate } from 'react-router-dom'
import { api, fmtDate, fmtMoney, fmtNum } from '../api'
import { CATALOG_REGISTRY } from '../data/catalogRegistry'
import { REPORTS_CATALOG } from '../data/reportsCatalog'
import { StatusBadge } from '../components/UiKit'

export default function DashboardPage() {
  const nav = useNavigate()
  const [dash, setDash] = useState(null)
  const [summary, setSummary] = useState(null)
  const [counts, setCounts] = useState(null)
  const [recent, setRecent] = useState([])
  const [err, setErr] = useState('')

  const load = async () => {
    setErr('')
    const [d, s, ct, cust, tpl, ctype, prd, org] = await Promise.allSettled([
      api.dashboard(),
      api.dashboardSummary(),
      api.contracts({ page: 0, pageSize: 8 }),
      api.customers({ page: 0, pageSize: 1 }),
      api.tempContracts({ page: 0, pageSize: 1 }),
      api.list('/contract-types', { page: 0, pageSize: 1 }),
      api.products({ page: 0, pageSize: 1 }),
      api.orgBranches({ page: 0, pageSize: 1 }),
    ])
    if (d.status === 'fulfilled') setDash({ ...d.value.data, cache: d.value.cache })
    else setErr(d.reason?.message || 'Lỗi tải tổng quan')
    if (s.status === 'fulfilled') setSummary(s.value)
    if (ct.status === 'fulfilled') setRecent(ct.value.items || [])
    setCounts({
      contracts: ct.status === 'fulfilled' ? ct.value.total : 0,
      customers: cust.status === 'fulfilled' ? (cust.value.totalCount ?? 0) : 0,
      templates: tpl.status === 'fulfilled' ? (tpl.value.totalCount ?? 0) : 0,
      types: ctype.status === 'fulfilled' ? (ctype.value.total ?? 0) : 0,
      products: prd.status === 'fulfilled' ? (prd.value.totalCount ?? 0) : 0,
      branches: org.status === 'fulfilled' ? (org.value.totalCount ?? 0) : 0,
    })
  }

  useEffect(() => { load() }, [])

  const maxStatus = Math.max(1, ...(dash?.byStatus || []).map(x => x.count || 0))
  const licenses = summary?.licenses || []

  const cards = [
    { label: 'Tổng hợp đồng điện tử', val: dash ? fmtNum(dash.total) : '…', to: '/contracts', hint: 'Quản lý & Luồng ký' },
    { label: 'Hợp đồng Nháp (Draft)', val: dash ? fmtNum(dash.draft) : '…', to: '/contracts', hint: 'Chờ gửi ký' },
    { label: 'Đang chờ ký (Pending)', val: dash ? fmtNum(dash.awaitingSign) : '…', to: '/contracts/sign-multi', hint: 'Ký nhiều / Ký số', color: 'var(--warning)' },
    { label: 'Hoàn tất (Completed)', val: dash ? fmtNum(dash.completed) : '…', to: '/contracts', hint: 'Đã ký đủ các bên', color: 'var(--success)' },
    { label: 'Tổng giá trị hợp đồng', val: dash ? fmtMoney(dash.totalValue) : '…', to: '/reports', hint: 'Xem báo cáo giá trị', color: 'var(--primary)' },
    { label: 'Đối tác & Khách hàng', val: counts ? fmtNum(counts.customers) : '…', to: '/customers', hint: 'Mst_Customer' },
    { label: 'Mẫu hợp đồng (TempContract)', val: counts ? fmtNum(counts.templates) : '…', to: '/temp-contracts', hint: 'Contract_TempContract' },
    { label: 'Loại hợp đồng (ContractType)', val: counts ? fmtNum(counts.types) : '…', to: '/catalog/contract-types', hint: 'Mst_ContractType' },
    { label: 'Hàng hóa & BOM', val: counts ? fmtNum(counts.products) : '…', to: '/products', hint: 'Mst_Product & BOM' },
    { label: 'Chi nhánh & CKS (Mst_NNT)', val: counts ? fmtNum(counts.branches) : '…', to: '/org-branches', hint: 'Chứng thư số & Tổ chức' },
    { label: 'Danh mục Mst / LoadData', val: fmtNum(CATALOG_REGISTRY.length), to: '/catalog/provinces', hint: 'Địa chính · Lý do · Mẫu gửi' },
    { label: 'Trung tâm Báo cáo & CSV', val: fmtNum(REPORTS_CATALOG.length), to: '/reports', hint: '14 Báo cáo · Xuất CSV' },
  ]

  return (
    <div>
      <div className="card">
        <div className="card-header">
          <div>
            <h1 className="card-title">
              Tổng quan Hệ thống Hợp đồng điện tử MiniContract (QContract React SPA)
              {dash?.cache && <span className="pill" style={{ marginLeft: 8 }}>cache: {dash.cache}</span>}
            </h1>
            <div className="muted" style={{ marginTop: 4 }}>
              Kết nối trực tiếp REST API <span className="mono">/api/v1/*</span> · Ký số CKS / Server / Remote / OTP · Form đa dòng & Popup chọn mã.
            </div>
          </div>
          <div className="row">
            <button type="button" className="btn sm" onClick={() => nav('/contracts?new=1')}>+ Lập Hợp đồng</button>
            <button type="button" className="btn ghost sm" onClick={() => nav('/contracts/create-multi')}>Tạo HĐ hàng loạt</button>
            <button type="button" className="btn ghost sm" onClick={() => nav('/contracts/sign-multi')}>Ký nhiều HĐ</button>
            <button type="button" className="btn gray sm" onClick={load}>Làm mới</button>
          </div>
        </div>
        {err && <div className="flash err">{err}</div>}
      </div>

      <div className="kpi-grid">
        {cards.map((c, i) => (
          <div className="kpi" key={i} onClick={() => nav(c.to)}>
            <div className="l">{c.label}</div>
            <div className="v" style={c.color ? { color: c.color } : undefined}>{c.val}</div>
            <div className="s">{c.hint} →</div>
          </div>
        ))}
      </div>

      <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(360px, 1fr))', gap: 16 }}>
        <div className="card">
          <div className="card-header">
            <h2 className="card-title">Phân bổ Trạng thái Hợp đồng</h2>
            {summary && <span className="pill">Hôm nay: {fmtNum(summary.contractDateInDay)} HĐ · {fmtMoney(summary.valInDay)}</span>}
          </div>
          <div className="funnel">
            {(dash?.byStatus || []).map(x => (
              <div className="bar" key={x.status}>
                <div className="lbl">{x.status}</div>
                <div className="track">
                  <div className="fill" style={{ width: `${Math.round(((x.count || 0) / maxStatus) * 100)}%` }} />
                </div>
                <div className="n">{x.count}</div>
              </div>
            ))}
            {(!dash?.byStatus || dash.byStatus.length === 0) && <div className="muted">Đang tải dữ liệu...</div>}
          </div>
          {summary && (
            <div className="dl" style={{ marginTop: 12 }}>
              <div className="dl-item"><span className="k">Trong tuần</span><span className="v">{fmtNum(summary.contractDateInWeek)} HĐ · {fmtMoney(summary.valInWeek)}</span></div>
              <div className="dl-item"><span className="k">Trong tháng</span><span className="v">{fmtNum(summary.contractDateInMonth)} HĐ · {fmtMoney(summary.valInMonth)}</span></div>
              <div className="dl-item"><span className="k">Trong năm</span><span className="v">{fmtNum(summary.contractDateInYear)} HĐ · {fmtMoney(summary.valInYear)}</span></div>
              <div className="dl-item"><span className="k">Chờ ký nội bộ / Đối tác</span><span className="v">{fmtNum(summary.pendingForUser)} / {fmtNum(summary.pendingForOther)}</span></div>
            </div>
          )}
        </div>

        <div className="card">
          <div className="card-header">
            <h2 className="card-title">Hạn mức License Hợp đồng điện tử</h2>
            <button type="button" className="btn ghost xs" onClick={() => nav('/system-ops')}>Quản lý License</button>
          </div>
          <div className="table-wrap">
            <table>
              <thead><tr><th>MST</th><th>Gói</th><th className="right">Tổng cấp</th><th className="right">Đã dùng</th><th className="right">Còn lại</th></tr></thead>
              <tbody>
                {licenses.map((l, i) => (
                  <tr key={i}>
                    <td className="mono">{l.mst}</td>
                    <td>{l.licensePackage || '—'}</td>
                    <td className="right">{fmtNum(l.totalQty)}</td>
                    <td className="right">{fmtNum(l.totalQtyUsed)}</td>
                    <td className="right"><b>{fmtNum(l.qtyRemain)}</b></td>
                  </tr>
                ))}
                {licenses.length === 0 && <tr><td colSpan={5} className="center muted">Chưa có dữ liệu license.</td></tr>}
              </tbody>
            </table>
          </div>
        </div>
      </div>

      <div className="card">
        <div className="card-header">
          <h2 className="card-title">Hợp đồng gần đây</h2>
          <button type="button" className="btn ghost sm" onClick={() => nav('/contracts')}>Xem tất cả →</button>
        </div>
        <div className="table-wrap">
          <table>
            <thead>
              <tr><th>Mã HĐ</th><th>Số HĐ</th><th>Tiêu đề</th><th>Loại</th><th className="right">Giá trị</th><th className="right">Đã ký</th><th>Ngày tạo</th><th>Trạng thái</th></tr>
            </thead>
            <tbody>
              {recent.map(c => (
                <tr key={c.id} className="clickable" onClick={() => nav(`/contracts?open=${c.id}`)}>
                  <td className="mono">{c.code}</td>
                  <td className="mono">{c.contractNo || '—'}</td>
                  <td><b>{c.title}</b></td>
                  <td>{c.type || '—'}</td>
                  <td className="right">{fmtMoney(c.value, c.currencyCode)}</td>
                  <td className="right">{c.signed}/{c.parties}</td>
                  <td>{fmtDate(c.createdAt)}</td>
                  <td><StatusBadge value={c.status} /></td>
                </tr>
              ))}
              {recent.length === 0 && <tr><td colSpan={8} className="center muted" style={{ padding: 18 }}>Chưa có hợp đồng.</td></tr>}
            </tbody>
          </table>
        </div>
      </div>

      <div className="card">
        <div className="card-header"><h2 className="card-title">Quy trình Hợp đồng điện tử chuẩn đầu-cuối (End-to-End QContract)</h2></div>
        <div className="row" style={{ flexWrap: 'wrap', gap: 8 }}>
          <button type="button" className="btn ghost sm" onClick={() => nav('/catalog/contract-types')}>1. Loại HĐ (Mst_ContractType)</button>
          <span className="muted">→</span>
          <button type="button" className="btn ghost sm" onClick={() => nav('/customers')}>2. Đối tác / KH (Mst_Customer)</button>
          <span className="muted">→</span>
          <button type="button" className="btn ghost sm" onClick={() => nav('/temp-contracts')}>3. Mẫu HĐ (TempContract)</button>
          <span className="muted">→</span>
          <button type="button" className="btn ghost sm" onClick={() => nav('/contracts?new=1')}>4. Lập HĐ Đa dòng & Popup</button>
          <span className="muted">→</span>
          <button type="button" className="btn ghost sm" onClick={() => nav('/contracts')}>5. Gửi ký & Luồng ký CKS / OTP</button>
          <span className="muted">→</span>
          <button type="button" className="btn ghost sm" onClick={() => nav('/esign-portal')}>6. Cổng ký Đối tác & QR</button>
          <span className="muted">→</span>
          <button type="button" className="btn ghost sm" onClick={() => nav('/reports')}>7. Báo cáo & Xuất CSV</button>
        </div>
      </div>
    </div>
  )
}
