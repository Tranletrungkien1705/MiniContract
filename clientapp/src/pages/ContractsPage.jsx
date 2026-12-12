/**
 * ContractsPage.jsx — Danh sách Quản lý Hợp đồng Điện tử (Wave 2 Tier-A Full-Page Navigation).
 * Mọi thao tác Tạo mới (+ Lập Hợp đồng mới), Xem chi tiết, Nhấp đúp dòng, Ký điện tử đều điều hướng
 * trực tiếp sang không gian toàn trang /contracts/new hoặc /contracts/:id (0 modal khổng lồ lồng nhau).
 */
import React, { useEffect, useState } from 'react'
import { Link, useNavigate, useSearchParams } from 'react-router-dom'
import {
  api,
  contractPdfUrl,
  downloadUrlFile,
  exportContractsPdfUrl,
  exportContractsXlsxUrl,
  exportRowsToCsv,
  fmtDate,
  fmtMoney,
  STATUS,
} from '../api'
import EmailSendAndBrevoModal from '../components/EmailSendAndBrevoModal'
import { Flash, Pager, PickerField, StatusBadge } from '../components/UiKit'
import { openVinaPdfPreview, useVinaPageExport } from '../vinacore-ui/index.js'

export default function ContractsPage() {
  const [sp] = useSearchParams()
  const nav = useNavigate()
  const [rows, setRows] = useState([])
  const [total, setTotal] = useState(0)
  const [page, setPage] = useState(0)
  const [pageSize, setPageSize] = useState(15)
  const [filters, setFilters] = useState({ q: '', contractNo: '', status: '', typeId: '', needToSign: false })
  const [appliedFilters, setAppliedFilters] = useState({ q: '', contractNo: '', status: '', typeId: '', needToSign: false })
  const [loading, setLoading] = useState(false)
  const [msg, setMsg] = useState(null)
  const [brevoModal, setBrevoModal] = useState(false)

  const flash = (ok, text) => {
    setMsg({ ok, text })
    if (ok) window.setTimeout(() => setMsg(null), 4000)
  }

  // Giữ tương thích ngược cho đường dẫn cũ /contracts?new=1 và /contracts?open=:id
  useEffect(() => {
    if (sp.get('new') === '1') {
      nav('/contracts/new', { replace: true })
      return
    }
    const o = sp.get('open')
    if (o && /^\d+$/.test(o)) {
      nav(`/contracts/${o}`, { replace: true })
    }
  }, [sp, nav])

  const load = async (p = page, f = filters, ps = pageSize) => {
    setLoading(true)
    try {
      const params = {
        page: p,
        pageSize: ps,
        q: f.q || undefined,
        contractNo: f.contractNo || undefined,
        status: f.status !== '' ? Number(f.status) : undefined,
        typeId: f.typeId !== '' ? Number(f.typeId) : undefined,
        needToSign: f.needToSign || undefined,
      }
      const r = await api.contracts(params)
      setRows(r.items)
      setTotal(r.total)
      setAppliedFilters({ ...f })
    } catch (e) {
      flash(false, e.message)
    } finally {
      setLoading(false)
    }
  }

  useEffect(() => { load(page, appliedFilters, pageSize) }, [page, pageSize])

  const exportParams = {
    q: appliedFilters.q,
    contractNo: appliedFilters.contractNo,
    status: appliedFilters.status,
    typeId: appliedFilters.typeId,
    needToSign: appliedFilters.needToSign || undefined,
  }

  useVinaPageExport({
    title: 'Quản lý Hợp đồng Điện tử',
    excelLabel: 'Danh sách Hợp đồng theo bộ lọc',
    pdfLabel: 'Xem & In Báo cáo Hợp đồng theo bộ lọc',
    onExcel: () => downloadUrlFile(exportContractsXlsxUrl(exportParams), 'DanhSachHopDong.xlsx'),
    onPdf: () => openVinaPdfPreview(
      exportContractsPdfUrl(exportParams),
      'Báo cáo Tổng hợp Hợp đồng Điện tử',
      'BaoCaoHopDong.pdf'
    ),
  }, [appliedFilters.q, appliedFilters.contractNo, appliedFilters.status, appliedFilters.typeId, appliedFilters.needToSign])

  const quickAct = async (e, fn, okText) => {
    e.stopPropagation()
    try {
      const res = await fn()
      flash(true, res?.msg || okText)
      load(page, filters)
    } catch (err) {
      flash(false, err.message)
    }
  }

  return (
    <div className="card">
      <div className="card-header">
        <div>
          <h1 className="card-title">Quản lý Hợp đồng Điện tử</h1>
          <div className="muted">Nhấp đúp dòng hoặc bấm mã hợp đồng để mở không gian làm việc toàn trang (Soạn thảo · Ký tay Canvas · Phê duyệt · Phụ lục · Brevo Email · Audit).</div>
        </div>
        <div className="row">
          <button type="button" className="btn ghost sm" onClick={() => setBrevoModal(true)}>
            Cấu hình Brevo Email
          </button>
          <button type="button" className="btn ghost sm" onClick={() => exportRowsToCsv('DanhSachHopDong', rows)}>
            Xuất CSV
          </button>
          <button type="button" className="btn sm" onClick={() => nav('/contracts/new')}>
            + Tạo hợp đồng
          </button>
        </div>
      </div>

      <Flash msg={msg} onClose={() => setMsg(null)} />

      <div className="filter-bar">
        <div className="f-item">
          <label>Từ khóa (Tên / Mã)</label>
          <input
            value={filters.q}
            placeholder="Tìm tiêu đề / mã..."
            onChange={e => setFilters(p => ({ ...p, q: e.target.value }))}
            onKeyDown={e => e.key === 'Enter' && (setPage(0), load(0, filters))}
          />
        </div>
        <div className="f-item">
          <label>Số hợp đồng</label>
          <input
            value={filters.contractNo}
            placeholder="HD-..."
            onChange={e => setFilters(p => ({ ...p, contractNo: e.target.value }))}
            onKeyDown={e => e.key === 'Enter' && (setPage(0), load(0, filters))}
          />
        </div>
        <div className="f-item">
          <label>Trạng thái</label>
          <select value={filters.status} onChange={e => setFilters(p => ({ ...p, status: e.target.value }))}>
            <option value="">Tất cả trạng thái</option>
            {STATUS.map((s, i) => <option key={i} value={i}>{s}</option>)}
          </select>
        </div>
        <div className="f-item" style={{ minWidth: 190 }}>
          <PickerField
            label="Loại HĐ (ID)"
            type="contractType"
            value={filters.typeId}
            onChange={v => setFilters(p => ({ ...p, typeId: v }))}
          />
        </div>
        <div className="f-item" style={{ minWidth: 110, justifyContent: 'center', paddingTop: 18 }}>
          <label style={{ display: 'flex', alignItems: 'center', gap: 6, cursor: 'pointer' }}>
            <input type="checkbox" checked={filters.needToSign} onChange={e => setFilters(p => ({ ...p, needToSign: e.target.checked }))} />
            Chờ ký
          </label>
        </div>
        <button type="button" className="btn sm" onClick={() => { setPage(0); load(0, filters) }}>Tìm kiếm</button>
        <button
          type="button"
          className="btn gray sm"
          onClick={() => {
            const blank = { q: '', contractNo: '', status: '', typeId: '', needToSign: false }
            setFilters(blank)
            setPage(0)
            load(0, blank)
          }}
        >
          Làm mới
        </button>
      </div>

      <div className="table-wrap" data-no-row-detail="true">
        <table data-no-row-detail="true">
          <thead>
            <tr>
              <th>Mã HĐ</th>
              <th>Số HĐ</th>
              <th>Tiêu đề</th>
              <th>Loại HĐ</th>
              <th className="right">Giá trị</th>
              <th className="right">Ký</th>
              <th>Kênh / CKS</th>
              <th>Ngày tạo</th>
              <th>Trạng thái</th>
              <th>Thao tác</th>
            </tr>
          </thead>
          <tbody>
            {loading && <tr><td colSpan={10} className="center muted" style={{ padding: 20 }}>Đang tải danh sách hợp đồng...</td></tr>}
            {!loading && rows.length === 0 && <tr><td colSpan={10} className="center muted" style={{ padding: 20 }}>Chưa có hợp đồng phù hợp.</td></tr>}
            {!loading && rows.map(c => (
              <tr
                key={c.id}
                className="clickable"
                title="Nhấp đúp để mở không gian chi tiết hợp đồng"
                onDoubleClick={() => nav(`/contracts/${c.id}`)}
              >
                <td className="mono">
                  <Link to={`/contracts/${c.id}`} className="mc-link-code" onClick={e => e.stopPropagation()}>
                    {c.code}
                  </Link>
                </td>
                <td className="mono">{c.contractNo || '—'}</td>
                <td>
                  <Link to={`/contracts/${c.id}`} style={{ color: 'var(--text)', textDecoration: 'none', fontWeight: 700 }} onClick={e => e.stopPropagation()}>
                    {c.title}
                  </Link>
                </td>
                <td>{c.type || '—'}</td>
                <td className="right tnum">{fmtMoney(c.value, c.currencyCode)}</td>
                <td className="right tnum">{c.signed}/{c.parties}</td>
                <td><span className="pill">{c.channelTypeContract || 'EMAIL'} · {c.signType || 'USBTOKEN'}</span></td>
                <td>{fmtDate(c.createdAt)}</td>
                <td><StatusBadge value={c.status} /></td>
                <td onClick={e => e.stopPropagation()}>
                  <div className="row" style={{ gap: 4, flexWrap: 'wrap' }}>
                    <button type="button" className="btn ghost xs" onClick={() => nav(`/contracts/${c.id}`)}>
                      Xem chi tiết
                    </button>
                    <button
                      type="button"
                      className="btn ghost xs"
                      title="Xem trước & In PDF hợp đồng A4"
                      onClick={() => openVinaPdfPreview(
                        contractPdfUrl(c.id, true),
                        `Hợp đồng ${c.contractNo || c.code} — ${c.title}`,
                        `HopDong-${c.code || c.id}.pdf`
                      )}
                    >
                      Xem &amp; In PDF
                    </button>
                    {c.status !== 3 && c.status !== 4 && (
                      <button
                        type="button"
                        className="btn success xs"
                        title="Mở khu ký số & vẽ chữ ký tay toàn trang"
                        onClick={() => nav(`/contracts/${c.id}?tab=esign`)}
                      >
                        Ký điện tử
                      </button>
                    )}
                    {c.status === 0 && (
                      <button type="button" className="btn xs" onClick={e => quickAct(e, () => api.sendContract(c.id), `Đã gửi ký ${c.code}`)}>
                        Gửi ký
                      </button>
                    )}
                    <button type="button" className="btn gray xs" onClick={e => quickAct(e, () => api.copyContract(c.id), `Đã sao chép ${c.code}`)}>
                      Sao chép
                    </button>
                  </div>
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>

      <Pager page={page} pageSize={pageSize} total={total} onPage={setPage} onPageSize={sz => { setPage(0); setPageSize(sz) }} />

      {brevoModal && (
        <EmailSendAndBrevoModal
          contract={null}
          initialTab="config"
          onClose={() => setBrevoModal(false)}
        />
      )}
    </div>
  )
}
