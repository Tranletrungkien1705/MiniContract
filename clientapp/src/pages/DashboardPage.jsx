/**
 * DashboardPage.jsx — Bảng điều khiển Tổng quan Hợp đồng điện tử QContract eSign Pro.
 * Hiển thị KPI điều hành, Biểu đồ cột theo loại/tháng, Biểu đồ tròn Donut theo trạng thái,
 * Hộp thư hợp đồng chờ ký và Hạn mức License.
 */
import React, { useEffect, useState } from 'react'
import { useNavigate } from 'react-router-dom'
import { api, contractPdfUrl, exportContractsPdfUrl, exportContractsXlsxUrl, fmtDate, fmtMoney, fmtNum } from '../api'
import { EnterpriseBarChart, EnterpriseDonutChart, Icon } from '../components/EnterprisePrimitives'
import { DetailDrawer, DetailFieldGrid, StatusBadge } from '../components/UiKit'

/**
 * Trang Tổng quan điều hành hợp đồng điện tử.
 * @returns {JSX.Element}
 */
export default function DashboardPage() {
  const nav = useNavigate()
  const [dash, setDash] = useState(null)
  const [summary, setSummary] = useState(null)
  const [analytics, setAnalytics] = useState(null)
  const [counts, setCounts] = useState(null)
  const [renewalDash, setRenewalDash] = useState(null)
  const [recent, setRecent] = useState([])
  const [chartMode, setChartMode] = useState('type')
  const [licenseDetail, setLicenseDetail] = useState(null)
  const [err, setErr] = useState('')

  /** Tải toàn bộ số liệu tổng quan, phân tích biểu đồ và danh sách chờ ký */
  const load = async () => {
    setErr('')
    const [d, s, an, ct, cust, tpl, prd, org, ren] = await Promise.allSettled([
      api.dashboard(),
      api.dashboardSummary(),
      api.dashboardAnalytics(),
      api.contracts({ page: 0, pageSize: 8 }),
      api.customers({ page: 0, pageSize: 1 }),
      api.tempContracts({ page: 0, pageSize: 1 }),
      api.products({ page: 0, pageSize: 1 }),
      api.orgBranches({ page: 0, pageSize: 1 }),
      api.proRenewals(90),
    ])
    if (d.status === 'fulfilled') setDash({ ...d.value.data, cache: d.value.cache })
    else setErr(d.reason?.message || 'Lỗi tải tổng quan')
    if (s.status === 'fulfilled') setSummary(s.value)
    if (an.status === 'fulfilled') setAnalytics(an.value)
    if (ct.status === 'fulfilled') setRecent(ct.value.items || [])
    if (ren.status === 'fulfilled') setRenewalDash(ren.value)
    setCounts({
      customers: cust.status === 'fulfilled' ? (cust.value.totalCount ?? 0) : 0,
      templates: tpl.status === 'fulfilled' ? (tpl.value.totalCount ?? 0) : 0,
      products: prd.status === 'fulfilled' ? (prd.value.totalCount ?? 0) : 0,
      branches: org.status === 'fulfilled' ? (org.value.totalCount ?? 0) : 0,
    })
  }

  useEffect(() => { load() }, [])

  const licenses = summary?.licenses || []
  const barData = chartMode === 'type' ? (analytics?.byType || []) : (analytics?.byMonth || [])
  const donutSlices = analytics?.byStatus || []
  const pendingInbox = analytics?.pendingInbox || []

  const kpiCards = [
    { label: 'Tổng hợp đồng điện tử', val: dash ? fmtNum(dash.total) : '…', icon: 'order', to: '/contracts', sub: 'Quản lý vòng đời HĐ', delta: 'Hoạt động' },
    { label: 'Đang chờ ký (Inbox)', val: dash ? fmtNum(dash.awaitingSign) : '…', icon: 'signature', to: '/contracts/sign-multi', sub: 'Cần xử lý ký số', delta: 'Ưu tiên', color: 'var(--warn)' },
    { label: 'Đã ký hoàn tất', val: dash ? fmtNum(dash.completed) : '…', icon: 'fileCheck', to: '/contracts', sub: 'Đủ chữ ký các bên', delta: 'Hiệu lực', color: 'var(--ok)' },
    { label: 'Tổng giá trị hợp đồng', val: dash ? fmtMoney(dash.totalValue) : '…', icon: 'finance', to: '/reports', sub: 'Xem báo cáo tài chính', color: 'var(--brand)' },
    { label: 'Đối tác & Khách hàng', val: counts ? fmtNum(counts.customers) : '…', icon: 'users', to: '/customers', sub: 'Hồ sơ đối tác ký kết' },
    { label: 'Mẫu hợp đồng chuẩn', val: counts ? fmtNum(counts.templates) : '…', icon: 'layers', to: '/temp-contracts', sub: 'Sẵn sàng khởi tạo nhanh' },
  ]

  return (
    <div>
      <div className="card">
        <div className="card-header" style={{ marginBottom: 0, paddingBottom: 0, borderBottom: 'none' }}>
          <div>
            <h1 className="card-title">Trung tâm Điều hành Hợp đồng Điện tử</h1>
            <div className="muted" style={{ marginTop: 4 }}>
              Theo dõi tiến độ ký số đa bên (USB Token · Server HSM · Remote CA · OTP), phân bổ giá trị và hộp thư xử lý nhanh.
            </div>
          </div>
          <div className="row">
            <a className="btn ghost sm" href={exportContractsXlsxUrl()} download>
              <Icon name="excel" size={14} />
              <span>Xuất Excel (.xlsx)</span>
            </a>
            <a className="btn ghost sm" href={exportContractsPdfUrl()} target="_blank" rel="noreferrer">
              <Icon name="printer" size={14} />
              <span>In / Tải PDF</span>
            </a>
            <button type="button" className="btn sm" onClick={() => nav('/contracts?new=1')}>+ Lập Hợp đồng mới</button>
            <button type="button" className="btn ghost sm" onClick={() => nav('/governance')}>
              Quy trình &amp; Gia hạn ({(renewalDash?.within30DaysCount || 0) + (renewalDash?.expiredCount || 0)})
            </button>
            <button type="button" className="btn ghost sm" onClick={() => nav('/document-vault')}>Kho tài liệu</button>
            <button type="button" className="btn gray sm" onClick={load}>Làm mới</button>
          </div>
        </div>
        {err && <div className="flash err" style={{ marginTop: 12 }}>{err}</div>}
      </div>

      <div className="kpi-grid">
        {kpiCards.map((c, i) => (
          <div className="kpi" key={i} onClick={() => nav(c.to)}>
            <div className="kpi-top">
              <span className="kpi-label">{c.label}</span>
              <span className="kpi-icon"><Icon name={c.icon} size={17} /></span>
            </div>
            <div className="kpi-val" style={c.color ? { color: c.color } : undefined}>{c.val}</div>
            <div className="kpi-sub">
              <span>{c.sub}</span>
              {c.delta && <span className="delta-up">{c.delta}</span>}
            </div>
          </div>
        ))}
      </div>

      <div className="charts-grid">
        <div className="card">
          <div className="card-header">
            <div>
              <h2 className="card-title">
                {chartMode === 'type' ? 'Phân bổ Hợp đồng theo Loại nghiệp vụ' : 'Xu hướng Hợp đồng 6 tháng gần nhất'}
              </h2>
              <div className="muted">Thống kê trực tiếp từ dữ liệu hợp đồng hiện hành</div>
            </div>
            <div className="tabs" style={{ marginBottom: 0 }}>
              <button type="button" className={`tab-btn ${chartMode === 'type' ? 'active' : ''}`} onClick={() => setChartMode('type')}>Theo loại HĐ</button>
              <button type="button" className={`tab-btn ${chartMode === 'month' ? 'active' : ''}`} onClick={() => setChartMode('month')}>Theo tháng</button>
            </div>
          </div>
          <EnterpriseBarChart data={barData} height={220} />
          {summary && (
            <div className="dl" style={{ marginTop: 14, marginBottom: 0 }}>
              <div className="dl-item"><span className="k">Trong tuần</span><span className="v">{fmtNum(summary.contractDateInWeek)} HĐ · {fmtMoney(summary.valInWeek)}</span></div>
              <div className="dl-item"><span className="k">Trong tháng</span><span className="v">{fmtNum(summary.contractDateInMonth)} HĐ · {fmtMoney(summary.valInMonth)}</span></div>
              <div className="dl-item"><span className="k">Trong năm</span><span className="v">{fmtNum(summary.contractDateInYear)} HĐ · {fmtMoney(summary.valInYear)}</span></div>
              <div className="dl-item"><span className="k">Chờ ký nội bộ / Đối tác</span><span className="v">{fmtNum(summary.pendingForUser)} / {fmtNum(summary.pendingForOther)}</span></div>
            </div>
          )}
        </div>

        <div className="card">
          <div className="card-header">
            <div>
              <h2 className="card-title">Tỷ trọng Trạng thái Ký số</h2>
              <div className="muted">Nháp · Đã gửi · Đang ký · Hoàn tất</div>
            </div>
            <button type="button" className="btn ghost xs" onClick={() => nav('/reports')}>Báo cáo →</button>
          </div>
          <EnterpriseDonutChart slices={donutSlices} size={172} />
        </div>
      </div>

      <div className="charts-grid">
        <div className="card">
          <div className="card-header">
            <div>
              <h2 className="card-title">Hộp thư Hợp đồng Chờ ký &amp; Xử lý</h2>
              <div className="muted">Các hợp đồng cần phát hành hoặc hoàn thiện chữ ký đối tác</div>
            </div>
            <button type="button" className="btn ghost sm" onClick={() => nav('/contracts/sign-multi')}>Ký hàng loạt →</button>
          </div>
          <div className="table-wrap">
            <table>
              <thead>
                <tr><th>Mã HĐ</th><th>Tiêu đề hợp đồng</th><th>Phương thức</th><th className="right">Đã ký</th><th>Trạng thái</th><th>PDF</th></tr>
              </thead>
              <tbody>
                {pendingInbox.map(item => (
                  <tr key={item.contractId} className="clickable" onClick={() => nav(`/contracts?open=${item.contractId}`)}>
                    <td className="mono">{item.code}</td>
                    <td><b>{item.title}</b><div className="muted" style={{ fontSize: 11 }}>{item.contractNo || 'Chưa cấp số'} · {fmtMoney(item.value, item.currencyCode)}</div></td>
                    <td><span className="pill">{item.signType}</span></td>
                    <td className="right tnum">{item.signedParties}/{item.totalParties}</td>
                    <td><StatusBadge value={item.statusText === 'Hoàn tất' ? 'COMPLETED' : item.statusText === 'Ký một phần' ? 'PARTIAL' : item.statusText === 'Chờ ký' ? 'PENDING' : 'DRAFT'} /></td>
                    <td onClick={e => e.stopPropagation()}>
                      <a className="btn ghost xs" href={contractPdfUrl(item.contractId)} target="_blank" rel="noreferrer">PDF</a>
                    </td>
                  </tr>
                ))}
                {pendingInbox.length === 0 && <tr><td colSpan={6} className="center muted" style={{ padding: 18 }}>Tất cả hợp đồng đã được xử lý.</td></tr>}
              </tbody>
            </table>
          </div>
        </div>

        <div className="card">
          <div className="card-header">
            <div>
              <h2 className="card-title">Hạn mức Gói Hợp đồng Điện tử</h2>
              <div className="muted">Theo dõi số lượng phát hành theo MST</div>
            </div>
            <button type="button" className="btn ghost xs" onClick={() => nav('/system-ops')}>Cấu hình</button>
          </div>
          <div className="table-wrap">
            <table>
              <thead><tr><th>MST</th><th>Gói dịch vụ</th><th className="right">Cấp</th><th className="right">Đã dùng</th><th className="right">Còn lại</th></tr></thead>
              <tbody>
                {licenses.map((l, i) => (
                  <tr key={i} className="clickable" onClick={() => setLicenseDetail(l)}>
                    <td className="mono">{l.mst}</td>
                    <td>{l.licensePackage || 'Enterprise'}</td>
                    <td className="right tnum">{fmtNum(l.totalQty)}</td>
                    <td className="right tnum">{fmtNum(l.totalQtyUsed)}</td>
                    <td className="right tnum"><b>{fmtNum(l.qtyRemain)}</b></td>
                  </tr>
                ))}
                {licenses.length === 0 && <tr><td colSpan={5} className="center muted">Chưa có dữ liệu hạn mức.</td></tr>}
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
              <tr><th>Mã HĐ</th><th>Số HĐ</th><th>Tiêu đề</th><th>Loại</th><th className="right">Giá trị</th><th className="right">Đã ký</th><th>Ngày tạo</th><th>Trạng thái</th><th>Thao tác</th></tr>
            </thead>
            <tbody>
              {recent.map(c => (
                <tr key={c.id} className="clickable" onClick={() => nav(`/contracts?open=${c.id}`)}>
                  <td className="mono">{c.code}</td>
                  <td className="mono">{c.contractNo || '—'}</td>
                  <td><b>{c.title}</b></td>
                  <td>{c.type || '—'}</td>
                  <td className="right tnum">{fmtMoney(c.value, c.currencyCode)}</td>
                  <td className="right tnum">{c.signed}/{c.parties}</td>
                  <td>{fmtDate(c.createdAt)}</td>
                  <td><StatusBadge value={c.status} /></td>
                  <td onClick={e => e.stopPropagation()}>
                    <a className="btn ghost xs" href={contractPdfUrl(c.id)} target="_blank" rel="noreferrer">PDF</a>
                  </td>
                </tr>
              ))}
              {recent.length === 0 && <tr><td colSpan={9} className="center muted" style={{ padding: 18 }}>Chưa có hợp đồng.</td></tr>}
            </tbody>
          </table>
        </div>
      </div>

      {licenseDetail && (
        <DetailDrawer
          title={`Chi tiết Hạn mức License — ${licenseDetail.mst}`}
          onClose={() => setLicenseDetail(null)}
          footer={
            <>
              <button type="button" className="btn gray sm" onClick={() => setLicenseDetail(null)}>Đóng</button>
              <button type="button" className="btn sm" onClick={() => { setLicenseDetail(null); nav('/system-ops') }}>Quản lý License</button>
            </>
          }
        >
          <DetailFieldGrid record={licenseDetail} />
        </DetailDrawer>
      )}
    </div>
  )
}
