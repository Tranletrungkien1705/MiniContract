/** Trang chủ MiniContract: phòng lưu trữ, mỗi ngăn tủ là một trạng thái hợp đồng. */
import React, { useEffect, useMemo, useState } from 'react'
import { Link, useNavigate } from 'react-router-dom'
import { api, contractPdfUrl, exportTablePdf, exportTableXlsx, fmtDate, fmtMoney, fmtNum } from '../api'
import { Part, useSources } from '../components/DashPart'
import { useSuiteMotionPolicy } from '../components/contractMotion.jsx'
import { openPdfPreview } from '../components/PdfPreviewModal'
import { VinaScene } from '../scene/VinaScene'
import { VinaWorkflowMap, useVinaPageExport } from '../vinacore-ui/index.js'

const SOURCES = {
  dash: () => api.dashboard().then(r => r.data), summary: () => api.dashboardSummary(), analytics: () => api.dashboardAnalytics(),
  recent: () => api.contracts({ page: 0, pageSize: 7 }).then(r => r.items || []), renewals: () => api.proRenewals(90),
  templates: () => api.tempContracts({ page: 0, pageSize: 1 }).then(r => r.totalCount ?? 0)
}
const DRAWERS = { Draft: ['Bản nháp', '#8a6a3c'], Sent: ['Chờ ký', '#2f6690'], PartiallySigned: ['Đang ký', '#b56a10'], Completed: ['Đã ký xong', '#2f6b45'], Cancelled: ['Đã hủy', '#9b2f27'] }
const TYPES = { MB: 'Mua bán', DL: 'Đại lý', DV: 'Dịch vụ', TH: 'Thuê', PL: 'Phụ lục', LD: 'Lao động', NT: 'Nguyên tắc', KHAC: 'Khác' }
const STATES = [['Bản nháp', 'off'], ['Chờ ký', 'move'], ['Đang ký', 'wait'], ['Đã ký xong', 'good'], ['Đã hủy', 'bad']]
const short = (v) => v >= 1e9 ? `${(v / 1e9).toLocaleString('vi-VN', { maximumFractionDigits: 2 })} tỷ` : v >= 1e6 ? `${(v / 1e6).toLocaleString('vi-VN', { maximumFractionDigits: 0 })} triệu` : fmtMoney(v)

export default function DashboardPage() {
  const nav = useNavigate()
  const archiveMotion = (useSuiteMotionPolicy() & 2) !== 0
  const [tick, setTick] = useState(0)
  const [of, part] = useSources(SOURCES, tick)
  useEffect(() => {
    const onRefresh = () => setTick(n => n + 1)
    window.addEventListener('vinacore:refresh', onRefresh)
    return () => window.removeEventListener('vinacore:refresh', onRefresh)
  }, [])
  const dash = of('dash'); const summary = of('summary'); const analytics = of('analytics'); const renewalDash = of('renewals'); const recent = of('recent') || []
  const counts = { templates: of('templates') }

  const licenses = summary?.licenses || []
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

  const drawers = useMemo(() => (analytics?.byStatus || []).filter(s => DRAWERS[s.key]).map(s => ({ label: DRAWERS[s.key][0], count: s.value, color: DRAWERS[s.key][1] })), [analytics])
  const hasArchiveRecords = drawers.some(d => d.count > 0)
  const scene = useMemo(() => ({ items: drawers }), [drawers])
  const jobs = [
    ['renewals', renewalDash?.expiredCount, 'đã quá hạn, chưa gia hạn', '/governance?tab=renewals', 'bad'],
    ['dash', dash?.awaitingSign, 'đang chờ các bên ký', '/contracts/sign-multi'],
    ['summary', summary?.pendingForUser, 'chờ bạn duyệt', '/governance?tab=workflow'],
    ['dash', dash?.draft, 'bản nháp chưa gửi', '/contracts']
  ]
  const months = analytics?.byMonth || []; const types = [...(analytics?.byType || [])].sort((x, y) => y.value - x.value)
  const monthMax = Math.max(1, ...months.map(m => m.value)); const typeMax = Math.max(1, ...types.map(x => x.value))
  const due = (renewalDash?.alerts || []).slice(0, 5)

  return (
    <div className="lt" data-dash="dai-ngang">
      <section className="lt-desk">
        <div className="lt-hero">
          <Part {...part('renewals')} height={120}>
            <p className="lt-number">{fmtNum(renewalDash?.within30DaysCount)}</p>
            <h2>Hợp đồng sắp hết hạn<small>trong 30 ngày tới</small></h2>
          </Part>
        </div>
        <ul className="lt-jobs">{jobs.map(([src, n, label, to, tone]) => (
          <li key={label}><Part {...part(src)} height={70}><Link to={to}><strong className={n > 0 ? tone : ''}>{fmtNum(n)}</strong><span>{label}</span></Link></Part></li>
        ))}</ul>
      </section>

      <section className="lt-archive" aria-label="Hồ sơ theo trạng thái">
        <h3>Hồ sơ theo trạng thái</h3>
        <Part {...part('analytics')} height={120}>
          {archiveMotion && hasArchiveRecords ? (
            <VinaScene className="lt-scene" label="Tủ hồ sơ hợp đồng theo trạng thái" load={() => import('../scene/archive.js')} data={scene}
        items={drawers.map(d => ({ label: d.label, note: `${fmtNum(d.count)} hợp đồng` }))} onPick={() => nav('/contracts')} />
          ) : (
            <div className="lt-archive-static" role="group" aria-label="Trạng thái hợp đồng">
              {hasArchiveRecords ? drawers.map(d => <button key={d.label} type="button" onClick={() => nav('/contracts')}>{d.label}<span>{fmtNum(d.count)} hợp đồng · Xem danh sách</span></button>) : <p>Chưa có hồ sơ theo trạng thái.</p>}
            </div>
          )}
        </Part>
      </section>

      <div className="lt-page">
        <section>
          <header className="lt-head"><h3>Tới hạn trong 90 ngày</h3><Link className="dash-link" to="/governance?tab=renewals">Mở danh sách gia hạn</Link></header>
          <Part {...part('renewals')} height={280}>
            {due.length === 0 ? <p>Chưa có hợp đồng nào tới hạn.</p> : (
              <ol className="lt-due">{due.map(c => (
                <li key={c.contractId}><Link to={`/contracts/${c.contractId}`}>
                  <b className={c.daysRemaining < 0 ? 'bad' : c.daysRemaining <= 30 ? 'wait' : ''}>{c.daysRemaining < 0 ? `Quá ${-c.daysRemaining} ngày` : `Còn ${c.daysRemaining} ngày`}</b>
                  <span>{c.title}<small>{(c.partyNames || []).slice(-1)[0]}</small></span><em>{c.value > 0 ? short(c.value) : ''}</em>
                </Link></li>
              ))}</ol>
            )}
          </Part>
        </section>

        <section className="lt-pair">
          <div>
            <h3>Hợp đồng lập mỗi tháng</h3>
            <Part {...part('analytics')} height={230}>
              <div className="lt-months" role="img" aria-label={months.map(m => `${m.label}: ${m.value} hợp đồng, ${fmtMoney(m.amount)}`).join('; ')}>
                {months.map(m => <div key={m.label} title={`${m.label}: ${fmtMoney(m.amount)}`}><b>{m.value}</b><i style={{ height: `${m.value / monthMax * 150}px` }} /><span>{m.label.split('/')[0]}</span></div>)}
              </div>
            </Part>
          </div>
          <div>
            <h3>Theo loại hợp đồng</h3>
            <Part {...part('analytics')} height={230}>
              <ul className="lt-types">{types.map(x => <li key={x.label}><span>{TYPES[x.label] || x.label}</span><i><em style={{ width: `${x.value / typeMax * 100}%` }} /></i><b>{x.value}</b><small>{short(x.amount)}</small></li>)}</ul>
            </Part>
          </div>
        </section>

        <section>
          <header className="lt-head"><h3>Hợp đồng mới lập</h3><Link className="dash-link" to="/contracts">Mở tất cả</Link></header>
          <Part {...part('recent')} height={380}>
            <div className="lt-scroll" data-no-row-detail="true"><table className="lt-table">
              <thead><tr><th>Hợp đồng</th><th>Ngày lập</th><th>Đã ký</th><th>Trạng thái</th><th className="n">Giá trị</th><th /></tr></thead>
              <tbody>
                {recent.map(c => { const [state, tone] = STATES[c.status] || [c.statusText, 'off']; return (
                  <tr key={c.id} onClick={() => nav(`/contracts/${c.id}`)}>
                    <td><button type="button" className="lt-open" onClick={e => { e.stopPropagation(); nav(`/contracts/${c.id}`) }}>{c.title}</button><small>{c.contractNo || c.code}</small></td>
                    <td>{fmtDate(c.createdAt)}</td><td>{c.parties ? `${c.signed} trên ${c.parties} bên` : 'chưa có bên ký'}</td><td className={tone}>{state}</td><td className="n">{fmtMoney(c.value, c.currencyCode)}</td>
                    <td className="n"><button type="button" className="btn ghost xs" aria-label={`Xem PDF ${c.code}`} onClick={e => { e.stopPropagation(); openPdfPreview({ url: contractPdfUrl(c.id, true), title: `Hợp đồng ${c.contractNo || c.code}: ${c.title}`, fileName: `HopDong-${c.code || c.id}.pdf` }) }}>Xem PDF</button></td>
                  </tr>
                ) })}
                {recent.length === 0 && <tr><td colSpan={6}>Chưa có hợp đồng nào.</td></tr>}
              </tbody>
            </table></div>
          </Part>
        </section>

        <section className="lt-quota">
          <h3>Hạn mức hợp đồng</h3>
          <Part {...part('summary')} height={80}>
            {licenses.length === 0 ? <p>Chưa có gói hợp đồng nào.</p> : licenses.map((l, i) => <p key={i}>Mã số thuế {l.mst}: còn <b>{fmtNum(l.qtyRemain)}</b> hợp đồng, đã dùng {fmtNum(l.totalQtyUsed)}. <Link className="dash-link" to="/system-ops">Xem gói</Link></p>)}
          </Part>
        </section>

        <VinaWorkflowMap title="Quy trình hợp đồng" steps={workflowSteps} activeStepId={(renewalDash?.expiredCount ?? 0) > 0 ? 'b6' : (dash?.awaitingSign ?? 0) > 0 ? 'b4' : 'b1'}
          onSelectStep={(step) => { const target = step?.route || step?.to; if (target) nav(target) }} />
      </div>
    </div>
  )
}
