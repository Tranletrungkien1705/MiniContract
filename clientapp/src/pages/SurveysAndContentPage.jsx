import React, { useEffect, useState } from 'react'
import { api, exportTablePdf, exportTableXlsx } from '../api'
import EmailSendAndBrevoModal from '../components/EmailSendAndBrevoModal'
import { DetailDrawer, DetailFieldGrid, Flash, StatusBadge } from '../components/UiKit'
import { useVinaPageExport } from '../vinacore-ui/index.js'

const DEALERS = [
  { code: 'DONGANH', label: 'Idealer Đông Anh' },
  { code: 'HAIPHONG', label: 'Idealer Hải Phòng' },
  { code: 'LAMKINH', label: 'Idealer Lam Kinh' },
  { code: 'NINHBINH', label: 'Idealer Ninh Bình' },
]

export default function SurveysAndContentPage() {
  const [dealer, setDealer] = useState('DONGANH')
  const [survey, setSurvey] = useState(null)
  const [tplType, setTplType] = useState('GUI_DOI_TAC')
  const [emailTpl, setEmailTpl] = useState(null)
  const [about, setAbout] = useState(null)
  const [contact, setContact] = useState({ fullName: '', email: '', phone: '', message: '' })
  const [detailRow, setDetailRow] = useState(null)
  const [brevoOpen, setBrevoOpen] = useState(false)
  const [msg, setMsg] = useState(null)

  const flash = (ok, text) => { setMsg({ ok, text }); if (ok) setTimeout(() => setMsg(null), 4000) }

  const loadSurvey = async (d = dealer) => {
    try { setSurvey(await api.idealerSurvey(d)) } catch (e) { flash(false, e.message) }
  }
  const loadEmail = async (t = tplType) => {
    try { setEmailTpl(await api.emailContent(t)) } catch (e) { flash(false, e.message) }
  }

  useEffect(() => {
    loadSurvey(dealer)
    loadEmail(tplType)
    api.homeAbout().then(setAbout).catch(e => flash(false, e?.message || 'Không tải được thông tin giới thiệu.'))
  }, [])

  const buildSurveyPayload = () => ({
    title: `Nhật ký Khảo sát Đại lý Idealer (${survey?.config?.dealerName || dealer})`,
    subtitle: `Tổng ${(survey?.dispatchLogs || []).length} lượt khảo sát`,
    fileName: `KhaoSatDaiLy_${dealer}`,
    columns: [
      { key: 'surveyId', label: 'Survey ID' },
      { key: 'contractCode', label: 'Mã HĐ' },
      { key: 'customerName', label: 'Khách hàng' },
      { key: 'surveyStatus', label: 'Trạng thái' },
    ],
    rows: survey?.dispatchLogs || [],
  })

  useVinaPageExport({
    title: 'Khảo sát đại lý & Mẫu Email',
    onExcel: () => exportTableXlsx(buildSurveyPayload()),
    onPdf: () => exportTablePdf(buildSurveyPayload()),
  }, [dealer, survey])

  return (
    <div style={{ display: 'grid', gridTemplateColumns: '1fr', gap: 16 }}>
      <Flash msg={msg} onClose={() => setMsg(null)} />

      <div className="card">
        <div className="card-header">
          <div>
            <h1 className="card-title">Khảo sát Đại lý Idealer & Mẫu Email Hệ thống</h1>
            <div className="muted">Quản lý cấu hình survey đại lý (Đông Anh, Hải Phòng, Lam Kinh, Ninh Bình) & Email Content.</div>
          </div>
          <div className="row">
            {DEALERS.map(d => (
              <button key={d.code} type="button" className={`btn xs ${dealer === d.code ? '' : 'gray'}`}
                onClick={() => { setDealer(d.code); loadSurvey(d.code) }}>{d.label}</button>
            ))}
          </div>
        </div>
        {survey && (
          <>
            <div className="dl">
              <div className="dl-item"><span className="k">Đại lý</span><span className="v">{survey.config?.dealerName || dealer}</span></div>
              <div className="dl-item"><span className="k">Domain Survey</span><span className="v mono">{survey.config?.surveyDomainUrl || '—'}</span></div>
              <div className="dl-item"><span className="k">URL điều hướng</span><span className="v mono">{survey.computedRedirectUrl || '—'}</span></div>
            </div>
            <div className="table-wrap">
              <table>
                <thead><tr><th>Survey ID</th><th>Mã HĐ</th><th>Khách hàng</th><th>Trạng thái</th></tr></thead>
                <tbody>
                  {(survey.dispatchLogs || []).map((l, i) => (
                    <tr key={i} className="clickable" title="Nhấp đúp để xem chi tiết" onDoubleClick={() => setDetailRow({ title: `Nhật ký khảo sát — ${l.surveyId}`, row: l })}><td className="mono">{l.surveyId}</td><td className="mono">{l.contractCode || '—'}</td><td>{l.customerName || '—'}</td><td><StatusBadge value={l.surveyStatus || 'SENT'} /></td></tr>
                  ))}
                  {(!survey.dispatchLogs || survey.dispatchLogs.length === 0) && <tr><td colSpan={4} className="center muted">Chưa có nhật ký gửi survey.</td></tr>}
                </tbody>
              </table>
            </div>
          </>
        )}
      </div>

      <div className="card">
        <div className="card-header">
          <h2 className="card-title">Xem trước Mẫu Email Hệ thống &amp; Cổng Brevo API v3</h2>
          <div className="row">
            <button type="button" className="btn success xs" onClick={() => setBrevoOpen(true)}>
              Cấu hình Brevo &amp; Gửi Test
            </button>
            {['GUI_DOI_TAC', 'GUI_OTP', 'KET_THUC_HD'].map(t => (
              <button key={t} type="button" className={`btn xs ${tplType === t ? '' : 'gray'}`}
                onClick={() => { setTplType(t); loadEmail(t) }}>{t}</button>
            ))}
          </div>
        </div>
        {emailTpl && (
          <div style={{ background: '#f8fafc', padding: 12, borderRadius: 6, border: '1px solid var(--border)' }}>
            <div style={{ fontWeight: 700, marginBottom: 6 }}>{emailTpl.subject || emailTpl.title || tplType}</div>
            <div style={{ whiteSpace: 'pre-wrap', fontSize: 13 }}>{emailTpl.body || emailTpl.content || JSON.stringify(emailTpl)}</div>
          </div>
        )}
      </div>

      <div className="card">
        <div className="card-header"><h2 className="card-title">Giới thiệu & Liên hệ MiniContract</h2></div>
        {about && <p className="muted" style={{ marginTop: 0 }}>{about.description || about.title || 'MiniContract — Giải pháp Hợp đồng điện tử'}</p>}
        <div className="form-grid">
          <div><label>Họ tên</label><input value={contact.fullName} onChange={e => setContact(p => ({ ...p, fullName: e.target.value }))} /></div>
          <div><label>Email</label><input value={contact.email} onChange={e => setContact(p => ({ ...p, email: e.target.value }))} /></div>
          <div><label>SĐT</label><input value={contact.phone} onChange={e => setContact(p => ({ ...p, phone: e.target.value }))} /></div>
          <div><label>Nội dung</label><input value={contact.message} onChange={e => setContact(p => ({ ...p, message: e.target.value }))} /></div>
        </div>
        <button type="button" className="btn sm" onClick={async () => {
          try { await api.postHomeContact(contact); setContact({ fullName: '', email: '', phone: '', message: '' }); flash(true, 'Đã gửi thông tin liên hệ!') }
          catch (e) { flash(false, e.message) }
        }}>Gửi liên hệ</button>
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

      {brevoOpen && (
        <EmailSendAndBrevoModal
          initialTab="config"
          onClose={() => setBrevoOpen(false)}
        />
      )}
    </div>
  )
}
