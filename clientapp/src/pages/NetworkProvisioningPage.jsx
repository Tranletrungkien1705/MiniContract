import React, { useEffect, useState } from 'react'
import {
  api,
  downloadUrlFile,
  exportTablePdf,
  exportTableXlsx,
  fmtDateTime,
  fmtNum,
  networkProvisioningPdfUrl,
  networkProvisioningXlsxUrl,
} from '../api'
import { Icon } from '../components/EnterprisePrimitives'
import { DetailDrawer, Flash, Modal, Pager, StatusBadge } from '../components/UiKit'
import { useVinaPageExport } from '../vinacore-ui/index.js'

/**
 * Trang Quản trị Cấp phát Tenant Network, Hạn mức HĐ, Phân phối Gói mẫu & Bootstrap Luồng ký
 * (hợp nhất nghiệp vụ 27 Controller ToolGenNetWork).
 */
export default function NetworkProvisioningPage() {
  const [tab, setTab] = useState('networks')
  const [overview, setOverview] = useState(null)
  const [rows, setRows] = useState([])
  const [total, setTotal] = useState(0)
  const [page, setPage] = useState(0)
  const [pageSize, setPageSize] = useState(15)
  const [filters, setFilters] = useState({ q: '', status: '', packageCode: '' })
  const [loading, setLoading] = useState(false)
  const [msg, setMsg] = useState(null)
  const [formModal, setFormModal] = useState(null)
  const [detailData, setDetailData] = useState(null)
  const [quotaForm, setQuotaForm] = useState({ addQuota: 1000, packageCode: 'BUSINESS-5000', note: 'Gia hạn gói dịch vụ' })
  const [tplForm, setTplForm] = useState({ templateBundleCode: 'BUNDLE-HDDV-ENT', seqPrefix: 'VC-2026-', seqLength: 4 })
  const [wfForm, setWfForm] = useState({ signingMode: 'SEQUENTIAL', defaultSignType: 'USBTOKEN', channelContract: 'EMAIL', channelOTP: 'EMAIL', flagCheckOTP: true })

  const flash = (ok, text) => {
    setMsg({ ok, text })
    if (ok) setTimeout(() => setMsg(null), 4500)
  }

  const loadOverview = async () => {
    try {
      setOverview(await api.netOverview())
    } catch (e) {
      flash(false, e.message)
    }
  }

  const loadList = async (p = page, f = filters, ps = pageSize) => {
    setLoading(true)
    try {
      const r = await api.netList({
        q: f.q || undefined,
        status: f.status || undefined,
        packageCode: f.packageCode || undefined,
        page: p,
        pageSize: ps,
      })
      setRows(r.items || [])
      setTotal(r.totalCount ?? 0)
    } catch (e) {
      flash(false, e.message)
    } finally {
      setLoading(false)
    }
  }

  useEffect(() => { loadOverview() }, [])
  useEffect(() => { loadList(page, filters, pageSize) }, [page, pageSize])

  const openDetail = async (id) => {
    try {
      const d = await api.netDetail(id)
      setDetailData(d)
      const net = d.network
      if (net) {
        setQuotaForm({ addQuota: 1000, packageCode: net.packageCode || 'BUSINESS-5000', note: 'Bổ sung hạn mức hợp đồng' })
        setTplForm({ templateBundleCode: net.templateBundleCode || 'BUNDLE-HDDV-ENT', seqPrefix: net.seqPrefix || 'VC-2026-', seqLength: net.seqLength || 4 })
        setWfForm({
          signingMode: net.signingMode || 'SEQUENTIAL',
          defaultSignType: net.defaultSignType || 'USBTOKEN',
          channelContract: net.channelContract || 'EMAIL',
          channelOTP: net.channelOTP || 'EMAIL',
          flagCheckOTP: Boolean(net.flagCheckOTP),
        })
      }
    } catch (e) {
      flash(false, e.message)
    }
  }

  const saveForm = async (e) => {
    e.preventDefault()
    try {
      const payload = {
        ...formModal,
        quotaTotal: Number(formModal.quotaTotal || 5000),
        seqLength: Number(formModal.seqLength || 4),
      }
      if (formModal.id) {
        await api.netUpdate(formModal.id, payload)
        flash(true, `Đã cập nhật đơn vị ${formModal.networkID}!`)
      } else {
        await api.netCreate(payload)
        flash(true, 'Đã cấp phát đơn vị / mạng lưới mới!')
      }
      setFormModal(null)
      await Promise.all([loadOverview(), loadList(page, filters, pageSize)])
    } catch (err) {
      flash(false, err.message)
    }
  }

  const runAction = async (fn, okText, refreshId) => {
    try {
      const r = await fn()
      flash(true, r.msg || okText)
      await Promise.all([loadOverview(), loadList(page, filters, pageSize)])
      if (refreshId) await openDetail(refreshId)
    } catch (e) {
      flash(false, e.message)
    }
  }

  const sum = overview?.summary || {}
  const packages = overview?.packages || []
  const bundles = overview?.templateBundles || []
  const pillars = overview?.controllerPillars || []

  useVinaPageExport({
    title: tab === 'pillars' ? '4 Trụ cột cấp phát đơn vị' : 'Cấp phát đơn vị / mạng lưới & Hạn mức',
    onExcel: () => tab === 'pillars'
      ? exportTableXlsx({
          title: '4 Trụ cột cấp phát đơn vị / mạng lưới',
          subtitle: `${pillars.length} trụ cột`,
          fileName: 'TruCotProvisioning',
          columns: [
            { key: 'code', label: 'Mã trụ cột' },
            { key: 'title', label: 'Tên trụ cột' },
            { key: 'description', label: 'Mô tả' },
          ],
          rows: pillars,
        })
      : downloadUrlFile(networkProvisioningXlsxUrl(filters), 'CapPhatDonViMangLuoi.xlsx'),
    onPdf: () => tab === 'pillars'
      ? exportTablePdf({
          title: '4 Trụ cột cấp phát đơn vị / mạng lưới',
          subtitle: `${pillars.length} trụ cột`,
          fileName: 'TruCotProvisioning',
          columns: [
            { key: 'code', label: 'Mã trụ cột' },
            { key: 'title', label: 'Tên trụ cột' },
            { key: 'description', label: 'Mô tả' },
          ],
          rows: pillars,
        })
      : downloadUrlFile(networkProvisioningPdfUrl(filters), 'CapPhatDonViMangLuoi.pdf'),
  }, [tab, filters.q, filters.status, filters.packageCode, pillars])

  return (
    <div>
      <div className="card">
        <div className="card-header">
          <div>
            <h1 className="card-title">Quản trị Cấp phát Mạng Đơn vị &amp; Hạn mức Hợp đồng</h1>
            <div className="muted">Khởi tạo không gian mạng đa đơn vị, cấp phát hạn mức hợp đồng, phân phối gói mẫu và thiết lập luồng ký số tự động.</div>
          </div>
          <div className="row">
            <button
              type="button"
              className="btn sm"
              onClick={() => setFormModal({
                networkID: '',
                mst: '',
                tenantName: '',
                dealerCode: 'DL-HN01',
                provinceCode: '01',
                adminUserCode: 'ADMIN',
                adminEmail: '',
                packageCode: 'BUSINESS-5000',
                quotaTotal: 5000,
                templateBundleCode: 'BUNDLE-HDDV-ENT',
                seqPrefix: 'VC-2026-',
                seqLength: 4,
                signingMode: 'SEQUENTIAL',
                defaultSignType: 'USBTOKEN',
                channelContract: 'EMAIL',
                channelOTP: 'EMAIL',
                flagCheckOTP: true,
                autoProvision: true,
              })}
            >
              + Cấp phát mạng đơn vị mới
            </button>
          </div>
        </div>

        <Flash msg={msg} onClose={() => setMsg(null)} />

        <div className="kpi-grid">
          <div className="kpi">
            <div className="kpi-top"><span className="kpi-label">Tổng mạng đơn vị</span><span className="kpi-icon"><Icon name="layers" size={17} /></span></div>
            <div className="kpi-val">{fmtNum(sum.totalNetworks || 0)}</div>
            <div className="kpi-sub"><span>Đang hoạt động: {fmtNum(sum.activeNetworks || 0)}</span><span className="delta-up">Sẵn sàng</span></div>
          </div>
          <div className="kpi">
            <div className="kpi-top"><span className="kpi-label">Chờ / Đã khởi tạo</span><span className="kpi-icon"><Icon name="activity" size={17} /></span></div>
            <div className="kpi-val" style={{ color: 'var(--warn)' }}>{fmtNum(sum.queuedNetworks || 0)}</div>
            <div className="kpi-sub"><span>Tạm ngưng: {fmtNum(sum.suspendedNetworks || 0)}</span></div>
          </div>
          <div className="kpi">
            <div className="kpi-top"><span className="kpi-label">Tổng Hạn mức Cấp</span><span className="kpi-icon"><Icon name="shield" size={17} /></span></div>
            <div className="kpi-val" style={{ color: 'var(--brand)' }}>{fmtNum(sum.totalQuota || 0)}</div>
            <div className="kpi-sub"><span>Đã phát hành: {fmtNum(sum.usedQuota || 0)} HĐ</span></div>
          </div>
          <div className="kpi">
            <div className="kpi-top"><span className="kpi-label">Hạn mức Còn lại</span><span className="kpi-icon"><Icon name="fileCheck" size={17} /></span></div>
            <div className="kpi-val" style={{ color: 'var(--ok)' }}>{fmtNum(sum.remainQuota || 0)}</div>
            <div className="kpi-sub"><span>Sự kiện cấp phát: {fmtNum(sum.totalEvents || 0)}</span></div>
          </div>
        </div>

        <div className="tabs">
          <button type="button" className={`tab-btn ${tab === 'networks' ? 'active' : ''}`} onClick={() => setTab('networks')}>
            Danh sách mạng đơn vị ({total})
          </button>
          <button type="button" className={`tab-btn ${tab === 'pillars' ? 'active' : ''}`} onClick={() => setTab('pillars')}>
            4 trụ cột cấp phát hệ thống
          </button>
        </div>

        {tab === 'networks' && (
          <>
            <div className="filter-bar">
              <div className="f-item" style={{ flex: 2 }}>
                <label>Tìm kiếm NetworkID / MST / Tên đơn vị / Đại lý</label>
                <input
                  value={filters.q}
                  placeholder="VD: NET-VC-001, 0107604212, Đông Đô..."
                  onChange={e => setFilters(p => ({ ...p, q: e.target.value }))}
                  onKeyDown={e => e.key === 'Enter' && (setPage(0), loadList(0, filters, pageSize))}
                />
              </div>
              <div className="f-item">
                <label>Trạng thái cấp phát</label>
                <select value={filters.status} onChange={e => setFilters(p => ({ ...p, status: e.target.value }))}>
                  <option value="">Tất cả</option>
                  <option value="ACTIVE">Hoạt động (ACTIVE)</option>
                  <option value="PROVISIONED">Đã khởi tạo (PROVISIONED)</option>
                  <option value="QUEUED">Chờ cấp phát (QUEUED)</option>
                  <option value="SUSPENDED">Tạm ngưng (SUSPENDED)</option>
                </select>
              </div>
              <div className="f-item">
                <label>Gói cước</label>
                <select value={filters.packageCode} onChange={e => setFilters(p => ({ ...p, packageCode: e.target.value }))}>
                  <option value="">Tất cả gói</option>
                  {packages.map(pk => <option key={pk.code} value={pk.code}>{pk.name}</option>)}
                </select>
              </div>
              <button type="button" className="btn sm" onClick={() => { setPage(0); loadList(0, filters, pageSize) }}>Tìm kiếm</button>
              <button type="button" className="btn gray sm" onClick={() => { const b = { q: '', status: '', packageCode: '' }; setFilters(b); setPage(0); loadList(0, b, pageSize) }}>Làm mới</button>
            </div>

            <div className="table-wrap">
              <table>
                <thead>
                  <tr>
                    <th>NetworkID</th>
                    <th>Mã SLN</th>
                    <th>MST</th>
                    <th>Tên đơn vị</th>
                    <th>Gói cước</th>
                    <th className="right">Còn lại / Tổng</th>
                    <th>Gói mẫu &amp; Tiền tố</th>
                    <th>Luồng ký</th>
                    <th>Trạng thái</th>
                    <th>Thao tác</th>
                  </tr>
                </thead>
                <tbody>
                  {loading && <tr><td colSpan={10} className="center muted" style={{ padding: 20 }}>Đang tải dữ liệu mạng đơn vị...</td></tr>}
                  {!loading && rows.length === 0 && <tr><td colSpan={10} className="center muted" style={{ padding: 20 }}>Không có mạng đơn vị phù hợp.</td></tr>}
                  {!loading && rows.map(n => (
                    <tr key={n.id} className="clickable" title="Nhấp đúp để xem chi tiết" onDoubleClick={() => openDetail(n.id)}>
                      <td className="mono"><b>{n.networkID}</b></td>
                      <td className="mono">{n.orgIDSln}</td>
                      <td className="mono">{n.mst}</td>
                      <td>
                        <b>{n.tenantName}</b>
                        <div className="muted" style={{ fontSize: 11 }}>{n.wsUrlAddr}</div>
                      </td>
                      <td>{n.packageCode}</td>
                      <td className="right tnum"><b>{fmtNum(n.quotaRemain)}</b> / {fmtNum(n.quotaTotal)}</td>
                      <td>
                        <div className="mono" style={{ fontSize: 11.5 }}>{n.templateBundleCode}</div>
                        <div className="muted" style={{ fontSize: 11 }}>Tiền tố: {n.seqPrefix}</div>
                      </td>
                      <td><span className="pill">{n.signingMode} · {n.defaultSignType}</span></td>
                      <td><StatusBadge value={n.provisionStatus} /></td>
                      <td onClick={e => e.stopPropagation()}>
                        <div className="row" style={{ gap: 4 }}>
                          {n.provisionStatus !== 'ACTIVE' && (
                            <button type="button" className="btn success xs" onClick={() => runAction(() => api.netProvision(n.id), `Đã cấp phát ${n.networkID}`)}>Cấp phát</button>
                          )}
                          <button type="button" className="btn ghost xs" onClick={() => openDetail(n.id)}>Quản trị</button>
                          <button type="button" className="btn ghost xs" onClick={() => setFormModal({ ...n, autoProvision: false })}>Sửa</button>
                        </div>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>

            <Pager page={page} pageSize={pageSize} total={total} onPage={setPage} onPageSize={sz => { setPage(0); setPageSize(sz) }} />
          </>
        )}

        {tab === 'pillars' && (
          <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(340px, 1fr))', gap: 14 }}>
            {pillars.map((pl, idx) => (
              <div key={idx} className="card" style={{ marginBottom: 0, background: '#f8fafc' }}>
                <h2 style={{ fontSize: 14.5, fontWeight: 700, margin: '0 0 10px', color: 'var(--brand)' }}>{pl.pillar}</h2>
                <div style={{ display: 'flex', flexWrap: 'wrap', gap: 6 }}>
                  {(pl.controllers || []).map(c => (
                    <span key={c} className="nav-badge" style={{ background: '#ffffff', border: '1px solid var(--border)', color: 'var(--ink)' }}>{c}</span>
                  ))}
                </div>
              </div>
            ))}
          </div>
        )}
      </div>

      {formModal && (
        <Modal
          title={formModal.id ? `Cập nhật mạng đơn vị — ${formModal.networkID}` : 'Cấp phát mạng đơn vị mới'}
          size="wide"
          onClose={() => setFormModal(null)}
          footer={
            <>
              <button type="button" className="btn gray" onClick={() => setFormModal(null)}>Hủy</button>
              <button type="submit" form="net-form" className="btn">Lưu &amp; Thực thi</button>
            </>
          }
        >
          <form id="net-form" onSubmit={saveForm} className="form-grid">
            <div><label>Mã NetworkID (trống để tự sinh)</label><input value={formModal.networkID || ''} readOnly={Boolean(formModal.id)} onChange={e => setFormModal(p => ({ ...p, networkID: e.target.value }))} placeholder="VD: NET-VC-099" /></div>
            <div><label>Mã số thuế (MST) *</label><input required value={formModal.mst || ''} onChange={e => setFormModal(p => ({ ...p, mst: e.target.value }))} /></div>
            <div style={{ gridColumn: '1 / -1' }}><label>Tên đơn vị *</label><input required value={formModal.tenantName || ''} onChange={e => setFormModal(p => ({ ...p, tenantName: e.target.value }))} /></div>
            <div><label>Mã Đại lý (Dealer)</label><input value={formModal.dealerCode || ''} onChange={e => setFormModal(p => ({ ...p, dealerCode: e.target.value }))} /></div>
            <div><label>Mã Tỉnh/TP</label><input value={formModal.provinceCode || ''} onChange={e => setFormModal(p => ({ ...p, provinceCode: e.target.value }))} /></div>
            <div><label>Tài khoản Quản trị</label><input value={formModal.adminUserCode || ''} onChange={e => setFormModal(p => ({ ...p, adminUserCode: e.target.value }))} /></div>
            <div><label>Email Quản trị</label><input value={formModal.adminEmail || ''} onChange={e => setFormModal(p => ({ ...p, adminEmail: e.target.value }))} /></div>
            <div>
              <label>Gói hạn mức hợp đồng</label>
              <select
                value={formModal.packageCode || ''}
                onChange={e => {
                  const pk = packages.find(x => x.code === e.target.value)
                  setFormModal(p => ({ ...p, packageCode: e.target.value, quotaTotal: pk?.defaultQuota || p.quotaTotal }))
                }}
              >
                {packages.length === 0 && <option value={formModal.packageCode || ''}>{formModal.packageCode || '-- Chọn gói hạn mức --'}</option>}
                {packages.map(pk => <option key={pk.code} value={pk.code}>{pk.name}</option>)}
              </select>
            </div>
            <div><label>Hạn mức Hợp đồng (Số lượng)</label><input type="number" value={formModal.quotaTotal} onChange={e => setFormModal(p => ({ ...p, quotaTotal: e.target.value }))} /></div>
            <div>
              <label>Gói Mẫu Hợp đồng phân phối</label>
              <select value={formModal.templateBundleCode || ''} onChange={e => setFormModal(p => ({ ...p, templateBundleCode: e.target.value }))}>
                {bundles.length === 0 && <option value={formModal.templateBundleCode || ''}>{formModal.templateBundleCode || '-- Chọn gói mẫu --'}</option>}
                {bundles.map(b => <option key={b.code} value={b.code}>{b.name}</option>)}
              </select>
            </div>
            <div><label>Tiền tố sinh số HĐ (Seq)</label><input value={formModal.seqPrefix || ''} onChange={e => setFormModal(p => ({ ...p, seqPrefix: e.target.value }))} /></div>
            <div>
              <label>Luồng ký mặc định</label>
              <select value={formModal.signingMode} onChange={e => setFormModal(p => ({ ...p, signingMode: e.target.value }))}>
                <option value="SEQUENTIAL">Tuần tự (SEQUENTIAL)</option>
                <option value="PARALLEL">Song song (PARALLEL)</option>
              </select>
            </div>
            <div>
              <label>Phương thức ký số mặc định</label>
              <select value={formModal.defaultSignType} onChange={e => setFormModal(p => ({ ...p, defaultSignType: e.target.value }))}>
                <option value="USBTOKEN">USB Token</option>
                <option value="SERVER">Server HSM</option>
                <option value="REMOTE">Remote CA</option>
              </select>
            </div>
            {!formModal.id && (
              <div style={{ gridColumn: '1 / -1', display: 'flex', alignItems: 'center', gap: 8 }}>
                <input id="auto-prov" type="checkbox" checked={Boolean(formModal.autoProvision)} onChange={e => setFormModal(p => ({ ...p, autoProvision: e.target.checked }))} />
                <label htmlFor="auto-prov" style={{ margin: 0 }}>Tự động chạy đầy đủ quy trình cấp phát 4 bước (Chi nhánh, Hạn mức, Mẫu HĐ &amp; Phân quyền)</label>
              </div>
            )}
          </form>
        </Modal>
      )}

      {detailData?.network && (
        <DetailDrawer
          title={`${detailData.network.networkID} — ${detailData.network.tenantName}`}
          subtitle={`OrgIDSln: ${detailData.network.orgIDSln} · MST: ${detailData.network.mst} · DB: ${detailData.network.dbName}`}
          wide
          onClose={() => setDetailData(null)}
          footer={
            <>
              <button type="button" className="btn gray sm" onClick={() => setDetailData(null)}>Đóng</button>
              <button
                type="button"
                className="btn warning sm"
                onClick={() => runAction(() => api.netToggleStatus(detailData.network.id, detailData.network.provisionStatus === 'SUSPENDED'), 'Đã đổi trạng thái đơn vị', detailData.network.id)}
              >
                {detailData.network.provisionStatus === 'SUSPENDED' ? 'Kích hoạt lại' : 'Tạm ngưng'}
              </button>
              <button
                type="button"
                className="btn success sm"
                onClick={() => runAction(() => api.netProvision(detailData.network.id), 'Đã chạy full quy trình cấp phát!', detailData.network.id)}
              >
                Cấp phát Toàn bộ (4 Bước)
              </button>
              <button
                type="button"
                className="btn danger sm"
                onClick={async () => {
                  const id = detailData.network.id
                  setDetailData(null)
                  await runAction(() => api.netDelete(id), 'Đã xóa hồ sơ đơn vị')
                }}
              >
                Xóa
              </button>
            </>
          }
        >
          <div className="dl">
            <div className="dl-item"><span className="k">Trạng thái</span><span className="v"><StatusBadge value={detailData.network.provisionStatus} /></span></div>
            <div className="dl-item"><span className="k">Địa chỉ kết nối đơn vị</span><span className="v mono">{detailData.network.wsUrlAddr}</span></div>
            <div className="dl-item"><span className="k">Hạn mức Còn lại</span><span className="v"><b>{fmtNum(detailData.network.quotaRemain)}</b> / {fmtNum(detailData.network.quotaTotal)} HĐ</span></div>
            <div className="dl-item"><span className="k">Gói mẫu &amp; Tiền tố</span><span className="v">{detailData.network.templateBundleCode} ({detailData.network.seqPrefix})</span></div>
            <div className="dl-item"><span className="k">Luồng ký &amp; CKS</span><span className="v">{detailData.network.signingMode} · {detailData.network.defaultSignType}</span></div>
            <div className="dl-item"><span className="k">Quản trị viên</span><span className="v">{detailData.network.adminUserCode} ({detailData.network.adminEmail || '—'})</span></div>
          </div>

          <div className="card" style={{ background: '#f8fafc', marginBottom: 12 }}>
            <div className="section-h" style={{ marginTop: 0 }}>1. Cấp thêm hạn mức hợp đồng</div>
            <div className="row">
              <select value={quotaForm.packageCode || ''} onChange={e => setQuotaForm(p => ({ ...p, packageCode: e.target.value }))} style={{ maxWidth: 240 }}>
                {packages.length === 0 && <option value={quotaForm.packageCode || ''}>{quotaForm.packageCode || '-- Chọn gói hạn mức --'}</option>}
                {packages.map(pk => <option key={pk.code} value={pk.code}>{pk.name}</option>)}
              </select>
              <input type="number" value={quotaForm.addQuota} onChange={e => setQuotaForm(p => ({ ...p, addQuota: Number(e.target.value) }))} style={{ width: 130 }} />
              <button type="button" className="btn sm" onClick={() => runAction(() => api.netAllocateQuota(detailData.network.id, quotaForm), 'Đã cấp bổ sung hạn mức!', detailData.network.id)}>
                + Cấp thêm HĐ
              </button>
            </div>
          </div>

          <div className="card" style={{ background: '#f8fafc', marginBottom: 12 }}>
            <div className="section-h" style={{ marginTop: 0 }}>2. Phân phối Gói Mẫu &amp; Bộ đếm Số Hợp đồng</div>
            <div className="row">
              <select value={tplForm.templateBundleCode || ''} onChange={e => setTplForm(p => ({ ...p, templateBundleCode: e.target.value }))} style={{ maxWidth: 260 }}>
                {bundles.length === 0 && <option value={tplForm.templateBundleCode || ''}>{tplForm.templateBundleCode || '-- Chọn gói mẫu --'}</option>}
                {bundles.map(b => <option key={b.code} value={b.code}>{b.name}</option>)}
              </select>
              <input value={tplForm.seqPrefix} onChange={e => setTplForm(p => ({ ...p, seqPrefix: e.target.value }))} style={{ width: 130 }} placeholder="Tiền tố số HĐ" />
              <button type="button" className="btn sm" onClick={() => runAction(() => api.netDistributeTemplates(detailData.network.id, tplForm), 'Đã phân phối gói mẫu!', detailData.network.id)}>
                Đồng bộ Gói Mẫu
              </button>
            </div>
          </div>

          <div className="card" style={{ background: '#f8fafc', marginBottom: 14 }}>
            <div className="section-h" style={{ marginTop: 0 }}>3. Bootstrap Luồng Ký số &amp; Phân quyền RBAC</div>
            <div className="row">
              <select value={wfForm.signingMode} onChange={e => setWfForm(p => ({ ...p, signingMode: e.target.value }))} style={{ width: 170 }}>
                <option value="SEQUENTIAL">Tuần tự</option>
                <option value="PARALLEL">Song song</option>
              </select>
              <select value={wfForm.defaultSignType} onChange={e => setWfForm(p => ({ ...p, defaultSignType: e.target.value }))} style={{ width: 150 }}>
                <option value="USBTOKEN">USB Token</option>
                <option value="SERVER">Server HSM</option>
                <option value="REMOTE">Remote CA</option>
              </select>
              <button type="button" className="btn sm" onClick={() => runAction(() => api.netBootstrapWorkflow(detailData.network.id, wfForm), 'Đã bootstrap luồng ký!', detailData.network.id)}>
                Bootstrap Luồng ký
              </button>
            </div>
          </div>

          <div className="section-h">Nhật ký Thực thi Cấp phát ({(detailData.events || []).length})</div>
          <div className="table-wrap">
            <table>
              <thead><tr><th>Bước</th><th>Nội dung thực thi</th><th>Phạm vi Controller</th><th>Trạng thái</th><th>Thời điểm</th></tr></thead>
              <tbody>
                {(detailData.events || []).map(ev => (
                  <tr key={ev.id}>
                    <td className="mono">{ev.stepCode}</td>
                    <td><b>{ev.stepName}</b><div className="muted" style={{ fontSize: 11.5 }}>{ev.detail}</div></td>
                    <td className="mono" style={{ fontSize: 11 }}>{ev.controllerScope}</td>
                    <td><StatusBadge value={ev.status} /></td>
                    <td>{fmtDateTime(ev.executedAtUtc)}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </DetailDrawer>
      )}
    </div>
  )
}
