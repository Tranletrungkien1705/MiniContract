/**
 * DashboardPage.jsx — Bảng điều khiển Tổng quan Hợp đồng điện tử QContract eSign Pro.
 * Hiển thị KPI điều hành, Biểu đồ cột theo loại/tháng, Biểu đồ tròn Donut theo trạng thái,
 * Hộp thư hợp đồng chờ ký và Hạn mức License.
 */
import React, { useEffect, useMemo, useState } from 'react'
import { useNavigate } from 'react-router-dom'
import { api, contractPdfUrl, exportTablePdf, exportTableXlsx, fmtDate, fmtMoney, fmtNum } from '../api'
import { EnterpriseBarChart, EnterpriseDonutChart, Icon } from '../components/EnterprisePrimitives'
import { openPdfPreview } from '../components/PdfPreviewModal'
import { DetailDrawer, DetailFieldGrid, StatusBadge } from '../components/UiKit'
import { VinaWorkflowMap, useVinaPageExport } from '../vinacore-ui/index.js'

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

  useEffect(() => {
    load()
    const onRefresh = () => load()
    window.addEventListener('vinacore:refresh', onRefresh)
    return () => window.removeEventListener('vinacore:refresh', onRefresh)
  }, [])

  const licenses = summary?.licenses || []
  const barData = chartMode === 'type' ? (analytics?.byType || []) : (analytics?.byMonth || [])
  const donutSlices = analytics?.byStatus || []
  const pendingInbox = analytics?.pendingInbox || []
  const renewalPendingCount = (renewalDash?.within30DaysCount ?? 0) + (renewalDash?.expiredCount ?? 0)

  const buildDashboardPayload = () => {
    const kpiRows = [
      { nhom: 'KPI', chiTieu: 'Tổng hợp đồng điện tử', giaTri: dash?.total ?? 0, ghiChu: 'Tổng số hợp đồng' },
      { nhom: 'KPI', chiTieu: 'Đang chờ ký (Inbox)', giaTri: dash?.awaitingSign ?? 0, ghiChu: 'Cần xử lý ký số' },
      { nhom: 'KPI', chiTieu: 'Đã ký hoàn tất', giaTri: dash?.completed ?? 0, ghiChu: 'Đủ chữ ký các bên' },
      { nhom: 'KPI', chiTieu: 'Tổng giá trị hợp đồng', giaTri: dash?.totalValue ?? 0, ghiChu: 'VND' },
      { nhom: 'KPI', chiTieu: 'Cảnh báo gia hạn <=30 ngày & quá hạn', giaTri: renewalPendingCount, ghiChu: 'Cần tái ký' },
    ]
    const recentRows = recent.map(c => ({
      nhom: 'Hợp đồng gần nhất',
      chiTieu: `${c.code || ''} · ${c.contractNo || ''}`,
      giaTri: c.value ?? 0,
      ghiChu: `${c.title || ''} (${c.statusName || c.status || ''})`,
    }))
    return {
      title: 'Tổng quan Điều hành Hợp đồng Điện tử',
      subtitle: `Chỉ số KPI & Hợp đồng gần nhất · Cập nhật ${new Date().toLocaleString('vi-VN')}`,
      fileName: 'TongQuanHopDong',
      columns: [
        { key: 'nhom', label: 'Nhóm' },
        { key: 'chiTieu', label: 'Chỉ tiêu / Mã HĐ' },
        { key: 'giaTri', label: 'Giá trị' },
        { key: 'ghiChu', label: 'Diễn giải' },
      ],
      rows: [...kpiRows, ...recentRows],
    }
  }

  useVinaPageExport({
    title: 'Tổng quan Điều hành Hợp đồng Điện tử',
    onExcel: () => exportTableXlsx(buildDashboardPayload()),
    onPdf: () => exportTablePdf(buildDashboardPayload()),
  }, [dash, recent, renewalPendingCount])

  const workflowSteps = useMemo(() => ([
    {
      id: 'b1',
      stepNo: 1,
      phase: 'input',
      title: 'Chọn Mẫu HĐ & Soạn thảo',
      subtitle: 'Chọn mẫu HĐDV chuẩn/doanh nghiệp, chèn điều khoản & khởi tạo dự thảo.',
      role: 'Kinh doanh',
      count: (counts?.templates ?? 0) + (dash?.draft ?? 0),
      countLabel: 'mẫu & nháp',
      status: 'ok',
      to: '/service-templates',
    },
    {
      id: 'b2',
      stepNo: 2,
      phase: 'approve',
      title: 'Trình duyệt Nội bộ & Ma trận Phê duyệt',
      subtitle: 'Kiểm soát Pháp chế (Checker), đối chiếu phiên bản điều khoản & định tuyến ký.',
      role: 'Pháp chế',
      count: summary?.pendingForUser ?? 0,
      countLabel: 'chờ duyệt',
      pendingCount: summary?.pendingForUser ?? 0,
      status: (summary?.pendingForUser ?? 0) > 0 ? 'warn' : 'ok',
      to: '/governance?tab=workflow',
      passLabel: 'Duyệt nội bộ → Xác thực OTP',
      passRoute: '/esign-portal?tab=otp',
      failLabel: 'Trả về Soạn thảo / Sửa HĐ',
      failRoute: '/contracts',
    },
    {
      id: 'b3',
      stepNo: 3,
      phase: 'process',
      title: 'Gửi Đối tác & Xác thực eKYC/OTP',
      subtitle: 'Phát hành phiên ký qua Email/Zalo ZNS, cấp mã OTP & xác thực danh tính.',
      role: 'Vận hành',
      count: summary?.pendingForOther ?? 0,
      countLabel: 'chờ OTP',
      pendingCount: summary?.pendingForOther ?? 0,
      status: (summary?.pendingForOther ?? 0) > 0 ? 'warn' : 'ok',
      to: '/esign-portal?tab=otp',
      passLabel: 'Đã xác thực → Ký số nội bộ',
      passRoute: '/contracts/sign-multi',
      failLabel: 'Kiểm tra lại Email/Zalo đối tác',
      failRoute: '/contract-parties',
    },
    {
      id: 'b4',
      stepNo: 4,
      phase: 'process',
      title: 'Ký số PAdES/USB/SmartCA Nội bộ',
      subtitle: 'Ký số hàng loạt bằng USB Token, Server HSM hoặc Remote CA nội bộ.',
      role: 'Lãnh đạo',
      count: dash?.awaitingSign ?? 0,
      countLabel: 'chờ ký',
      pendingCount: dash?.awaitingSign ?? 0,
      status: (dash?.awaitingSign ?? 0) > 0 ? 'warn' : 'ok',
      to: '/contracts/sign-multi',
      passLabel: 'Đã ký → Gửi đối tác & CeCA',
      passRoute: '/esign-workbench?tab=processing',
      failLabel: 'Kiểm tra Chứng thư số / Chi nhánh',
      failRoute: '/org-branches',
    },
    {
      id: 'b5',
      stepNo: 5,
      phase: 'approve',
      title: 'Ký số Đối tác & Chứng thực CeCA',
      subtitle: 'Đối tác hoàn tất ký số trên Cổng eSign, kiểm thử chứng thư & trục CeCA.',
      role: 'Đối tác',
      count: pendingInbox.length,
      countLabel: 'chờ đối tác',
      status: pendingInbox.length > 0 ? 'warn' : 'ok',
      to: '/esign-workbench?tab=processing',
      passLabel: 'Hoàn tất ký → Theo dõi Thanh toán',
      passRoute: '/governance?tab=renewals',
      failLabel: 'Từ chối / Nhắc ký lại Cổng',
      failRoute: '/esign-portal?tab=portal',
    },
    {
      id: 'b6',
      stepNo: 6,
      phase: 'finance',
      title: 'Theo dõi Đợt Thanh toán & Gia hạn',
      subtitle: 'Giám sát công nợ hợp đồng, cảnh báo sắp/quá hạn 30/60/90 ngày & tái ký.',
      role: 'Kế toán',
      count: renewalPendingCount,
      countLabel: 'cần gia hạn',
      pendingCount: renewalPendingCount,
      status: (renewalDash?.expiredCount ?? 0) > 0 ? 'danger' : (renewalDash?.within30DaysCount ?? 0) > 0 ? 'warn' : 'ok',
      to: '/governance?tab=renewals',
      passLabel: 'Lưu kho & Xuất Báo cáo SLA',
      passRoute: '/document-vault',
      failLabel: 'Xem HĐ Quá hạn / Thanh lý',
      failRoute: '/contracts',
    },
    {
      id: 'b7',
      stepNo: 7,
      phase: 'done',
      title: 'Lưu trữ Số, Tra cứu & Báo cáo SLA',
      subtitle: 'Lưu kho hồ sơ đã ký, truy xuất Nhật ký theo dõi thay đổi & xuất báo cáo SLA/BI.',
      role: 'Quản lý',
      count: dash?.completed ?? 0,
      countLabel: 'hoàn tất',
      status: 'ok',
      to: '/document-vault',
    },
  ]), [counts, dash, summary, pendingInbox.length, renewalDash, renewalPendingCount])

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
      <VinaWorkflowMap
        title="Bản đồ Luồng Hợp đồng Điện tử & Ký số 7 Bước"
        subtitle="Từ Chọn mẫu & Soạn thảo → Duyệt nội bộ → eKYC/OTP → Ký số PAdES/SmartCA → Chứng thực CeCA → Thanh toán & Gia hạn → Lưu trữ & Báo cáo SLA."
        steps={workflowSteps}
        activeStepId={(renewalDash?.expiredCount ?? 0) > 0 ? 'b6' : (dash?.awaitingSign ?? 0) > 0 ? 'b4' : 'b1'}
        onSelectStep={(step) => {
          const target = step?.route || step?.to
          if (target) nav(target)
        }}
      />

      <div className="card">
        <div className="card-header" style={{ marginBottom: 0, paddingBottom: 0, borderBottom: 'none' }}>
          <div>
            <h1 className="card-title">Trung tâm Điều hành Hợp đồng Điện tử</h1>
            <div className="muted" style={{ marginTop: 4 }}>
              Theo dõi tiến độ ký số đa bên (USB Token · Server HSM · Remote CA · OTP), phân bổ giá trị và hộp thư xử lý nhanh.
            </div>
          </div>
          <div className="row">
            <button type="button" className="btn sm" onClick={() => nav('/contracts/new')}>+ Lập Hợp đồng mới</button>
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
          <div className="table-wrap" data-no-row-detail="true">
            <table data-no-row-detail="true">
              <thead>
                <tr><th>Mã HĐ</th><th>Tiêu đề hợp đồng</th><th>Phương thức</th><th className="right">Đã ký</th><th>Trạng thái</th><th>PDF</th></tr>
              </thead>
              <tbody>
                {pendingInbox.map(item => (
                  <tr key={item.contractId} className="clickable" title="Nhấp đúp để mở không gian chi tiết hợp đồng" onDoubleClick={() => nav(`/contracts/${item.contractId}`)}>
                    <td className="mono">{item.code}</td>
                    <td><b>{item.title}</b><div className="muted" style={{ fontSize: 11 }}>{item.contractNo || 'Chưa cấp số'} · {fmtMoney(item.value, item.currencyCode)}</div></td>
                    <td><span className="pill">{item.signType}</span></td>
                    <td className="right tnum">{item.signedParties}/{item.totalParties}</td>
                    <td><StatusBadge value={item.statusText === 'Hoàn tất' ? 'COMPLETED' : item.statusText === 'Ký một phần' ? 'PARTIAL' : item.statusText === 'Chờ ký' ? 'PENDING' : 'DRAFT'} /></td>
                    <td onClick={e => e.stopPropagation()}>
                      <button
                        type="button"
                        className="btn ghost xs"
                        onClick={() => openPdfPreview({
                          url: contractPdfUrl(item.contractId, true),
                          title: `Hợp đồng ${item.contractNo || item.code} — ${item.title}`,
                          fileName: `HopDong-${item.code || item.contractId}.pdf`,
                        })}
                      >
                        Xem &amp; In PDF
                      </button>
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
                  <tr key={i} className="clickable" title="Nhấp đúp để xem chi tiết" onDoubleClick={() => setLicenseDetail(l)}>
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
        <div className="table-wrap" data-no-row-detail="true">
          <table data-no-row-detail="true">
            <thead>
              <tr><th>Mã HĐ</th><th>Số HĐ</th><th>Tiêu đề</th><th>Loại</th><th className="right">Giá trị</th><th className="right">Đã ký</th><th>Ngày tạo</th><th>Trạng thái</th><th>Thao tác</th></tr>
            </thead>
            <tbody>
              {recent.map(c => (
                <tr key={c.id} className="clickable" title="Nhấp đúp để mở không gian chi tiết hợp đồng" onDoubleClick={() => nav(`/contracts/${c.id}`)}>
                  <td className="mono">{c.code}</td>
                  <td className="mono">{c.contractNo || '—'}</td>
                  <td><b>{c.title}</b></td>
                  <td>{c.type || '—'}</td>
                  <td className="right tnum">{fmtMoney(c.value, c.currencyCode)}</td>
                  <td className="right tnum">{c.signed}/{c.parties}</td>
                  <td>{fmtDate(c.createdAt)}</td>
                  <td><StatusBadge value={c.status} /></td>
                  <td onClick={e => e.stopPropagation()}>
                    <button
                      type="button"
                      className="btn ghost xs"
                      onClick={() => openPdfPreview({
                        url: contractPdfUrl(c.id, true),
                        title: `Hợp đồng ${c.contractNo || c.code} — ${c.title}`,
                        fileName: `HopDong-${c.code || c.id}.pdf`,
                      })}
                    >
                      Xem &amp; In PDF
                    </button>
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
