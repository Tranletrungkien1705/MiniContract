/**
 * ESignWorkbenchPage.jsx — Trung tâm Kiểm thử Ký số, Giám sát Tiến trình &amp; Sức khỏe Hệ thống.
 * Hợp nhất các màn hình: SignTest.cshtml, SignScripts_bk.cshtml, Sign - Copy.cshtml, FrmProsessing.cs, Igoss Home/s.cshtml.
 */
import React, { useEffect, useState } from 'react'
import { useSearchParams } from 'react-router-dom'
import { api, contractPdfUrl, exportTablePdf, exportTableXlsx, fmtDateTime } from '../api'
import { Icon } from '../components/EnterprisePrimitives'
import ESignModal from '../components/ESignModal'
import { openPdfPreview } from '../components/PdfPreviewModal'
import { DetailDrawer, DetailFieldGrid, Flash, StatusBadge } from '../components/UiKit'
import { useVinaPageExport } from '../vinacore-ui/index.js'

/**
 * Trang Bàn kiểm thử chứng thư số, Giám sát hàng đợi ký số và Chẩn đoán hệ thống.
 * @returns {JSX.Element} Giao diện E-Sign Workbench
 */
export default function ESignWorkbenchPage() {
  const [sp] = useSearchParams()
  const initTab = sp.get('tab') || 'diagnostics'
  const [tab, setTab] = useState(['diagnostics', 'processing', 'health'].includes(initTab) ? initTab : 'diagnostics')

  useEffect(() => {
    const t = sp.get('tab')
    if (t && ['diagnostics', 'processing', 'health'].includes(t)) setTab(t)
  }, [sp])
  const [logs, setLogs] = useState([])
  const [jobs, setJobs] = useState([])
  const [health, setHealth] = useState(null)
  const [contractsList, setContractsList] = useState([])
  const [selectedSignContractId, setSelectedSignContractId] = useState('')
  const [esignModalContractId, setEsignModalContractId] = useState(null)
  const [detailRow, setDetailRow] = useState(null)
  const [msg, setMsg] = useState(null)
  const [testForm, setTestForm] = useState({ testMode: 'DIGITAL', contractCode: 'HD2605-0005', serialNumber: '', certTaxCode: '0100112233' })
  const [jobForm, setJobForm] = useState({ contractCode: 'HD2605-0006', fileName: 'HD2605-0006_Viettel.pdf', signType: 'USBTOKEN', progressPercent: 100 })
  const [running, setRunning] = useState(false)

  const flash = (ok, text) => {
    setMsg({ ok, text })
    if (ok) setTimeout(() => setMsg(null), 4000)
  }

  /** Tải toàn bộ nhật ký kiểm thử, phiên xử lý ký số và trạng thái hệ thống */
  const load = async () => {
    try {
      const [dRes, jRes, hRes, cRes] = await Promise.all([
        api.diagnosticLogs(30),
        api.processingJobs(),
        api.systemHealth(),
        api.contracts({ page: 0, pageSize: 20 }),
      ])
      setLogs(dRes.items || [])
      setJobs(jRes.items || [])
      setHealth(hRes)
      const cItems = cRes.items || []
      setContractsList(cItems)
      if (!selectedSignContractId && cItems.length > 0) {
        const firstOpen = cItems.find(x => x.status !== 3 && x.status !== 4) || cItems[0]
        setSelectedSignContractId(String(firstOpen.id))
      }
    } catch (e) {
      flash(false, e.message)
    }
  }

  useEffect(() => { load() }, [])

  const buildWorkbenchPayload = () => {
    if (tab === 'processing') {
      return {
        title: 'Danh sách Tiến trình Ký số Hàng đợi',
        subtitle: `Tổng ${jobs.length} tiến trình`,
        fileName: 'TienTrinhKySo',
        columns: [
          { key: 'jobCode', label: 'Mã Job' },
          { key: 'contractCode', label: 'Mã HĐ' },
          { key: 'fileName', label: 'Tệp PDF' },
          { key: 'signType', label: 'Phương thức' },
          { key: 'progressPercent', label: 'Tiến độ (%)' },
          { key: 'status', label: 'Trạng thái' },
        ],
        rows: jobs,
      }
    }
    if (tab === 'health') {
      return {
        title: 'Ảnh chụp Sức khỏe Hệ thống Ký số',
        subtitle: `Trạng thái: ${health?.status || 'OK'}`,
        fileName: 'SucKhoeHeThongESign',
        columns: [
          { key: 'metric', label: 'Thành phần' },
          { key: 'value', label: 'Giá trị' },
        ],
        rows: Object.entries(health || {}).filter(([, v]) => typeof v !== 'object').map(([k, v]) => ({ metric: k, value: String(v) })),
      }
    }
    return {
      title: 'Nhật ký Kiểm thử Chứng thư & Ký số',
      subtitle: `Tổng ${logs.length} phiên kiểm thử`,
      fileName: 'KiemThuChungThuSo',
      columns: [
        { key: 'testCode', label: 'Mã phiên' },
        { key: 'testMode', label: 'Chế độ' },
        { key: 'contractCode', label: 'Mã HĐ' },
        { key: 'certSubjectCN', label: 'Chủ thể CA' },
        { key: 'serialNumber', label: 'Serial CA' },
        { key: 'issuerCN', label: 'Nhà cung cấp' },
        { key: 'latencyMs', label: 'Độ trễ (ms)' },
        { key: 'success', label: 'Kết quả' },
      ],
      rows: logs,
    }
  }

  useVinaPageExport({
    title: 'Kiểm thử Ký số & Tiến trình Hàng đợi',
    onExcel: () => exportTableXlsx(buildWorkbenchPayload()),
    onPdf: () => exportTablePdf(buildWorkbenchPayload()),
  }, [tab, logs, jobs, health])

  /**
   * Thực thi một phiên kiểm thử chứng thư số / ký số giả lập.
   * @param {React.FormEvent} e Sự kiện submit form
   */
  const runTest = async (e) => {
    e.preventDefault()
    setRunning(true)
    try {
      const res = await api.runDiagnosticTest(testForm)
      flash(true, res.msg || 'Kiểm thử ký số thành công!')
      await load()
    } catch (err) {
      flash(false, err.message)
    } finally {
      setRunning(false)
    }
  }

  /**
   * Khởi tạo một phiên xử lý ký số trong hàng đợi.
   * @param {React.FormEvent} e Sự kiện submit form
   */
  const startJob = async (e) => {
    e.preventDefault()
    try {
      const res = await api.createProcessingJob(jobForm)
      flash(true, res.msg || 'Đã ghi nhận phiên xử lý ký số!')
      await load()
    } catch (err) {
      flash(false, err.message)
    }
  }

  return (
    <div>
      <div className="card">
        <div className="card-header">
          <div>
            <h1 className="card-title">Kiểm thử Ký số &amp; Giám sát Tiến trình</h1>
            <div className="muted">Kiểm tra chứng thư USB Token / Server HSM / Remote CA, theo dõi tiến trình ký số và sức khỏe dịch vụ.</div>
          </div>
          <div className="row" style={{ gap: 6, flexWrap: 'wrap' }}>
            {contractsList.length > 0 && (
              <select
                value={selectedSignContractId}
                onChange={e => setSelectedSignContractId(e.target.value)}
                style={{ width: 'auto', maxWidth: 260, fontSize: 12.5 }}
                aria-label="Chọn hợp đồng để ký điện tử"
              >
                {contractsList.map(c => (
                  <option key={c.id} value={c.id}>{c.contractNo || c.code} — {c.title}</option>
                ))}
              </select>
            )}
            <button
              type="button"
              className="btn success sm"
              disabled={!selectedSignContractId}
              onClick={() => setEsignModalContractId(Number(selectedSignContractId))}
            >
              <Icon name="signature" size={14} />
              <span>Ký điện tử (E-Sign)</span>
            </button>
            <button
              type="button"
              className="btn ghost sm"
              disabled={!selectedSignContractId}
              onClick={() => {
                const found = contractsList.find(c => String(c.id) === String(selectedSignContractId))
                openPdfPreview({
                  url: contractPdfUrl(selectedSignContractId, true),
                  title: `Hợp đồng ${found?.contractNo || found?.code || selectedSignContractId}`,
                  fileName: `HopDong-${found?.code || selectedSignContractId}.pdf`,
                })
              }}
            >
              <Icon name="printer" size={14} />
              <span>Xem &amp; In PDF</span>
            </button>
            <button type="button" className="btn ghost sm" onClick={load}>Làm mới dữ liệu</button>
          </div>
        </div>

        <Flash msg={msg} onClose={() => setMsg(null)} />

        <div className="tabs">
          <button type="button" className={`tab-btn ${tab === 'diagnostics' ? 'active' : ''}`} onClick={() => setTab('diagnostics')}>
            Kiểm thử Chứng thư &amp; Ký số ({logs.length})
          </button>
          <button type="button" className={`tab-btn ${tab === 'processing' ? 'active' : ''}`} onClick={() => setTab('processing')}>
            Tiến trình Ký số Hàng đợi ({jobs.length})
          </button>
          <button type="button" className={`tab-btn ${tab === 'health' ? 'active' : ''}`} onClick={() => setTab('health')}>
            Sức khỏe Hệ thống
          </button>
        </div>

        {tab === 'diagnostics' && (
          <>
            <form className="filter-bar" onSubmit={runTest}>
              <div className="f-item">
                <label>Phương thức ký kiểm thử</label>
                <select value={testForm.testMode} onChange={e => setTestForm(p => ({ ...p, testMode: e.target.value }))}>
                  <option value="DIGITAL">USB Token (PKCS#11 Digital)</option>
                  <option value="SERVER_HSM">Server HSM (PFX / Cloud HSM)</option>
                  <option value="REMOTE_CA">Remote CA (VNPT SmartCA / Viettel MySign)</option>
                  <option value="ELECTRONIC">Chữ ký ảnh / OTP (Electronic)</option>
                </select>
              </div>
              <div className="f-item">
                <label>Mã hợp đồng mẫu</label>
                <input value={testForm.contractCode} onChange={e => setTestForm(p => ({ ...p, contractCode: e.target.value }))} />
              </div>
              <div className="f-item">
                <label>MST Chứng thư</label>
                <input value={testForm.certTaxCode} onChange={e => setTestForm(p => ({ ...p, certTaxCode: e.target.value }))} />
              </div>
              <div className="f-item">
                <label>Số Serial CA (tùy chọn)</label>
                <input value={testForm.serialNumber} placeholder="Tự lấy từ chi nhánh..." onChange={e => setTestForm(p => ({ ...p, serialNumber: e.target.value }))} />
              </div>
              <button type="submit" className="btn sm" disabled={running}>
                <Icon name="shield" size={15} />
                {running ? 'Đang kiểm tra...' : 'Chạy kiểm thử ký số'}
              </button>
            </form>

            <div className="table-wrap">
              <table>
                <thead>
                  <tr>
                    <th>Mã phiên</th>
                    <th>Chế độ</th>
                    <th>Mã HĐ</th>
                    <th>Chủ thể CA</th>
                    <th>Serial CA</th>
                    <th>Nhà cung cấp</th>
                    <th className="right">Độ trễ</th>
                    <th>Trạng thái</th>
                    <th>Thời gian</th>
                  </tr>
                </thead>
                <tbody>
                  {logs.map(l => (
                    <tr key={l.id} className="clickable" title="Nhấp đúp để xem chi tiết" onDoubleClick={() => setDetailRow({ title: `Phiên kiểm thử — ${l.testCode}`, row: l })}>
                      <td className="mono">{l.testCode}</td>
                      <td><span className="pill">{l.testMode}</span></td>
                      <td className="mono">{l.contractCode || '—'}</td>
                      <td><b>{l.certSubjectCN}</b><div className="muted" style={{ fontSize: 11 }}>MST: {l.certTaxCode}</div></td>
                      <td className="mono">{l.serialNumber}</td>
                      <td>{l.issuerCN}</td>
                      <td className="right tnum">{l.latencyMs} ms</td>
                      <td><StatusBadge value={l.success ? 'ACTIVE' : 'INACTIVE'} /></td>
                      <td>{fmtDateTime(l.executedAt)}</td>
                    </tr>
                  ))}
                  {logs.length === 0 && <tr><td colSpan={9} className="center muted">Chưa có nhật ký kiểm thử.</td></tr>}
                </tbody>
              </table>
            </div>
          </>
        )}

        {tab === 'processing' && (
          <>
            <form className="filter-bar" onSubmit={startJob}>
              <div className="f-item">
                <label>Mã hợp đồng *</label>
                <input required value={jobForm.contractCode} onChange={e => setJobForm(p => ({ ...p, contractCode: e.target.value }))} />
              </div>
              <div className="f-item">
                <label>Tên tệp PDF</label>
                <input value={jobForm.fileName} onChange={e => setJobForm(p => ({ ...p, fileName: e.target.value }))} />
              </div>
              <div className="f-item">
                <label>Phương thức ký</label>
                <select value={jobForm.signType} onChange={e => setJobForm(p => ({ ...p, signType: e.target.value }))}>
                  <option value="USBTOKEN">USBTOKEN</option>
                  <option value="SERVER">SERVER HSM</option>
                  <option value="REMOTE">REMOTE CA</option>
                </select>
              </div>
              <div className="f-item">
                <label>Tiến độ (%)</label>
                <input type="number" min={0} max={100} value={jobForm.progressPercent} onChange={e => setJobForm(p => ({ ...p, progressPercent: Number(e.target.value) }))} />
              </div>
              <button type="submit" className="btn sm">+ Tạo phiên xử lý</button>
            </form>

            <div className="table-wrap">
              <table>
                <thead>
                  <tr>
                    <th>Mã Job</th>
                    <th>Mã HĐ</th>
                    <th>Tệp PDF</th>
                    <th>Phương thức</th>
                    <th style={{ minWidth: 210 }}>Tiến độ xử lý</th>
                    <th>Trạng thái</th>
                    <th>Cập nhật</th>
                  </tr>
                </thead>
                <tbody>
                  {jobs.map(j => (
                    <tr key={j.id} className="clickable" title="Nhấp đúp để xem chi tiết" onDoubleClick={() => setDetailRow({ title: `Tiến trình ký — ${j.jobCode}`, row: j })}>
                      <td className="mono">{j.jobCode}</td>
                      <td className="mono">{j.contractCode}</td>
                      <td><b>{j.fileName}</b><div className="muted" style={{ fontSize: 11 }}>{j.resultMessage}</div></td>
                      <td><span className="pill">{j.signType}</span></td>
                      <td>
                        <div className="progress-track" style={{ marginBottom: 4 }}>
                          <div className="progress-fill" style={{ width: `${j.progressPercent}%` }} />
                        </div>
                        <div className="muted" style={{ fontSize: 11.5 }}>{j.percentageLabel}</div>
                      </td>
                      <td><StatusBadge value={j.status === 'Completed' ? 'COMPLETED' : 'PENDING'} /></td>
                      <td onClick={e => e.stopPropagation()}>
                        {j.progressPercent < 100 && (
                          <button
                            type="button"
                            className="btn success xs"
                            onClick={async () => {
                              await api.updateProcessingJob(j.id, { contractCode: j.contractCode, progressPercent: 100, percentageLabel: '100% — Hoàn tất ký số' })
                              flash(true, `Đã hoàn tất phiên ${j.jobCode}`)
                              load()
                            }}
                          >
                            Hoàn tất 100%
                          </button>
                        )}
                      </td>
                    </tr>
                  ))}
                  {jobs.length === 0 && <tr><td colSpan={7} className="center muted">Chưa có phiên xử lý nào.</td></tr>}
                </tbody>
              </table>
            </div>
          </>
        )}

        {tab === 'health' && health && (
          <div className="kpi-grid">
            <div className="kpi"><div className="kpi-label">Trạng thái Dịch vụ</div><div className="kpi-val" style={{ color: 'var(--ok)' }}>{health.status}</div><div className="kpi-sub">Hệ thống vận hành ổn định</div></div>
            <div className="kpi"><div className="kpi-label">Hệ quản trị CSDL</div><div className="kpi-val" style={{ fontSize: 19 }}>{health.databaseEngine}</div><div className="kpi-sub">Đơn vị: {String(health.tenantOrgId).slice(0, 8)}...</div></div>
            <div className="kpi"><div className="kpi-label">Tổng Hợp đồng</div><div className="kpi-val">{health.contractsCount}</div><div className="kpi-sub">Đối tác: {health.customersCount} · Mẫu: {health.templatesCount}</div></div>
            <div className="kpi"><div className="kpi-label">Kho tài liệu &amp; Job ký</div><div className="kpi-val">{health.documentsCount} / {health.processingJobsCount}</div><div className="kpi-sub">Cập nhật: {fmtDateTime(health.serverTimeUtc)}</div></div>
          </div>
        )}
      </div>

      {detailRow && (
        <DetailDrawer
          title={detailRow.title}
          onClose={() => setDetailRow(null)}
          footer={<button type="button" className="btn gray sm" onClick={() => setDetailRow(null)}>Đóng</button>}
        >
          <DetailFieldGrid record={detailRow.row} />
        </DetailDrawer>
      )}

      {esignModalContractId && (
        <ESignModal
          contractId={esignModalContractId}
          onClose={() => setEsignModalContractId(null)}
          onSigned={() => load()}
        />
      )}
    </div>
  )
}
