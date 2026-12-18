/**
 * ContractDetailPage.jsx — Không gian làm việc Hợp đồng Điện tử toàn trang (Wave 2 Tier-A).
 * Thay thế hoàn toàn ContractFormModal (1180px) + ContractDetailModal + 4 modal lồng nhau
 * (ESignModal, PdfPreviewModal, EmailSendAndBrevoModal, VaultPicker).
 * - Route /contracts/new: Biểu mẫu soạn thảo hợp đồng toàn trang (Thông tin pháp lý, Các bên A/B/C, Điều khoản mẫu, Người kiểm duyệt, Tệp đính kèm).
 * - Route /contracts/:id: Breadcrumb + Action bar + 4 KPI cards + 6 tab cấu trúc với khu ký tay Canvas, Brevo Email, Phụ lục/Gia hạn, Legal Review & Audit inline.
 */
import React, { useEffect, useMemo, useRef, useState } from 'react'
import { Link, NavLink, useNavigate, useParams, useSearchParams } from 'react-router-dom'
import {
  api,
  contractPdfUrl,
  downloadUrlFile,
  exportContractsXlsxUrl,
  fmtDate,
  fmtDateTime,
  fmtMoney,
  lookups,
  ROLES,
  templateEnterpriseUrl,
  templateStandardUrl,
} from '../api'
import { Icon, WorkflowStepper } from '../components/EnterprisePrimitives'
import { BulkEnvelopeCsvModal, PdfFieldPlacer, SigningOrderStepper } from '../components/ContractSigningComponents'
import { ElectronicSignatureStampPreview, renderTypedSignaturePng } from '../components/ESignModal'
import { Flash, StatusBadge } from '../components/UiKit'
import { openVinaPdfPreview, useVinaPageExport } from '../vinacore-ui/index.js'

const HANDWRITING_STYLES = [
  { id: 'classic', label: 'Nét nghiêng thanh lịch', font: 'italic 44px "Brush Script MT", "Segoe Script", "Comic Sans MS", Georgia, serif', color: '#1d4ed8' },
  { id: 'executive', label: 'Chữ ký lãnh đạo', font: 'italic 700 38px Georgia, "Times New Roman", serif', color: '#0f172a' },
  { id: 'modern', label: 'Nét bút hiện đại', font: 'italic 600 40px "Lucida Handwriting", "Segoe Print", cursive, serif', color: '#0f766e' },
]

const VALID_TABS = ['info', 'esign', 'review', 'annexes', 'history', 'audit']

const emptyParty = (role = 1) => ({
  name: '',
  customerCodeSys: '',
  customerCode: '',
  customerName: '',
  taxCode: '',
  email: '',
  phone: '',
  zaloUserID: '',
  representName: '',
  representPosition: '',
  bankName: '',
  bankAccountNo: '',
  valContract: 0,
  role,
  flagOrgCreate: role === 0,
})

function resolveEffectiveStage(c) {
  if (!c) return 'Draft'
  if (c.workflowStage && c.workflowStage !== 'Draft') return c.workflowStage
  if (c.status === 3) return 'FullyExecuted'
  if (c.status === 4) return 'Terminated'
  if (c.status === 2) return 'WaitingPartyB'
  if (c.status === 1) return 'WaitingPartyA'
  return c.workflowStage || 'Draft'
}

export default function ContractDetailPage({ mode: forcedMode = null }) {
  const { id: rawId } = useParams()
  const [sp, setSp] = useSearchParams()
  const nav = useNavigate()

  const isCreateRoute = forcedMode === 'create' || !rawId || rawId === 'new'
  const contractId = isCreateRoute ? null : Number(rawId)
  const isEditMode = !isCreateRoute && sp.get('edit') === '1'

  const initTab = VALID_TABS.includes(sp.get('tab')) ? sp.get('tab') : 'info'
  const [tab, setTab] = useState(initTab)

  // Core detail state
  const [c, setC] = useState(null)
  const [md, setMd] = useState(null)
  const [audits, setAudits] = useState([])
  const [jobs, setJobs] = useState([])
  const [linkedAnnexes, setLinkedAnnexes] = useState([])
  const [loading, setLoading] = useState(!isCreateRoute)
  const [msg, setMsg] = useState(null)
  const [showAll86Fields, setShowAll86Fields] = useState(false)

  // Inline Finish panel
  const [finishBox, setFinishBox] = useState(false)
  const [finishReason, setFinishReason] = useState('')
  const [finishDesc, setFinishDesc] = useState('')

  // Inline OTP state
  const [otpFor, setOtpFor] = useState(null)
  const [otpCode, setOtpCode] = useState('')

  // Tab 2: Inline E-Sign Studio + Elements + Vault
  const [signPartyId, setSignPartyId] = useState('')
  const [signMode, setSignMode] = useState('DRAW') // DRAW | TYPE | CKS
  const [penColor, setPenColor] = useState('#1d4ed8')
  const [hasStroke, setHasStroke] = useState(false)
  const [drawnPreview, setDrawnPreview] = useState('')
  const [typedName, setTypedName] = useState('')
  const [typedStyleId, setTypedStyleId] = useState('classic')
  const [typedPreview, setTypedPreview] = useState('')
  const [cksSignType, setCksSignType] = useState('USBTOKEN')
  const [serialNumberCA, setSerialNumberCA] = useState('')
  const [signOtpCode, setSignOtpCode] = useState('')
  const [signReason, setSignReason] = useState('Tôi đã đọc, hiểu rõ và đồng ý toàn bộ nội dung hợp đồng điện tử.')
  const [signBusy, setSignBusy] = useState(false)
  const canvasRef = useRef(null)
  const drawingRef = useRef(false)
  const lastPtRef = useRef(null)

  const [newEl, setNewEl] = useState({ elementName: 'Chữ ký số', elementType: 'DIGITAL', partyCode: 'PARTY_B', pageIdx: 1, elementX: 80, elementY: 600 })
  const [docSigFields, setDocSigFields] = useState([])
  const [bulkModalTpl, setBulkModalTpl] = useState(null)
  const [fieldSyncBusy, setFieldSyncBusy] = useState(false)
  const [applyPdfBusy, setApplyPdfBusy] = useState(false)
  const [vaultOpen, setVaultOpen] = useState(false)
  const [vaultDocs, setVaultDocs] = useState([])
  const [vaultQ, setVaultQ] = useState('')

  // Tab 3: Legal Review & Checkers
  const [reviewNote, setReviewNote] = useState('')
  const [terminateReason, setTerminateReason] = useState('')
  const [newChecker, setNewChecker] = useState({ userCode: '', userName: '', email: '', position: '', role: 'checker' })
  const [sysUsers, setSysUsers] = useState([])

  // Tab 4: Annex & Renewal inline forms
  const [amendForm, setAmendForm] = useState({
    title: '',
    newValue: '',
    newEffDateEnd: '',
    reason: 'Cập nhật phạm vi dịch vụ và giá trị nghiệm thu',
    bodyAppend: 'Điều chỉnh đơn giá và thời hạn thực hiện theo biên bản thỏa thuận giữa hai bên.',
  })
  const [renewForm, setRenewForm] = useState({
    start: new Date().toISOString().slice(0, 10),
    end: new Date(Date.now() + 365 * 86400000).toISOString().slice(0, 10),
    newValue: '',
    note: '',
  })
  const [createdChild, setCreatedChild] = useState(null)

  // Tab 5: Brevo Email & Resend inline
  const [emailCfg, setEmailCfg] = useState(null)
  const [emailPartyId, setEmailPartyId] = useState('')
  const [emailOverride, setEmailOverride] = useState('')
  const [emailNote, setEmailNote] = useState('Vui lòng kiểm tra nội dung và thực hiện ký điện tử hợp đồng đúng thời hạn.')
  const [emailBusy, setEmailBusy] = useState(false)
  const [showBrevoCfg, setShowBrevoCfg] = useState(false)
  const [brevoForm, setBrevoForm] = useState({ apiKey: '', senderEmail: '', senderName: 'MiniContract — Hợp đồng Điện tử', replyToEmail: '' })
  const [brevoTestTo, setBrevoTestTo] = useState('')
  const [brevoSaveBusy, setBrevoSaveBusy] = useState(false)
  const [brevoTestBusy, setBrevoTestBusy] = useState(false)
  const [resendChannel, setResendChannel] = useState('EMAIL')

  const flash = (ok, text) => {
    setMsg({ ok, text })
    if (ok) window.setTimeout(() => setMsg(prev => (prev?.text === text ? null : prev)), 5000)
  }

  useEffect(() => {
    const t = sp.get('tab')
    if (t && VALID_TABS.includes(t)) setTab(t)
  }, [sp])

  const switchTab = (nextTab) => {
    setTab(nextTab)
    const next = new URLSearchParams(sp)
    next.set('tab', nextTab)
    setSp(next, { replace: true })
  }

  const loadDetail = async (id = contractId) => {
    if (!id || Number.isNaN(id)) return
    setLoading(true)
    try {
      const [detail, modal, wfAudits, wfListRes, cfgRes, envFieldsRes] = await Promise.all([
        api.contract(id),
        api.modalData(id).catch(() => null),
        api.proWorkflowAudits(id).catch(() => ({ items: [] })),
        api.proWorkflows().catch(() => ({ items: [] })),
        api.emailConfig().catch(() => null),
        api.getEnvelopeFields(id).catch(() => null),
      ])
      setC(detail)
      setMd(modal)
      setAudits(wfAudits?.items || [])
      if (envFieldsRes?.documentSignatureFields) {
        setDocSigFields(envFieldsRes.documentSignatureFields)
      }

      const allWf = wfListRes?.items || []
      const children = allWf.filter(x =>
        x.id !== detail.id && (
          Number(x.amendedFromContractId) === Number(detail.id) ||
          (detail.contractNo && x.contractNo && x.contractNo.startsWith(detail.contractNo) && x.id !== detail.id) ||
          (detail.code && x.code && x.code.startsWith(`${detail.code}-`))
        )
      )
      setLinkedAnnexes(children)

      if (cfgRes) {
        setEmailCfg(cfgRes)
        setBrevoForm(p => ({
          ...p,
          senderEmail: cfgRes.senderEmail || p.senderEmail,
          senderName: cfgRes.senderName || p.senderName,
          replyToEmail: cfgRes.replyToEmail || p.replyToEmail,
        }))
      }

      if (detail?.code) {
        api.processingJobs(detail.code).then(r => setJobs(r?.items || [])).catch(() => setJobs([]))
      }

      // Pre-fill annex / renew / email / sign defaults
      setAmendForm(p => ({
        ...p,
        title: p.title || `Phụ lục sửa đổi — ${detail.title}`,
        newValue: detail.value ?? '',
        newEffDateEnd: detail.effDateEnd ? String(detail.effDateEnd).slice(0, 10) : '',
      }))
      setRenewForm(p => ({
        ...p,
        newValue: detail.value ?? '',
        note: `Gia hạn tự động 12 tháng từ HĐ ${detail.code}`,
      }))

      const parties = detail?.parties || []
      const firstUnsigned = parties.find(p => !p.hasSigned) || parties[0]
      if (firstUnsigned) {
        setSignPartyId(prev => (prev && parties.some(x => String(x.id) === String(prev)) ? prev : String(firstUnsigned.id)))
        setTypedName(prev => prev || firstUnsigned.representName || firstUnsigned.userNameSign || firstUnsigned.name || '')
      }
      const firstEmailParty = parties.find(p => !p.hasSigned && p.email) || parties[0]
      if (firstEmailParty) {
        setEmailPartyId(prev => prev || String(firstEmailParty.id))
        setEmailOverride(prev => prev || firstEmailParty.email || '')
      }
    } catch (e) {
      flash(false, e.message)
    } finally {
      setLoading(false)
    }
  }

  useEffect(() => {
    if (!isCreateRoute && contractId) {
      loadDetail(contractId)
      lookups.sysUsers('').then(r => setSysUsers(r.items || [])).catch(e => flash(false, e?.message || 'Không tải được danh sách người dùng hệ thống.'))
    }
  }, [contractId, isCreateRoute])

  // Export bar integration
  useVinaPageExport({
    title: isCreateRoute ? 'Lập Hợp đồng Điện tử mới' : (c ? `Hợp đồng ${c.contractNo || c.code}` : 'Chi tiết Hợp đồng'),
    excelLabel: 'Xuất Excel Hợp đồng',
    pdfLabel: 'Xem & In PDF A4 Hợp đồng',
    onExcel: !isCreateRoute && c
      ? () => downloadUrlFile(exportContractsXlsxUrl({ contractNo: c.contractNo || undefined, q: c.code }), `HopDong-${c.code}.xlsx`)
      : null,
    onPdf: !isCreateRoute && c
      ? () => openVinaPdfPreview(
          contractPdfUrl(c.id, true),
          `Hợp đồng ${c.contractNo || c.code} — ${c.title}`,
          `HopDong-${c.code || c.id}.pdf`
        )
      : null,
  }, [isCreateRoute, c?.id, c?.code, c?.contractNo, c?.title])

  // Canvas & Typed signature helpers for Tab 2
  const sortedParties = useMemo(
    () => [...(c?.parties || [])].sort((a, b) => (a.signOrder || 0) - (b.signOrder || 0) || a.id - b.id),
    [c?.parties]
  )
  const nextUnsignedParty = useMemo(() => sortedParties.find(p => !p.hasSigned), [sortedParties])
  const selectedSignParty = useMemo(
    () => sortedParties.find(p => String(p.id) === String(signPartyId)) || nextUnsignedParty || sortedParties[0] || null,
    [sortedParties, signPartyId, nextUnsignedParty]
  )

  useEffect(() => {
    if (signMode !== 'TYPE') return
    const st = HANDWRITING_STYLES.find(s => s.id === typedStyleId) || HANDWRITING_STYLES[0]
    setTypedPreview(renderTypedSignaturePng(typedName || selectedSignParty?.name || 'Đại diện ký', st))
  }, [signMode, typedName, typedStyleId, selectedSignParty?.name])

  const resetCanvas = () => {
    const cv = canvasRef.current
    if (!cv) return
    const ctx = cv.getContext('2d')
    ctx.fillStyle = '#ffffff'
    ctx.fillRect(0, 0, cv.width, cv.height)
    setHasStroke(false)
    setDrawnPreview('')
  }

  useEffect(() => {
    if (tab === 'esign' && signMode === 'DRAW' && canvasRef.current) {
      resetCanvas()
    }
  }, [tab, signMode, c?.id])

  const getCanvasPoint = (e) => {
    const cv = canvasRef.current
    const rect = cv.getBoundingClientRect()
    const clientX = e.touches ? e.touches[0].clientX : e.clientX
    const clientY = e.touches ? e.touches[0].clientY : e.clientY
    return {
      x: ((clientX - rect.left) / rect.width) * cv.width,
      y: ((clientY - rect.top) / rect.height) * cv.height,
    }
  }

  const onPointerDown = (e) => {
    if (!canvasRef.current) return
    e.preventDefault()
    drawingRef.current = true
    const pt = getCanvasPoint(e)
    lastPtRef.current = pt
    const ctx = canvasRef.current.getContext('2d')
    ctx.fillStyle = penColor
    ctx.beginPath()
    ctx.arc(pt.x, pt.y, 1.4, 0, Math.PI * 2)
    ctx.fill()
    setHasStroke(true)
  }

  const onPointerMove = (e) => {
    if (!drawingRef.current || !canvasRef.current) return
    e.preventDefault()
    const pt = getCanvasPoint(e)
    const prev = lastPtRef.current || pt
    const ctx = canvasRef.current.getContext('2d')
    ctx.strokeStyle = penColor
    ctx.lineWidth = 2.8
    ctx.lineCap = 'round'
    ctx.lineJoin = 'round'
    ctx.beginPath()
    ctx.moveTo(prev.x, prev.y)
    ctx.lineTo(pt.x, pt.y)
    ctx.stroke()
    lastPtRef.current = pt
    setHasStroke(true)
  }

  const onPointerUp = () => {
    if (!drawingRef.current) return
    drawingRef.current = false
    lastPtRef.current = null
    if (canvasRef.current) {
      setDrawnPreview(canvasRef.current.toDataURL('image/png'))
    }
  }

  // Action runner
  const act = async (fn, okText) => {
    try {
      const r = await fn()
      flash(true, okText || r?.msg || 'Thao tác thành công!')
      await loadDetail(contractId)
      return r
    } catch (e) {
      flash(false, e.message)
      return null
    }
  }

  const handleConfirmInlineSign = async () => {
    if (!c || !selectedSignParty) return
    if (selectedSignParty.hasSigned) {
      return flash(false, `Bên '${selectedSignParty.name}' đã ký hợp đồng này trước đó.`)
    }
    let sigImage = null
    if (signMode === 'DRAW') {
      if (!hasStroke || !canvasRef.current) {
        return flash(false, 'Vui lòng vẽ chữ ký tay lên khung Canvas trước khi xác nhận.')
      }
      sigImage = canvasRef.current.toDataURL('image/png')
    } else if (signMode === 'TYPE') {
      if (!typedName.trim()) {
        return flash(false, 'Vui lòng nhập họ tên để tạo chữ ký viết tay.')
      }
      const st = HANDWRITING_STYLES.find(s => s.id === typedStyleId) || HANDWRITING_STYLES[0]
      sigImage = renderTypedSignaturePng(typedName.trim(), st)
    }

    const activeSignerDisplay = (signMode === 'TYPE' && typedName.trim())
      ? typedName.trim()
      : (selectedSignParty.representName || selectedSignParty.userNameSign || selectedSignParty.name || 'Người ký')

    setSignBusy(true)
    try {
      const res = await api.esign(c.id, {
        actionMode: 'approve_send',
        partyId: Number(selectedSignParty.id),
        method: 0,
        signType: signMode === 'CKS' ? cksSignType : (signMode === 'DRAW' ? 'ELECTRONIC_DRAW' : 'ELECTRONIC_TYPE'),
        elementType: signMode === 'CKS' ? 'DIGITAL' : 'ELECTRONIC',
        signMode,
        signerDisplayName: activeSignerDisplay,
        signatureImageBase64: sigImage,
        signingReason: signReason.trim() || 'Đồng ý ký kết hợp đồng điện tử',
        serialNumberCA: serialNumberCA.trim() || undefined,
        otpCode: signOtpCode.trim() || undefined,
        signFrom: 'WEB_FULLPAGE_ESIGN',
      })
      flash(true, res.msg || 'Ký điện tử thành công! Chữ ký & chứng thư X.509 RSA-SHA256 đã được niêm phong vào PDF.')
      await loadDetail(contractId)
    } catch (err) {
      flash(false, err.message)
    } finally {
      setSignBusy(false)
    }
  }

  const reqOtp = async (pid) => {
    try {
      const r = await api.otp(contractId, pid)
      setOtpFor(pid)
      setOtpCode(r.code || '')
      flash(true, r.msg || 'Đã phát hành mã OTP xác thực cho bên ký.')
    } catch (e) {
      flash(false, e.message)
    }
  }

  const openA4Pdf = (url = contractPdfUrl(c.id, true), title = `Hợp đồng ${c.contractNo || c.code} — ${c.title}`, fileName = `HopDong-${c.code || c.id}.pdf`) => {
    openVinaPdfPreview(url, title, fileName)
  }

  const loadVaultDocs = async (q = vaultQ) => {
    try {
      const r = await api.documents({ q: q || undefined, page: 0, pageSize: 20 })
      setVaultDocs(r.items || [])
    } catch {
      setVaultDocs([])
    }
  }

  // If Create Route or Edit Mode -> render full-page Contract Authoring Form
  if (isCreateRoute || isEditMode) {
    return (
      <ContractAuthoringFullPage
        mode={isEditMode ? 'edit' : 'create'}
        initial={isEditMode ? c : null}
        loadingInitial={isEditMode && loading}
        onCancel={() => isEditMode ? nav(`/contracts/${contractId}`, { replace: true }) : nav('/contracts')}
        onSaved={(savedId, message) => {
          nav(`/contracts/${savedId}`, { replace: true, state: { flashOk: message } })
          if (message) flash(true, message)
          if (Number(savedId) === Number(contractId)) {
            loadDetail(savedId)
          }
        }}
      />
    )
  }

  if (loading && !c) {
    return (
      <div className="card">
        <div className="row" style={{ justifyContent: 'space-between', marginBottom: 12 }}>
          <Link to="/contracts" className="btn ghost sm">← Quay lại danh sách</Link>
        </div>
        <p className="muted">Đang tải hồ sơ hợp đồng #{contractId}...</p>
      </div>
    )
  }

  if (!c) {
    return (
      <div className="card">
        <Flash msg={msg} onClose={() => setMsg(null)} />
        <p className="muted">Không tìm thấy hợp đồng #{rawId}.</p>
        <Link to="/contracts" className="btn sm">← Quay lại danh sách Hợp đồng</Link>
      </div>
    )
  }

  const checkers = md?.checkers || []
  const userAccesses = md?.userAccesses || []
  const sendHists = md?.sendHists || []
  const finishReasons = md?.finishReasons || []
  const effectiveStage = resolveEffectiveStage(c)
  const signedCount = sortedParties.filter(p => p.hasSigned).length
  const isCompleted = c.status === 3 || effectiveStage === 'FullyExecuted'
  const stepIdx = c.status === 3 ? 4 : c.status === 2 ? 3 : c.status === 1 ? 2 : effectiveStage === 'LegalReview' ? 1 : 0
  const activeImagePreview = signMode === 'DRAW' ? drawnPreview : signMode === 'TYPE' ? typedPreview : ''
  const activeSignerDisplay = (signMode === 'TYPE' && typedName.trim())
    ? typedName.trim()
    : (selectedSignParty?.representName || selectedSignParty?.userNameSign || selectedSignParty?.name || 'Người ký')

  return (
    <div>
      {/* Breadcrumb + Header Action Bar */}
      <div className="card" style={{ marginBottom: 16 }}>
        <div className="row" style={{ justifyContent: 'space-between', alignItems: 'flex-start', gap: 12, marginBottom: 12 }}>
          <div style={{ minWidth: 0, flex: '1 1 320px' }}>
            <div className="muted" style={{ display: 'flex', alignItems: 'center', gap: 6, flexWrap: 'wrap', marginBottom: 6 }}>
              <span>MiniContract</span>
              <span>/</span>
              <Link to="/contracts" style={{ color: 'var(--brand)', textDecoration: 'none', fontWeight: 600 }}>Hợp đồng Điện tử</Link>
              <span>/</span>
              <span className="mono" style={{ color: 'var(--text)', fontWeight: 700 }}>{c.code}</span>
              {c.amendmentNo > 0 && <span className="badge primary">Phụ lục #{c.amendmentNo}</span>}
            </div>
            <div style={{ display: 'flex', alignItems: 'center', gap: 10, flexWrap: 'wrap' }}>
              <h1 style={{ margin: 0, fontSize: 20, fontWeight: 800, color: 'var(--text)', letterSpacing: '-0.02em' }}>
                {c.title}
              </h1>
              <StatusBadge value={c.status} />
              {!(c.status === 0 && effectiveStage === 'Draft') && <StatusBadge value={effectiveStage} />}
            </div>
            <div className="muted" style={{ marginTop: 4 }}>
              Số HĐ: <b className="mono">{c.contractNo || c.code}</b> · Loại: <b>{c.type || 'Chưa phân loại'}</b> · Ngày lập: {fmtDate(c.contractDate || c.createdAt)} · Kênh: {c.channelTypeContract || 'EMAIL'} / {c.signType || 'USBTOKEN'}
            </div>
          </div>

          <div className="row" style={{ gap: 6, flexWrap: 'wrap', justifyContent: 'flex-end' }}>
            <Link to="/contracts" className="btn gray sm">← Quay lại danh sách</Link>
            {!isCompleted && c.status !== 4 && (
              <button type="button" className="btn success sm" onClick={() => switchTab('esign')}>
                <Icon name="signature" size={14} />
                <span>Ký số / Vẽ chữ ký tay</span>
              </button>
            )}
            <button type="button" className="btn ghost sm" onClick={() => switchTab('history')}>
              Gửi duyệt / Brevo Email
            </button>
            <button type="button" className="btn sm" onClick={() => openA4Pdf()}>
              <Icon name="printer" size={14} />
              <span>Xem &amp; In PDF A4</span>
            </button>
            <button type="button" className="btn ghost sm" onClick={() => switchTab('annexes')}>
              + Tạo Phụ lục / Gia hạn
            </button>
          </div>
        </div>

        {/* Secondary operational toolbar */}
        <div className="row" style={{ gap: 6, flexWrap: 'wrap', paddingTop: 10, borderTop: '1px solid #f1f5f9' }}>
          <button
            type="button"
            className="btn ghost xs"
            onClick={() => openA4Pdf(
              templateEnterpriseUrl(c.id, 'pdf'),
              `Mẫu HĐDV Doanh nghiệp — ${c.contractNo || c.code}`,
              `HopDongDV-Enterprise-${c.id}.pdf`
            )}
          >
            <Icon name="printer" size={13} />
            <span>HĐDV DN (.pdf)</span>
          </button>
          <button
            type="button"
            className="btn ghost xs"
            onClick={async () => {
              try {
                const res = await lookups.tempContracts(c.tContractCode || '')
                const tpl = (res.items || []).find(t => t.tContractCode === c.tContractCode) || (res.items || [])[0]
                if (!tpl) return flash(false, 'Chưa có mẫu hợp đồng chuẩn để gửi hàng loạt.')
                setBulkModalTpl(tpl)
              } catch (ex) {
                flash(false, ex.message)
              }
            }}
          >
            Gửi hàng loạt từ Mẫu (CSV)
          </button>
          <a className="btn ghost xs" href={templateStandardUrl(c.id, 'docx')} download>
            <Icon name="download" size={13} />
            <span>HĐDV Chuẩn (.docx)</span>
          </a>
          {c.status === 0 && (
            <button type="button" className="btn ghost xs" onClick={() => nav(`/contracts/${c.id}?edit=1`)}>
              Sửa nội dung HĐ
            </button>
          )}
          {c.status === 0 && (
            <button type="button" className="btn success xs" onClick={() => act(() => api.sendContract(c.id))}>
              Gửi ký ngay
            </button>
          )}
          {(c.status === 1 || c.status === 2) && (
            <button type="button" className="btn warning xs" onClick={() => setFinishBox(v => !v)}>
              Kết thúc HĐ
            </button>
          )}
          <button
            type="button"
            className="btn ghost xs"
            onClick={async () => {
              const r = await act(() => api.copyContract(c.id), 'Đã sao chép sang hợp đồng mới!')
              const newId = r?.newId || r?.id || r?.contract?.id
              if (newId) nav(`/contracts/${newId}`)
            }}
          >
            Sao chép HĐ
          </button>
          {c.status !== 3 && c.status !== 4 && (
            <button type="button" className="btn gray xs" onClick={() => act(() => api.cancelContract(c.id), 'Đã hủy hợp đồng.')}>
              Hủy HĐ
            </button>
          )}
          {(c.status === 0 || c.status === 4) && (
            <button
              type="button"
              className="btn danger xs"
              onClick={async () => {
                try {
                  await api.deleteContract(c.id)
                  nav('/contracts')
                } catch (e) {
                  flash(false, e.message)
                }
              }}
            >
              Xóa HĐ
            </button>
          )}
        </div>

        {finishBox && (
          <div className="card" style={{ background: '#fffbeb', borderColor: '#fde68a', marginTop: 12, marginBottom: 0 }}>
            <div className="form-grid" style={{ marginBottom: 8 }}>
              <div>
                <label>Lý do kết thúc HĐ</label>
                <select value={finishReason} onChange={e => setFinishReason(e.target.value)}>
                  <option value="">-- Chọn lý do kết thúc --</option>
                  {finishReasons.map(r => (
                    <option key={r.id || r.contractFinishReasonCode} value={r.contractFinishReasonCode}>
                      {r.contractFinishReasonCode} — {r.contractFinishReasonName}
                    </option>
                  ))}
                  {finishReasons.length === 0 && <option value="F01">F01 — Hoàn tất thanh lý</option>}
                </select>
              </div>
              <div>
                <label>Mô tả kết thúc</label>
                <input value={finishDesc} onChange={e => setFinishDesc(e.target.value)} placeholder="Ghi chú biên bản thanh lý / kết thúc..." />
              </div>
            </div>
            <div className="row" style={{ justifyContent: 'flex-end' }}>
              <button type="button" className="btn gray sm" onClick={() => setFinishBox(false)}>Đóng</button>
              <button
                type="button"
                className="btn warning sm"
                onClick={() => act(async () => {
                  const r = await api.finishContract(c.id, { contractFinishReasonCode: finishReason || 'F01', finishDescription: finishDesc })
                  setFinishBox(false)
                  return r
                }, 'Đã kết thúc hợp đồng!')}
              >
                Xác nhận Kết thúc HĐ
              </button>
            </div>
          </div>
        )}

        <WorkflowStepper steps={['Soạn thảo', 'Thẩm định PC', 'Đã gửi ký', 'Đang ký', 'Hoàn tất']} currentIdx={stepIdx} />
      </div>

      <Flash msg={msg} onClose={() => setMsg(null)} />

      {/* 4 KPI Cards */}
      <div className="kpi-grid">
        <div className="kpi" onClick={() => switchTab('info')}>
          <div className="kpi-top">
            <span className="kpi-label">Giá trị Hợp đồng</span>
            <span className="kpi-icon"><Icon name="finance" size={16} /></span>
          </div>
          <div className="kpi-val">{fmtMoney(c.value, c.currencyCode)}</div>
          <div className="kpi-sub">
            <span>Đã TT: {fmtMoney(c.valPaymented, c.currencyCode)}</span>
            <span>Còn lại: {fmtMoney(c.valRemain, c.currencyCode)}</span>
          </div>
        </div>

        <div className="kpi" onClick={() => switchTab('esign')}>
          <div className="kpi-top">
            <span className="kpi-label">Tiến độ Ký các bên</span>
            <span className="kpi-icon"><Icon name="signature" size={16} /></span>
          </div>
          <div className="kpi-val">{signedCount} / {sortedParties.length} bên</div>
          <div className="kpi-sub">
            <span>{c.signingMode || (c.flagCheckOrderSign ? 'SEQUENTIAL' : 'PARALLEL')}</span>
            <span>{c.signType || 'USBTOKEN'}</span>
          </div>
        </div>

        <div className="kpi" onClick={() => switchTab('review')}>
          <div className="kpi-top">
            <span className="kpi-label">Hiệu lực &amp; Thẩm định</span>
            <span className="kpi-icon"><Icon name="shield" size={16} /></span>
          </div>
          <div className="kpi-val" style={{ fontSize: 17, display: 'flex', alignItems: 'center', gap: 6, flexWrap: 'wrap' }}>
            <StatusBadge value={effectiveStage} />
            <StatusBadge value={c.signingMode || (c.flagCheckOrderSign ? 'SEQUENTIAL' : 'PARALLEL')} />
          </div>
          <div className="kpi-sub">
            <span>{fmtDate(c.effDateStart)} → {fmtDate(c.effDateEnd)}</span>
            <span>{checkers.length} checker</span>
          </div>
        </div>

        <div className="kpi" onClick={() => switchTab('audit')}>
          <div className="kpi-top">
            <span className="kpi-label">Hồ sơ, Gửi tin &amp; Audit</span>
            <span className="kpi-icon"><Icon name="activity" size={16} /></span>
          </div>
          <div className="kpi-val">{(c.files || []).length} tệp · {(c.elements || []).length} ô ký</div>
          <div className="kpi-sub">
            <span>{sendHists.length} lượt gửi</span>
            <span>{linkedAnnexes.length} phụ lục · {audits.length} audit</span>
          </div>
        </div>
      </div>

      {/* 6 Structured Tabs */}
      <div className="card">
        <div className="tabs" role="tablist" aria-label="Phân hệ chi tiết hợp đồng">
          <button type="button" role="tab" aria-selected={tab === 'info'} className={`tab-btn ${tab === 'info' ? 'active' : ''}`} onClick={() => switchTab('info')}>
            1. Nội dung &amp; Các bên ký ({sortedParties.length})
          </button>
          <button type="button" role="tab" aria-selected={tab === 'esign'} className={`tab-btn ${tab === 'esign' ? 'active' : ''}`} onClick={() => switchTab('esign')}>
            2. Ký số (E-Sign), Ô ký &amp; Tệp ({(c.elements?.length || 0) + (c.files?.length || 0)})
          </button>
          <button type="button" role="tab" aria-selected={tab === 'review'} className={`tab-btn ${tab === 'review' ? 'active' : ''}`} onClick={() => switchTab('review')}>
            3. Phê duyệt / Legal Review &amp; Checkers ({checkers.length})
          </button>
          <button type="button" role="tab" aria-selected={tab === 'annexes'} className={`tab-btn ${tab === 'annexes' ? 'active' : ''}`} onClick={() => switchTab('annexes')}>
            4. Phụ lục &amp; Gia hạn ({linkedAnnexes.length})
          </button>
          <button type="button" role="tab" aria-selected={tab === 'history'} className={`tab-btn ${tab === 'history' ? 'active' : ''}`} onClick={() => switchTab('history')}>
            5. Lịch sử Gửi &amp; Brevo ({sendHists.length})
          </button>
          <button type="button" role="tab" aria-selected={tab === 'audit'} className={`tab-btn ${tab === 'audit' ? 'active' : ''}`} onClick={() => switchTab('audit')}>
            6. Chứng nhận &amp; Workflow Audit ({audits.length})
          </button>
        </div>

        {/* ══════════════════════════════════════════════════════════════════
            TAB 1: NỘI DUNG & CÁC BÊN KÝ (Split Legal Header + Live A4 Preview)
           ══════════════════════════════════════════════════════════════════ */}
        {tab === 'info' && (
          <div className="mc-contract-split">
            <div>
              {c.amendedFromContractId && (
                <div className="flash ok" style={{ marginBottom: 12 }}>
                  <span>
                    Hợp đồng này là <b>Phụ lục sửa đổi #{c.amendmentNo || 1}</b> của hợp đồng gốc <b>{c.contractRefNo || `#${c.amendedFromContractId}`}</b>.
                  </span>
                  <Link to={`/contracts/${c.amendedFromContractId}`} className="btn ghost xs">Mở HĐ gốc →</Link>
                </div>
              )}

              {isCompleted && (
                <div className="cert-card">
                  <div className="cert-header">
                    <div className="cert-seal">
                      <svg width="34" height="34" viewBox="0 0 48 48" fill="none" aria-hidden="true">
                        <rect width="48" height="48" rx="12" fill="#059669" />
                        <path d="M18.5 24.5L22.2 28.2L30 20.4" stroke="#ffffff" strokeWidth="3" strokeLinecap="round" strokeLinejoin="round" />
                      </svg>
                      <div>
                        <div style={{ fontWeight: 800, color: '#065f46', fontSize: 13.5 }}>CHỨNG NHẬN HOÀN TẤT KÝ SỐ HỢP ĐỒNG</div>
                        <div className="muted">Mã chứng nhận: <span className="mono">CERT-{c.code}</span> · Hoàn tất: {fmtDateTime(c.completedAt)}</div>
                      </div>
                    </div>
                    <div className="row">
                      <button type="button" className="btn success xs" onClick={() => switchTab('audit')}>Xem Chứng nhận</button>
                      <NavLink className="btn ghost xs" to={`/ESign/Success?contractId=${c.id}&contractCode=${encodeURIComponent(c.code)}`}>Trang công khai</NavLink>
                    </div>
                  </div>
                </div>
              )}

              <div className="section-h" style={{ marginTop: 0 }}>
                <span>Hồ sơ pháp lý Hợp đồng (86 trường dữ liệu chuẩn)</span>
                <button type="button" className="btn ghost xs" onClick={() => setShowAll86Fields(v => !v)}>
                  {showAll86Fields ? 'Thu gọn trường mở rộng' : 'Xem đủ 86 trường pháp lý'}
                </button>
              </div>

              <div className="dl">
                <div className="dl-item"><span className="k">Mã tra cứu / Số HĐ</span><span className="v mono">{c.code} / {c.contractNo || '—'}</span></div>
                <div className="dl-item"><span className="k">Loại HĐ / Mẫu HĐ</span><span className="v">{c.type || '—'} · {c.tContractCode || '—'}</span></div>
                <div className="dl-item"><span className="k">Số HĐ gốc (Tham chiếu)</span><span className="v mono">{c.contractRefNo || '—'}</span></div>
                <div className="dl-item"><span className="k">Giá trị / Quy đổi</span><span className="v">{fmtMoney(c.value, c.currencyCode)} (Tỉ giá: {c.currencyRate ?? 1})</span></div>
                <div className="dl-item"><span className="k">Ngày lập / Hiệu lực</span><span className="v">{fmtDate(c.contractDate || c.createdAt)} · {fmtDate(c.effDateStart)} → {fmtDate(c.effDateEnd)}</span></div>
                <div className="dl-item"><span className="k">Kênh gửi HĐ / OTP</span><span className="v">{c.channelTypeContract || 'EMAIL'} / {c.channelTypeOTP || 'EMAIL'}</span></div>
                <div className="dl-item"><span className="k">Phương thức ký / Chế độ</span><span className="v">{c.signType || 'USBTOKEN'} · {c.signingMode || (c.flagCheckOrderSign ? 'SEQUENTIAL' : 'PARALLEL')}</span></div>
                <div className="dl-item"><span className="k">Trạng thái thực hiện</span><span className="v">{c.effStatusText || (c.effStatus === 1 ? 'Đã kết thúc' : 'Đang thực hiện')}</span></div>
                <div className="dl-item"><span className="k">Đơn vị lập / Người lập</span><span className="v">{c.nntFullName || '—'} · {c.userNameCreate || '—'}</span></div>
              </div>

              {showAll86Fields && (
                <div className="card" style={{ background: '#f8fafc', padding: 14, marginBottom: 14 }}>
                  <div style={{ fontWeight: 700, fontSize: 12.5, marginBottom: 10, color: '#334155' }}>
                    Chi tiết toàn bộ trường mở rộng (Định danh, Tài chính, Quy trình, Cờ bảo mật, Token, Kết thúc)
                  </div>
                  <div className="dl" style={{ marginBottom: 0 }}>
                    <div className="dl-item"><span className="k">NetworkID / ContractCodeOS</span><span className="v mono">{c.networkID || '—'} / {c.contractCodeOS || '—'}</span></div>
                    <div className="dl-item"><span className="k">Tên mẫu (TContracName)</span><span className="v">{c.tContracName || '—'}</span></div>
                    <div className="dl-item"><span className="k">Tiền tệ / Giá trị quy đổi</span><span className="v">{c.currencyName || c.currencyCode} · {fmtMoney(c.valExchange, 'VND')}</span></div>
                    <div className="dl-item"><span className="k">Đã thanh toán / Còn lại</span><span className="v">{fmtMoney(c.valPaymented, c.currencyCode)} / {fmtMoney(c.valRemain, c.currencyCode)}</span></div>
                    <div className="dl-item"><span className="k">Gửi ký / Duyệt / Hoàn tất</span><span className="v">{fmtDateTime(c.sentAt)} · {fmtDateTime(c.apprAt)} · {fmtDateTime(c.completedAt)}</span></div>
                    <div className="dl-item"><span className="k">Người duyệt / Xác nhận</span><span className="v">{c.apprBy || '—'} / {c.confirmBy || '—'}</span></div>
                    <div className="dl-item"><span className="k">Hủy / Kết thúc lúc</span><span className="v">{fmtDateTime(c.cancelAt)} / {fmtDateTime(c.finishedAt)}</span></div>
                    <div className="dl-item"><span className="k">File HĐ / Phiên bản</span><span className="v mono">{c.contractFileName || '—'} ({c.contractFileVersion || 'v1'})</span></div>
                    <div className="dl-item"><span className="k">Đường dẫn file / Thực tế</span><span className="v mono">{c.contractFilePath || c.filePathActual || '—'}</span></div>
                    <div className="dl-item"><span className="k">Cờ Phụ lục / Org tạo</span><span className="v">{c.flagContractAnnex ? 'Phụ lục' : 'HĐ chính'} · {c.flagOrgCreate ? 'HĐ Đi' : 'HĐ Đến'}</span></div>
                    <div className="dl-item"><span className="k">Cờ Thứ tự / OTP / AccessKey</span><span className="v">{c.flagCheckOrderSign ? 'Tuần tự' : 'Tự do'} · OTP: {c.flagCheckOTP ? 'Có' : 'Không'} · AK: {c.flagSysGenAccessKey ? 'Có' : 'Không'}</span></div>
                    <div className="dl-item"><span className="k">Bên tạo ký trước / Có ô ký</span><span className="v">{c.flagCreatePartnerSignFirst ? 'Bắt buộc' : 'Không'} · Ô ký: {c.flagElement ? 'Có' : 'Không'}</span></div>
                    <div className="dl-item"><span className="k">Chức vụ / SĐT / Email tạo</span><span className="v">{c.positionCreate || '—'} · {c.phoneNoCreate || '—'} · {c.eMailCreate || '—'}</span></div>
                    <div className="dl-item"><span className="k">Giải pháp CKS / Mã lô</span><span className="v mono">{c.solutionCodeSignature || '—'} · {c.batchGuid || '—'}</span></div>
                    <div className="dl-item"><span className="k">Sinh số HĐ (Mode/Fix/Len)</span><span className="v mono">{c.contractNoGenMode || '—'} / {c.typefixCode || '—'} {c.typefixInput || ''} ({c.seqNumberLength ?? '—'})</span></div>
                    <div className="dl-item"><span className="k">Pháp chế thẩm định</span><span className="v">{c.legalReviewedBy || 'Chưa thẩm định'} ({fmtDateTime(c.legalReviewedAt)})</span></div>
                    <div className="dl-item"><span className="k">Lý do kết thúc / Chấm dứt</span><span className="v">{c.contractFinishReasonCode || '—'} {c.finishDescription || c.terminationReason || ''}</span></div>
                    <div className="dl-item"><span className="k">Ghi chú (Note) / Cập nhật</span><span className="v">{c.note || '—'} · {c.luBy || '—'} ({fmtDateTime(c.updatedAt)})</span></div>
                  </div>
                </div>
              )}

              <div className="section-h">
                <span>Danh sách Các bên tham gia &amp; Ký kết ({sortedParties.length})</span>
                {c.flagCheckOrderSign && <span className="pill">Khóa thứ tự ký tuần tự</span>}
              </div>

              <div className="table-wrap" data-no-row-detail="true" style={{ marginBottom: 14 }}>
                <table>
                  <thead>
                    <tr>
                      <th>TT</th>
                      <th>Bên tham gia &amp; Đại diện</th>
                      <th>MST / CCCD</th>
                      <th>Email / SĐT</th>
                      <th>Vai trò</th>
                      <th>Trạng thái</th>
                      <th>Thao tác</th>
                    </tr>
                  </thead>
                  <tbody>
                    {sortedParties.map(p => {
                      const lockedByOrder = Boolean(c.flagCheckOrderSign && !p.hasSigned && nextUnsignedParty && p.id !== nextUnsignedParty.id)
                      const signTok = p.userToken || c.code
                      return (
                        <tr key={p.id}>
                          <td className="center">{p.signOrder || 1}</td>
                          <td>
                            <div><b>{p.name}</b></div>
                            <div className="muted" style={{ fontSize: 11.5 }}>
                              {p.representName ? `ĐD: ${p.representName}${p.representPosition ? ` (${p.representPosition})` : ''}` : (p.partyCode || p.customerCode || '—')}
                            </div>
                          </td>
                          <td className="mono">{p.taxCode || '—'}</td>
                          <td>
                            <div>{p.email || '—'}</div>
                            <div className="muted" style={{ fontSize: 11 }}>{p.phone || ''}</div>
                          </td>
                          <td><span className="pill">{p.role}</span></td>
                          <td>
                            {p.hasSigned ? <StatusBadge value="SIGNED" /> : <StatusBadge value="PENDING" />}
                            {p.signedAt && <div className="muted" style={{ fontSize: 11 }}>{fmtDateTime(p.signedAt)}</div>}
                          </td>
                          <td>
                            {!p.hasSigned && !isCompleted && c.status !== 4 ? (
                              lockedByOrder ? (
                                <span className="lock-pill" title={`Cần bên #${nextUnsignedParty?.signOrder || 1} (${nextUnsignedParty?.name}) ký trước`}>
                                  Chờ lượt #{nextUnsignedParty?.signOrder || 1}
                                </span>
                              ) : (
                                <div className="row" style={{ gap: 4 }}>
                                  <button
                                    type="button"
                                    className="btn success xs"
                                    onClick={() => {
                                      setSignPartyId(String(p.id))
                                      setTypedName(p.representName || p.userNameSign || p.name || '')
                                      switchTab('esign')
                                    }}
                                  >
                                    Ký ngay
                                  </button>
                                  {c.status !== 0 && (
                                    <>
                                      <button type="button" className="btn xs" onClick={() => act(() => api.signCks(c.id, p.id))}>CKS</button>
                                      <button type="button" className="btn ghost xs" onClick={() => reqOtp(p.id)}>OTP</button>
                                    </>
                                  )}
                                  <Link className="btn ghost xs" to={`/esign-portal?token=${encodeURIComponent(signTok)}`}>Cổng Ký</Link>
                                </div>
                              )
                            ) : (
                              <span className="muted">{p.hasSigned ? 'Hoàn tất' : '—'}</span>
                            )}
                          </td>
                        </tr>
                      )
                    })}
                    {sortedParties.length === 0 && <tr><td colSpan={7} className="center muted">Chưa có bên tham gia.</td></tr>}
                  </tbody>
                </table>
              </div>

              {otpFor && (
                <div className="card" style={{ background: '#eff6ff', borderColor: '#bfdbfe', marginBottom: 14 }}>
                  <div className="row" style={{ alignItems: 'flex-end' }}>
                    <div style={{ flex: 1 }}>
                      <label>Nhập mã OTP xác nhận ký cho bên #{otpFor}</label>
                      <input value={otpCode} onChange={e => setOtpCode(e.target.value)} placeholder="Nhập mã OTP 6 chữ số..." />
                    </div>
                    <button
                      type="button"
                      className="btn sm"
                      onClick={() => act(async () => {
                        const r = await api.signOtp(c.id, otpFor, otpCode)
                        setOtpFor(null)
                        return r
                      })}
                    >
                      Xác nhận Ký OTP
                    </button>
                    <button type="button" className="btn gray sm" onClick={() => setOtpFor(null)}>Đóng</button>
                  </div>
                </div>
              )}

              {c.signatures?.length > 0 && (
                <>
                  <div className="section-h">Chứng thực Chữ ký điện tử đã niêm phong ({c.signatures.length})</div>
                  <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(260px, 1fr))', gap: 12 }}>
                    {c.signatures.map((s, i) => (
                      <ElectronicSignatureStampPreview
                        key={s.id || i}
                        signerName={s.signerName}
                        position={s.signMode ? `Chế độ ${s.signMode}` : 'Đại diện ký'}
                        modeLabel={`${s.method} (${s.signType || 'X.509 RSA-SHA256'})`}
                        imageUrl={s.signatureImageBase64}
                        signedAt={s.signedAt}
                        serial={s.serialNumberCA || s.certSubject}
                        hash={s.sha256Hash}
                      />
                    ))}
                  </div>
                </>
              )}
            </div>

            {/* Right Split Pane: Live Legal Document & A4 Coordinate Preview */}
            <div className="mc-contract-sticky">
              <div className="legal-print-sheet" style={{ padding: '20px 22px' }}>
                <div className="row" style={{ justifyContent: 'space-between', marginBottom: 10 }}>
                  <span className="pill">Bản xem trước Pháp lý A4</span>
                  <button type="button" className="btn ghost xs" onClick={() => openA4Pdf()}>
                    <Icon name="printer" size={13} />
                    <span>Mở PDF A4 đầy đủ</span>
                  </button>
                </div>
                <div className="legal-print-header" style={{ paddingBottom: 10, marginBottom: 12 }}>
                  <div style={{ fontSize: 10.5, fontWeight: 700, textTransform: 'uppercase', letterSpacing: '0.05em', color: '#475569' }}>
                    CỘNG HÒA XÃ HỘI CHỦ NGHĨA VIỆT NAM · Độc lập - Tự do - Hạnh phúc
                  </div>
                  <h2 style={{ margin: '8px 0 4px', fontSize: 16, color: 'var(--brand)' }}>{c.title}</h2>
                  <div className="mono" style={{ fontSize: 11.5, color: '#475569' }}>
                    Số: {c.contractNo || c.code} · {fmtDate(c.contractDate || c.createdAt)} · {fmtMoney(c.value, c.currencyCode)}
                  </div>
                </div>
                <div style={{ whiteSpace: 'pre-wrap', fontSize: 12.5, maxHeight: 280, overflowY: 'auto', marginBottom: 14, color: '#1e293b' }}>
                  {c.body || 'Nội dung hợp đồng theo mẫu chuẩn đã phê duyệt.'}
                </div>

                {(c.elements || []).length > 0 && (
                  <div style={{ marginBottom: 14 }}>
                    <div style={{ fontWeight: 700, fontSize: 12, color: '#334155', marginBottom: 6 }}>
                      Sơ đồ Ô ký PDF ({c.elements.length} vị trí)
                    </div>
                    <div style={{ display: 'flex', gap: 10, flexWrap: 'wrap' }}>
                      {Array.from(new Set(c.elements.map(e => e.pageIdx || 1))).sort((a, b) => a - b).slice(0, 2).map(pageNo => {
                        const pageEls = c.elements.filter(e => (e.pageIdx || 1) === pageNo)
                        return (
                          <div key={pageNo} style={{ border: '1px solid var(--border-strong)', borderRadius: 6, padding: 6, background: '#f8fafc' }}>
                            <div className="muted" style={{ fontSize: 10.5, fontWeight: 700, marginBottom: 4 }}>Trang #{pageNo}</div>
                            <div style={{ position: 'relative', width: 210, height: 296, background: '#fff', border: '1px solid #cbd5e1', borderRadius: 4, overflow: 'hidden' }}>
                              <div style={{ padding: 8, fontSize: 7.5, color: '#94a3b8', lineHeight: 1.4 }}>
                                <div style={{ fontWeight: 700, color: '#64748b' }}>{c.title}</div>
                                <div>{(c.body || '').slice(0, 110)}</div>
                              </div>
                              {pageEls.map((el, idx) => {
                                const pw = el.pageWidth || 595
                                const ph = el.pageHeight || 842
                                const leftPct = Math.min(78, Math.max(2, ((el.elementX ?? 60) / pw) * 100))
                                const topPct = Math.min(82, Math.max(8, ((el.elementY ?? (580 + idx * 40)) / ph) * 100))
                                const wPct = Math.min(48, Math.max(26, ((el.elementWidth || 160) / pw) * 100))
                                const hPct = Math.min(19, Math.max(12, ((el.elementHeight || 60) / ph) * 100))
                                const signed = el.elementSignStatus === 'CONFIRMED'
                                return (
                                  <div
                                    key={el.id || idx}
                                    style={{
                                      position: 'absolute',
                                      left: `${leftPct}%`,
                                      top: `${topPct}%`,
                                      width: `${wPct}%`,
                                      height: `${hPct}%`,
                                      border: `1.5px ${signed ? 'solid #059669' : 'dashed #0284c7'}`,
                                      background: signed ? 'rgba(16, 185, 129, 0.14)' : 'rgba(2, 132, 199, 0.08)',
                                      borderRadius: 3,
                                      padding: '2px 3px',
                                      fontSize: 7.5,
                                      overflow: 'hidden',
                                    }}
                                  >
                                    <div style={{ fontWeight: 700, color: signed ? '#065f46' : '#0369a1', whiteSpace: 'nowrap', overflow: 'hidden', textOverflow: 'ellipsis' }}>
                                      {el.elementName || el.elementCode || 'Ô ký'}
                                    </div>
                                    <div style={{ fontSize: 7, color: '#475569' }}>{el.partyCode || 'Bên ký'}</div>
                                  </div>
                                )
                              })}
                            </div>
                          </div>
                        )
                      })}
                    </div>
                  </div>
                )}

                <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(180px, 1fr))', gap: 10 }}>
                  {sortedParties.map(p => (
                    <div key={p.id} style={{ border: '1px solid var(--border)', borderRadius: 8, padding: 10, background: p.hasSigned ? '#f0fdf4' : '#f8fafc', textAlign: 'center' }}>
                      <div style={{ fontWeight: 700, fontSize: 11.5 }}>{p.role?.toUpperCase()}</div>
                      <div style={{ fontSize: 12, fontWeight: 600, marginBottom: 4 }}>{p.name}</div>
                      {p.hasSigned ? (
                        <span className="badge success">✓ Đã ký ({fmtDate(p.signedAt)})</span>
                      ) : (
                        <span className="badge warning">Chờ ký xác nhận</span>
                      )}
                    </div>
                  ))}
                </div>
              </div>
            </div>
          </div>
        )}

        {/* ══════════════════════════════════════════════════════════════════
            TAB 2: KÝ SỐ (E-SIGN / CANVAS), Ô KÝ PDF & TỆP ĐÍNH KÈM (ZERO MODAL)
           ══════════════════════════════════════════════════════════════════ */}
        {tab === 'esign' && (
          <div>
            <div className="section-h" style={{ marginTop: 0 }}>
              <span>Ký Điện Tử trực tiếp (Vẽ tay Canvas · Gõ tên · CKS X.509 RSA-SHA256)</span>
              <button type="button" className="btn ghost xs" onClick={() => openA4Pdf()}>
                <Icon name="printer" size={13} />
                <span>Xem PDF đã đóng dấu</span>
              </button>
            </div>

            <div className="mc-contract-split" style={{ marginBottom: 20 }}>
              <div>
                <div className="form-grid" style={{ marginBottom: 12 }}>
                  <div>
                    <label>Bên thực hiện ký *</label>
                    <select
                      value={signPartyId}
                      onChange={e => {
                        const pid = e.target.value
                        setSignPartyId(pid)
                        const p = sortedParties.find(x => String(x.id) === pid)
                        if (p) setTypedName(p.representName || p.userNameSign || p.name || '')
                      }}
                    >
                      {sortedParties.map(p => (
                        <option key={p.id} value={p.id}>
                          #{p.signOrder || 1} {p.role}: {p.name} {p.hasSigned ? '(Đã ký)' : '(Chờ ký)'}
                        </option>
                      ))}
                    </select>
                  </div>
                  <div>
                    <label>Lý do ký xác nhận</label>
                    <input value={signReason} onChange={e => setSignReason(e.target.value)} />
                  </div>
                </div>

                <div className="tabs" style={{ marginBottom: 12 }}>
                  <button type="button" className={`tab-btn ${signMode === 'DRAW' ? 'active' : ''}`} onClick={() => setSignMode('DRAW')}>
                    1. Vẽ chữ ký tay (Canvas)
                  </button>
                  <button type="button" className={`tab-btn ${signMode === 'TYPE' ? 'active' : ''}`} onClick={() => setSignMode('TYPE')}>
                    2. Gõ tên tạo chữ ký
                  </button>
                  <button type="button" className={`tab-btn ${signMode === 'CKS' ? 'active' : ''}`} onClick={() => setSignMode('CKS')}>
                    3. Ký số CKS (HSM / USB / Remote)
                  </button>
                </div>

                {signMode === 'DRAW' && (
                  <div className="card" style={{ background: '#f8fafc', marginBottom: 12 }}>
                    <div className="row" style={{ justifyContent: 'space-between', marginBottom: 8 }}>
                      <span style={{ fontWeight: 700, fontSize: 13 }}>Vẽ chữ ký tay trực tiếp bằng chuột hoặc cảm ứng</span>
                      <div className="row" style={{ gap: 6 }}>
                        <button type="button" className={`btn xs ${penColor === '#1d4ed8' ? '' : 'gray'}`} onClick={() => setPenColor('#1d4ed8')}>Mực xanh</button>
                        <button type="button" className={`btn xs ${penColor === '#0f172a' ? '' : 'gray'}`} onClick={() => setPenColor('#0f172a')}>Mực đen</button>
                        <button type="button" className="btn ghost xs" onClick={resetCanvas}>Xóa vẽ lại</button>
                      </div>
                    </div>
                    <div style={{ border: '1.5px dashed #64748b', borderRadius: 8, background: '#fff', overflow: 'hidden', touchAction: 'none' }}>
                      <canvas
                        ref={canvasRef}
                        width={520}
                        height={170}
                        style={{ width: '100%', height: 170, display: 'block', cursor: 'crosshair' }}
                        onMouseDown={onPointerDown}
                        onMouseMove={onPointerMove}
                        onMouseUp={onPointerUp}
                        onMouseLeave={onPointerUp}
                        onTouchStart={onPointerDown}
                        onTouchMove={onPointerMove}
                        onTouchEnd={onPointerUp}
                      />
                    </div>
                    <div className="muted" style={{ fontSize: 11.5, marginTop: 6 }}>
                      Ảnh chữ ký PNG được đóng dấu trực tiếp lên tệp PDF A4 kèm niêm phong mật mã X.509 RSA-SHA256.
                    </div>
                  </div>
                )}

                {signMode === 'TYPE' && (
                  <div className="card" style={{ background: '#f8fafc', marginBottom: 12 }}>
                    <div style={{ marginBottom: 10 }}>
                      <label>Họ và tên người đại diện ký *</label>
                      <input value={typedName} onChange={e => setTypedName(e.target.value)} placeholder="VD: Nguyễn Hoàng Minh" />
                    </div>
                    <div style={{ marginBottom: 10 }}>
                      <label>Kiểu nét bút viết tay</label>
                      <div className="row" style={{ gap: 6 }}>
                        {HANDWRITING_STYLES.map(st => (
                          <button
                            key={st.id}
                            type="button"
                            className={`btn xs ${typedStyleId === st.id ? '' : 'gray'}`}
                            onClick={() => setTypedStyleId(st.id)}
                          >
                            {st.label}
                          </button>
                        ))}
                      </div>
                    </div>
                    {typedPreview && (
                      <div style={{ border: '1px solid #cbd5e1', borderRadius: 8, background: '#fff', padding: 8, textAlign: 'center' }}>
                        <img src={typedPreview} alt="Xem trước chữ ký viết tay" style={{ maxHeight: 110, maxWidth: '100%' }} />
                      </div>
                    )}
                  </div>
                )}

                {signMode === 'CKS' && (
                  <div className="card" style={{ background: '#f0fdf4', borderColor: '#86efac', marginBottom: 12 }}>
                    <div style={{ fontWeight: 700, color: '#065f46', marginBottom: 8 }}>
                      Ký số Chuyên dùng X.509 RSA-2048 / SHA-256 (USB Token · Server HSM · Remote CA)
                    </div>
                    <div className="form-grid" style={{ marginBottom: 6 }}>
                      <div>
                        <label>Thiết bị / Giải pháp ký số</label>
                        <select value={cksSignType} onChange={e => setCksSignType(e.target.value)}>
                          <option value="USBTOKEN">USB Token (PKCS#11 CA)</option>
                          <option value="SERVER">Server HSM (Chứng thư X.509 Máy chủ)</option>
                          <option value="REMOTE">Remote Signing (VNPT SmartCA / Viettel MySign)</option>
                        </select>
                      </div>
                      <div>
                        <label>Số Serial CA (để trống dùng chứng thư máy chủ)</label>
                        <input value={serialNumberCA} onChange={e => setSerialNumberCA(e.target.value)} placeholder="Tự nạp chứng thư X.509 RSA-SHA256..." />
                      </div>
                    </div>
                    <div className="muted" style={{ fontSize: 12 }}>
                      Sử dụng khóa RSA-2048 bền vững của SignatureService chuẩn XML-DSig RSA-SHA256 và nhúng dấu xác thực vào PDF.
                    </div>
                  </div>
                )}

                {c.flagCheckOTP && (
                  <div className="row" style={{ marginBottom: 12, alignItems: 'flex-end' }}>
                    <div style={{ flex: 1 }}>
                      <label>Mã OTP xác thực ký *</label>
                      <input value={signOtpCode} onChange={e => setSignOtpCode(e.target.value)} placeholder="Nhập mã OTP đã nhận..." />
                    </div>
                    {selectedSignParty && (
                      <button type="button" className="btn ghost sm" onClick={() => reqOtp(selectedSignParty.id)}>
                        Gửi mã OTP tới {selectedSignParty.name}
                      </button>
                    )}
                  </div>
                )}

                <div className="row" style={{ gap: 8 }}>
                  <button
                    type="button"
                    className="btn success"
                    disabled={signBusy || !selectedSignParty || selectedSignParty.hasSigned || c.status === 4}
                    onClick={handleConfirmInlineSign}
                  >
                    <Icon name="signature" size={15} />
                    <span>{signBusy ? 'Đang niêm phong chữ ký...' : 'Xác nhận Ký điện tử (Niêm phong PDF)'}</span>
                  </button>
                  {selectedSignParty && !selectedSignParty.hasSigned && c.status !== 0 && c.status !== 4 && (
                    <button type="button" className="btn ghost sm" onClick={() => act(() => api.signCks(c.id, selectedSignParty.id))}>
                      Ký nhanh CKS Server
                    </button>
                  )}
                </div>
              </div>

              <div>
                <div style={{ fontWeight: 700, fontSize: 12.5, marginBottom: 8, color: '#334155' }}>
                  Xem trước Dấu Chữ Ký Điện Tử trên PDF A4
                </div>
                <ElectronicSignatureStampPreview
                  signerName={activeSignerDisplay}
                  position={selectedSignParty?.representPosition || selectedSignParty?.signPosition || 'Đại diện hợp pháp'}
                  companyName={selectedSignParty?.customerName || selectedSignParty?.name}
                  modeLabel={signMode === 'CKS' ? `${cksSignType} · X.509 RSA-SHA256` : signMode === 'DRAW' ? 'Chữ ký tay + X.509 RSA-SHA256' : 'Chữ ký gõ tên + X.509 RSA-SHA256'}
                  imageUrl={activeImagePreview}
                  serial={serialNumberCA || 'X509-RSA2048-SERVER-CA'}
                  hash="sha256-sealed-on-confirm"
                />
              </div>
            </div>

            {/* Ô ký PDF (ContractElement) */}
            <div className="section-h">
              <span>Ô ký &amp; Tham số tọa độ trên PDF ({c.elements?.length || 0})</span>
            </div>
            <div className="filter-bar">
              <div className="f-item">
                <label>Tên ô ký / tham số</label>
                <input value={newEl.elementName} onChange={e => setNewEl(p => ({ ...p, elementName: e.target.value }))} />
              </div>
              <div className="f-item">
                <label>Loại ô</label>
                <select value={newEl.elementType} onChange={e => setNewEl(p => ({ ...p, elementType: e.target.value }))}>
                  <option value="DIGITAL">DIGITAL (Chữ ký số)</option>
                  <option value="ELECTRONIC">ELECTRONIC (Chữ ký điện tử)</option>
                  <option value="PARAM">PARAM (Tham số điền tự động)</option>
                </select>
              </div>
              <div className="f-item">
                <label>Mã bên</label>
                <input value={newEl.partyCode} onChange={e => setNewEl(p => ({ ...p, partyCode: e.target.value }))} placeholder="PARTY_A / PARTY_B" />
              </div>
              <div className="f-item" style={{ maxWidth: 90 }}>
                <label>Trang</label>
                <input type="number" min={1} value={newEl.pageIdx} onChange={e => setNewEl(p => ({ ...p, pageIdx: Number(e.target.value) || 1 }))} />
              </div>
              <div className="f-item" style={{ maxWidth: 90 }}>
                <label>X (pt)</label>
                <input type="number" value={newEl.elementX} onChange={e => setNewEl(p => ({ ...p, elementX: Number(e.target.value) || 0 }))} />
              </div>
              <div className="f-item" style={{ maxWidth: 90 }}>
                <label>Y (pt)</label>
                <input type="number" value={newEl.elementY} onChange={e => setNewEl(p => ({ ...p, elementY: Number(e.target.value) || 0 }))} />
              </div>
              <button
                type="button"
                className="btn sm"
                onClick={() => act(() => api.saveContractElements(c.id, {
                  replaceAll: false,
                  elements: [{
                    elementName: newEl.elementName,
                    elementType: newEl.elementType,
                    partyCode: newEl.partyCode,
                    pageIdx: newEl.pageIdx,
                    elementX: newEl.elementX,
                    elementY: newEl.elementY,
                    elementWidth: 160,
                    elementHeight: 60,
                  }],
                }), 'Đã thêm ô ký PDF!')}
              >
                + Thêm ô ký
              </button>
              <button
                type="button"
                className="btn ghost sm"
                disabled={fieldSyncBusy}
                onClick={async () => {
                  setFieldSyncBusy(true)
                  try {
                    const res = await api.getEnvelopeFields(c.id)
                    const currentFields = res?.documentSignatureFields || []
                    const syncRes = await api.saveEnvelopeFields(c.id, {
                      fields: currentFields.map(f => ({
                        fieldKey: f.fieldKey,
                        recipientId: f.recipientId,
                        fieldType: f.fieldType,
                        pageNo: f.pageNo,
                        xRatio: f.xRatio,
                        yRatio: f.yRatio,
                        widthRatio: f.widthRatio,
                        heightRatio: f.heightRatio,
                        required: f.required,
                        signerRole: f.signerRole,
                        signerName: f.signerName,
                        label: f.label,
                      })),
                      syncToMiniSign: true,
                      note: `Đồng bộ ${currentFields.length} DocumentSignatureField sang MiniSign`,
                    })
                    setDocSigFields(syncRes?.documentSignatureFields || currentFields)
                    flash(true, `Đã đồng bộ ${(syncRes?.documentSignatureFields || currentFields).length} tọa độ chuẩn hóa (MiniSign: ${syncRes?.miniSignSyncStatus || 'ready'}).`)
                  } catch (ex) {
                    flash(false, ex.message)
                  } finally {
                    setFieldSyncBusy(false)
                  }
                }}
              >
                {fieldSyncBusy ? 'Đang đồng bộ...' : 'Đồng bộ Tọa độ MiniSign'}
              </button>
              <button
                type="button"
                className="btn success sm"
                disabled={applyPdfBusy}
                onClick={async () => {
                  setApplyPdfBusy(true)
                  try {
                    const activeImg = signMode === 'DRAW' ? drawnPreview : signMode === 'TYPE' ? typedPreview : null
                    const res = await api.applySignedFields(c.id, {
                      recipientId: signPartyId ? Number(signPartyId) : null,
                      signatureImageBase64: activeImg || null,
                      certSerial: serialNumberCA || null,
                      signingReason: signReason,
                    })
                    setDocSigFields(res?.documentSignatureFields || [])
                    flash(true, `Đã ghép ${res?.appliedFieldCount ?? 0} ô chữ ký lên PDF (${res?.pdfSizeBytes ?? 0} bytes).`)
                    openA4Pdf(api.signedFieldsPdfUrl(c.id), `PDF Đã Ghép Tọa độ — ${c.displayNo}`, `HopDong-${c.code}-signed.pdf`)
                    await loadDetail(c.id)
                  } catch (ex) {
                    flash(false, ex.message)
                  } finally {
                    setApplyPdfBusy(false)
                  }
                }}
              >
                {applyPdfBusy ? 'Đang ghép PDF...' : 'Ghép chữ ký lên PDF'}
              </button>
            </div>

            {docSigFields.length > 0 && (
              <div className="card" style={{ background: '#f8fafc', padding: 10, marginBottom: 12 }}>
                <div style={{ fontSize: 12, fontWeight: 700, marginBottom: 6, color: '#0f766e' }}>
                  Tọa độ DocumentSignatureField chuẩn hóa (0..1) — đồng bộ MiniSign ({docSigFields.length} ô)
                </div>
                <div style={{ display: 'flex', flexWrap: 'wrap', gap: 6 }}>
                  {docSigFields.map(f => (
                    <span key={f.fieldKey} className="pill mono" style={{ fontSize: 11 }}>
                      T{f.pageNo} · {f.fieldType} · ({f.xRatio}, {f.yRatio}) [{f.widthRatio}×{f.heightRatio}]
                    </span>
                  ))}
                </div>
              </div>
            )}

            <PdfFieldPlacer
              contractId={c.id}
              parties={sortedParties}
              fields={docSigFields}
              onFieldsUpdated={(list) => { setDocSigFields(list); loadDetail(c.id) }}
              onFlash={flash}
            />

            <div className="table-wrap" data-no-row-detail="true" style={{ marginBottom: 18 }}>
              <table>
                <thead>
                  <tr><th>Mã ô</th><th>Tên ô ký</th><th>Loại</th><th>Bên</th><th>Trang</th><th>Tọa độ (X, Y)</th><th>Trạng thái</th><th>Thời điểm ký</th></tr>
                </thead>
                <tbody>
                  {(c.elements || []).map(el => (
                    <tr key={el.id}>
                      <td className="mono">{el.elementId}</td>
                      <td><b>{el.elementName || el.elementCode}</b></td>
                      <td><span className="pill">{el.elementType}</span></td>
                      <td className="mono">{el.partyCode || '—'}</td>
                      <td className="center">{el.pageIdx}</td>
                      <td className="mono">({Math.round(el.elementX ?? 0)}, {Math.round(el.elementY ?? 0)})</td>
                      <td><StatusBadge value={el.elementSignStatus === 'CONFIRMED' ? 'SIGNED' : 'PENDING'} /></td>
                      <td>{fmtDateTime(el.timeOfSigning)}</td>
                    </tr>
                  ))}
                  {(!c.elements || c.elements.length === 0) && <tr><td colSpan={8} className="center muted">Chưa có ô ký PDF nào được cấu hình.</td></tr>}
                </tbody>
              </table>
            </div>

            {/* Tệp đính kèm (ContractFile) + Inline Vault Browser */}
            <div className="section-h">
              <span>Tệp đính kèm Hợp đồng ({c.files?.length || 0})</span>
              <button
                type="button"
                className="btn ghost xs"
                onClick={() => {
                  const next = !vaultOpen
                  setVaultOpen(next)
                  if (next) loadVaultDocs('')
                }}
              >
                {vaultOpen ? 'Ẩn Kho tài liệu số' : 'Tra cứu Kho tài liệu số (Inline)'}
              </button>
            </div>

            <div className="table-wrap" data-no-row-detail="true" style={{ marginBottom: vaultOpen ? 14 : 0 }}>
              <table>
                <thead>
                  <tr><th>TT</th><th>Tên tệp</th><th>Đường dẫn / URL</th><th>Mô tả</th><th>Phạm vi</th><th>Thao tác</th></tr>
                </thead>
                <tbody>
                  {(c.files || []).map((fl, idx) => (
                    <tr key={fl.id || idx}>
                      <td className="center">{fl.idx || idx + 1}</td>
                      <td><b>{fl.contractFileName}</b></td>
                      <td className="mono">{fl.contractFilePath || '—'}</td>
                      <td>{fl.contractFileDesc || '—'}</td>
                      <td><span className="pill">{fl.flagPublic ? 'Công khai' : 'Nội bộ'}</span></td>
                      <td>
                        {fl.contractFilePath && fl.contractFilePath.toLowerCase().endsWith('.pdf') ? (
                          <button type="button" className="btn ghost xs" onClick={() => openA4Pdf(fl.contractFilePath, fl.contractFileName, fl.contractFileName)}>Xem PDF</button>
                        ) : (
                          <span className="muted">—</span>
                        )}
                      </td>
                    </tr>
                  ))}
                  {(!c.files || c.files.length === 0) && <tr><td colSpan={6} className="center muted">Chưa có tệp tham chiếu đính kèm.</td></tr>}
                </tbody>
              </table>
            </div>

            {vaultOpen && (
              <div className="card" style={{ background: '#f8fafc', marginBottom: 0 }}>
                <div className="row" style={{ justifyContent: 'space-between', marginBottom: 10 }}>
                  <b>Kho lưu trữ tài liệu số (Tra cứu trực tiếp — không popup lồng)</b>
                  <div className="row" style={{ gap: 6 }}>
                    <input
                      style={{ width: 220 }}
                      value={vaultQ}
                      onChange={e => setVaultQ(e.target.value)}
                      onKeyDown={e => e.key === 'Enter' && loadVaultDocs(vaultQ)}
                      placeholder="Lọc tên tệp trong kho..."
                    />
                    <button type="button" className="btn sm" onClick={() => loadVaultDocs(vaultQ)}>Lọc</button>
                  </div>
                </div>
                <div className="table-wrap" data-no-row-detail="true">
                  <table>
                    <thead><tr><th>Mã</th><th>Thư mục</th><th>Tên tệp</th><th>URL</th><th>Mô tả</th></tr></thead>
                    <tbody>
                      {vaultDocs.map(d => (
                        <tr key={d.id}>
                          <td className="mono">{d.assetCode}</td>
                          <td><span className="pill">{d.folderPath}</span></td>
                          <td><b>{d.fileName}</b></td>
                          <td className="mono">{d.fileUrl || '—'}</td>
                          <td className="muted">{d.description || '—'}</td>
                        </tr>
                      ))}
                      {vaultDocs.length === 0 && <tr><td colSpan={5} className="center muted">Kho tài liệu chưa có bản ghi phù hợp.</td></tr>}
                    </tbody>
                  </table>
                </div>
              </div>
            )}
          </div>
        )}

        {/* ══════════════════════════════════════════════════════════════════
            TAB 3: PHÊ DUYỆT / LEGAL REVIEW & CHECKERS (INLINE)
           ══════════════════════════════════════════════════════════════════ */}
        {tab === 'review' && (
          <div>
            <SigningOrderStepper
              contractId={c.id}
              parties={sortedParties}
              signingMode={c.signingMode || (c.flagCheckOrderSign ? 'SEQUENTIAL' : 'PARALLEL')}
              onSaved={() => loadDetail(c.id)}
              onFlash={flash}
            />

            <div className="section-h" style={{ marginTop: 0 }}>
              <span>Điều phối Thẩm định Pháp chế (Legal Review) &amp; Chế độ Ký</span>
              <div className="row" style={{ gap: 6 }}>
                <StatusBadge value={effectiveStage} />
                <StatusBadge value={c.signingMode || (c.flagCheckOrderSign ? 'SEQUENTIAL' : 'PARALLEL')} />
              </div>
            </div>

            <div className="card" style={{ background: '#f8fafc', marginBottom: 16 }}>
              <div className="dl" style={{ marginBottom: 12 }}>
                <div className="dl-item"><span className="k">Bước hiện tại</span><span className="v"><StatusBadge value={effectiveStage} /></span></div>
                <div className="dl-item"><span className="k">Người thẩm định Pháp chế</span><span className="v">{c.legalReviewedBy || 'Chưa phê duyệt'}</span></div>
                <div className="dl-item"><span className="k">Thời điểm thẩm định</span><span className="v">{fmtDateTime(c.legalReviewedAt)}</span></div>
                <div className="dl-item"><span className="k">Ghi chú Pháp chế</span><span className="v">{c.legalReviewNote || '—'}</span></div>
              </div>

              <div className="form-grid" style={{ marginBottom: 10 }}>
                <div style={{ gridColumn: '1 / -1' }}>
                  <label>Ý kiến / Ghi chú thẩm định hoặc yêu cầu chỉnh sửa</label>
                  <input
                    value={reviewNote}
                    onChange={e => setReviewNote(e.target.value)}
                    placeholder="VD: Pháp chế đã rà soát điều khoản thanh toán và bảo mật — đồng ý phát hành ký số..."
                  />
                </div>
              </div>

              <div className="row" style={{ gap: 8, flexWrap: 'wrap' }}>
                {effectiveStage === 'Draft' && (
                  <button
                    type="button"
                    className="btn sm"
                    onClick={() => act(() => api.proTransition(c.id, { targetStage: 'LegalReview', signingMode: c.signingMode || 'SEQUENTIAL', note: reviewNote || 'Trình Pháp chế thẩm định' }))}
                  >
                    Trình Pháp chế (LegalReview)
                  </button>
                )}
                {(effectiveStage === 'Draft' || effectiveStage === 'LegalReview') && (
                  <>
                    <button
                      type="button"
                      className="btn success sm"
                      onClick={() => act(() => api.proTransition(c.id, { targetStage: 'WaitingPartyA', signingMode: 'SEQUENTIAL', note: reviewNote || 'Phê duyệt ký tuần tự' }))}
                    >
                      Phê duyệt · Ký Tuần tự (SEQUENTIAL)
                    </button>
                    <button
                      type="button"
                      className="btn ghost sm"
                      onClick={() => act(() => api.proTransition(c.id, { targetStage: 'WaitingPartyA', signingMode: 'PARALLEL', note: reviewNote || 'Phê duyệt ký song song' }))}
                    >
                      Phê duyệt · Ký Song song (PARALLEL)
                    </button>
                  </>
                )}
                {effectiveStage === 'LegalReview' && (
                  <button
                    type="button"
                    className="btn warning sm"
                    onClick={() => act(() => api.proTransition(c.id, { targetStage: 'Draft', signingMode: c.signingMode || 'SEQUENTIAL', note: reviewNote || 'Từ chối — trả về bản thảo chỉnh sửa' }))}
                  >
                    Từ chối / Trả về Nháp
                  </button>
                )}
                {effectiveStage !== 'Terminated' && effectiveStage !== 'Expired' && effectiveStage !== 'FullyExecuted' && (
                  <div className="row" style={{ marginLeft: 'auto', gap: 6 }}>
                    <input
                      style={{ width: 220 }}
                      value={terminateReason}
                      onChange={e => setTerminateReason(e.target.value)}
                      placeholder="Lý do chấm dứt..."
                    />
                    <button
                      type="button"
                      className="btn danger sm"
                      onClick={() => act(() => api.proTerminate(c.id, { targetStage: 'Terminated', reason: terminateReason || 'Chấm dứt tại bước kiểm duyệt' }))}
                    >
                      Chấm dứt HĐ
                    </button>
                  </div>
                )}
              </div>
            </div>

            {/* ContractChecker inline CRUD + Approve/Reject */}
            <div className="section-h">
              <span>Danh sách Người kiểm tra / Phê duyệt (ContractChecker · {checkers.length})</span>
            </div>
            <div className="filter-bar">
              <div className="f-item">
                <label>Chọn nhanh từ Nhân sự</label>
                <select
                  value=""
                  onChange={e => {
                    const u = sysUsers.find(x => x.userCode === e.target.value)
                    if (u) setNewChecker(p => ({ ...p, userCode: u.userCode, userName: u.userName || u.userCode, email: u.eMail || '', position: u.position || '' }))
                  }}
                >
                  <option value="">-- Chọn nhân sự hệ thống --</option>
                  {sysUsers.map(u => (
                    <option key={u.id || u.userCode} value={u.userCode}>
                      {u.userCode} — {u.userName} ({u.position || 'Nhân sự'})
                    </option>
                  ))}
                </select>
              </div>
              <div className="f-item">
                <label>Mã User *</label>
                <input value={newChecker.userCode} onChange={e => setNewChecker(p => ({ ...p, userCode: e.target.value }))} placeholder="VD: phapche01" />
              </div>
              <div className="f-item">
                <label>Họ tên *</label>
                <input value={newChecker.userName} onChange={e => setNewChecker(p => ({ ...p, userName: e.target.value }))} placeholder="Nguyễn Văn A" />
              </div>
              <div className="f-item">
                <label>Email</label>
                <input value={newChecker.email} onChange={e => setNewChecker(p => ({ ...p, email: e.target.value }))} placeholder="email@company.vn" />
              </div>
              <div className="f-item">
                <label>Vai trò</label>
                <select value={newChecker.role} onChange={e => setNewChecker(p => ({ ...p, role: e.target.value }))}>
                  <option value="checker">Kiểm tra (Checker)</option>
                  <option value="confirmer">Phê duyệt (Confirmer)</option>
                </select>
              </div>
              <button
                type="button"
                className="btn sm"
                onClick={() => act(async () => {
                  const r = await api.saveChecker(c.id, newChecker)
                  setNewChecker({ userCode: '', userName: '', email: '', position: '', role: 'checker' })
                  return r
                }, 'Đã thêm người kiểm tra / phê duyệt!')}
              >
                + Thêm Checker
              </button>
            </div>

            <div className="table-wrap" data-no-row-detail="true" style={{ marginBottom: 16 }}>
              <table>
                <thead>
                  <tr><th>TT</th><th>Mã User</th><th>Họ tên &amp; Chức vụ</th><th>Email</th><th>Vai trò</th><th>Kết quả duyệt</th><th>Thời điểm</th><th>Thao tác</th></tr>
                </thead>
                <tbody>
                  {checkers.map(ck => (
                    <tr key={ck.id}>
                      <td className="center">{ck.idx || 1}</td>
                      <td className="mono">{ck.userCode}</td>
                      <td>
                        <b>{ck.userName}</b>
                        {ck.position && <div className="muted" style={{ fontSize: 11 }}>{ck.position}</div>}
                      </td>
                      <td>{ck.email || '—'}</td>
                      <td><span className="pill">{ck.flagChecker ? 'Checker' : 'Confirmer'}</span></td>
                      <td>{ck.flagCheck ? <StatusBadge value="APPROVED" /> : <StatusBadge value="PENDING" />}</td>
                      <td>{fmtDateTime(ck.approvedDTimeUTC || ck.checkDTimeUTC)}</td>
                      <td>
                        <div className="row" style={{ gap: 4 }}>
                          {!ck.flagCheck && (
                            <button
                              type="button"
                              className="btn success xs"
                              onClick={() => act(() => api.acceptChecker(c.id, ck.id, reviewNote || 'Đã kiểm duyệt đạt yêu cầu'), `Đã duyệt bước của ${ck.userName}!`)}
                            >
                              Duyệt
                            </button>
                          )}
                          <button
                            type="button"
                            className="btn danger xs"
                            onClick={() => act(() => api.deleteChecker(c.id, ck.id), 'Đã gỡ người kiểm tra khỏi luồng duyệt.')}
                          >
                            Từ chối / Xóa
                          </button>
                        </div>
                      </td>
                    </tr>
                  ))}
                  {checkers.length === 0 && <tr><td colSpan={8} className="center muted">Chưa phân công người kiểm tra / phê duyệt.</td></tr>}
                </tbody>
              </table>
            </div>

            {userAccesses.length > 0 && (
              <>
                <div className="section-h">Phân quyền truy cập Hợp đồng ({userAccesses.length})</div>
                <div className="table-wrap" data-no-row-detail="true">
                  <table>
                    <thead><tr><th>Mã User</th><th>Họ tên</th><th>Email</th><th>Ngày phân quyền</th></tr></thead>
                    <tbody>
                      {userAccesses.map(u => (
                        <tr key={u.id}>
                          <td className="mono">{u.userCode}</td>
                          <td><b>{u.userName}</b></td>
                          <td>{u.eMail || '—'}</td>
                          <td>{fmtDateTime(u.createdAt)}</td>
                        </tr>
                      ))}
                    </tbody>
                  </table>
                </div>
              </>
            )}
          </div>
        )}

        {/* ══════════════════════════════════════════════════════════════════
            TAB 4: PHỤ LỤC & GIA HẠN (ANNEXES & RENEWALS — INLINE)
           ══════════════════════════════════════════════════════════════════ */}
        {tab === 'annexes' && (
          <div>
            {createdChild && (
              <div className="flash ok" style={{ marginBottom: 14 }}>
                <span>{createdChild.msg}</span>
                <Link to={`/contracts/${createdChild.id}`} className="btn success xs">Mở hồ sơ {createdChild.code} →</Link>
              </div>
            )}

            <div className="section-h" style={{ marginTop: 0 }}>
              <span>Danh sách Phụ lục sửa đổi &amp; Hợp đồng Gia hạn liên kết ({linkedAnnexes.length})</span>
            </div>

            <div className="table-wrap" data-no-row-detail="true" style={{ marginBottom: 18 }}>
              <table>
                <thead>
                  <tr><th>Mã HĐ</th><th>Số HĐ</th><th>Tiêu đề</th><th>Phân loại</th><th>Quy trình</th><th className="right">Giá trị</th><th>Hiệu lực</th><th>Thao tác</th></tr>
                </thead>
                <tbody>
                  {linkedAnnexes.map(ax => (
                    <tr key={ax.id} className="clickable" onDoubleClick={() => nav(`/contracts/${ax.id}`)}>
                      <td className="mono">
                        <Link to={`/contracts/${ax.id}`} className="mc-link-code">{ax.code}</Link>
                      </td>
                      <td className="mono">{ax.contractNo || '—'}</td>
                      <td><b>{ax.title}</b></td>
                      <td>
                        <span className="pill">{ax.amendmentNo > 0 ? `Phụ lục #${ax.amendmentNo}` : 'Gia hạn'}</span>
                      </td>
                      <td><StatusBadge value={ax.workflowStage} /></td>
                      <td className="right tnum">{fmtMoney(ax.value, ax.currencyCode)}</td>
                      <td>{fmtDate(ax.effDateStart)} → {fmtDate(ax.effDateEnd)}</td>
                      <td>
                        <Link to={`/contracts/${ax.id}`} className="btn ghost xs">Mở chi tiết →</Link>
                      </td>
                    </tr>
                  ))}
                  {linkedAnnexes.length === 0 && (
                    <tr><td colSpan={8} className="center muted">Chưa có Phụ lục sửa đổi hoặc Hợp đồng gia hạn liên kết.</td></tr>
                  )}
                </tbody>
              </table>
            </div>

            <div className="mc-two-col">
              {/* Inline Create Annex */}
              <form
                className="card"
                style={{ background: '#f8fafc', marginBottom: 0 }}
                onSubmit={async (e) => {
                  e.preventDefault()
                  const res = await act(() => api.proAmend(c.id, {
                    title: amendForm.title,
                    bodyAppend: amendForm.bodyAppend,
                    newValue: amendForm.newValue !== '' ? Number(amendForm.newValue) : null,
                    newEffDateEnd: amendForm.newEffDateEnd || null,
                    reason: amendForm.reason,
                  }), 'Đã ban hành Phụ lục sửa đổi mới!')
                  if (res?.amendmentId) {
                    setCreatedChild({ id: res.amendmentId, code: res.amendmentCode, msg: res.msg })
                  }
                }}
              >
                <div className="section-h" style={{ marginTop: 0 }}>Lập Phụ lục sửa đổi (Amend Contract)</div>
                <div className="form-grid">
                  <div style={{ gridColumn: '1 / -1' }}>
                    <label>Tiêu đề Phụ lục *</label>
                    <input required value={amendForm.title} onChange={e => setAmendForm(p => ({ ...p, title: e.target.value }))} />
                  </div>
                  <div>
                    <label>Giá trị điều chỉnh ({c.currencyCode || 'VND'})</label>
                    <input type="number" value={amendForm.newValue} onChange={e => setAmendForm(p => ({ ...p, newValue: e.target.value }))} />
                  </div>
                  <div>
                    <label>Ngày hết hiệu lực mới</label>
                    <input type="date" value={amendForm.newEffDateEnd} onChange={e => setAmendForm(p => ({ ...p, newEffDateEnd: e.target.value }))} />
                  </div>
                  <div style={{ gridColumn: '1 / -1' }}>
                    <label>Lý do sửa đổi *</label>
                    <input required value={amendForm.reason} onChange={e => setAmendForm(p => ({ ...p, reason: e.target.value }))} />
                  </div>
                  <div style={{ gridColumn: '1 / -1' }}>
                    <label>Điều khoản bổ sung</label>
                    <textarea rows={3} value={amendForm.bodyAppend} onChange={e => setAmendForm(p => ({ ...p, bodyAppend: e.target.value }))} />
                  </div>
                </div>
                <div className="row" style={{ justifyContent: 'flex-end' }}>
                  <button type="submit" className="btn sm">Ban hành Phụ lục mới</button>
                </div>
              </form>

              {/* Inline Create Renewal */}
              <form
                className="card"
                style={{ background: '#f8fafc', marginBottom: 0 }}
                onSubmit={async (e) => {
                  e.preventDefault()
                  const res = await act(() => api.proRenewContract(c.id, {
                    newEffDateStart: renewForm.start,
                    newEffDateEnd: renewForm.end,
                    newValue: renewForm.newValue !== '' ? Number(renewForm.newValue) : null,
                    note: renewForm.note,
                  }), 'Đã tạo Hợp đồng Gia hạn mới!')
                  if (res?.contractId) {
                    setCreatedChild({ id: res.contractId, code: res.code, msg: res.msg })
                  }
                }}
              >
                <div className="section-h" style={{ marginTop: 0 }}>Gia hạn Hợp đồng (Renewal +12 tháng)</div>
                <div className="form-grid">
                  <div>
                    <label>Hiệu lực từ ngày *</label>
                    <input type="date" required value={renewForm.start} onChange={e => setRenewForm(p => ({ ...p, start: e.target.value }))} />
                  </div>
                  <div>
                    <label>Hiệu lực đến ngày *</label>
                    <input type="date" required value={renewForm.end} onChange={e => setRenewForm(p => ({ ...p, end: e.target.value }))} />
                  </div>
                  <div style={{ gridColumn: '1 / -1' }}>
                    <label>Giá trị tái ký ({c.currencyCode || 'VND'})</label>
                    <input type="number" value={renewForm.newValue} onChange={e => setRenewForm(p => ({ ...p, newValue: e.target.value }))} />
                  </div>
                  <div style={{ gridColumn: '1 / -1' }}>
                    <label>Ghi chú gia hạn</label>
                    <textarea rows={3} value={renewForm.note} onChange={e => setRenewForm(p => ({ ...p, note: e.target.value }))} />
                  </div>
                </div>
                <div className="row" style={{ justifyContent: 'flex-end' }}>
                  <button type="submit" className="btn success sm">Tạo Hợp đồng Gia hạn</button>
                </div>
              </form>
            </div>
          </div>
        )}

        {/* ══════════════════════════════════════════════════════════════════
            TAB 5: LỊCH SỬ GỬI (EMAIL BREVO / SMS / ZALO / OTP — INLINE)
           ══════════════════════════════════════════════════════════════════ */}
        {tab === 'history' && (
          <div>
            {/* Brevo Gateway Status Banner */}
            <div
              className="card"
              style={{
                background: emailCfg?.configured ? '#ecfdf5' : '#fffbeb',
                borderColor: emailCfg?.configured ? '#6ee7b7' : '#fcd34d',
                marginBottom: 14,
              }}
            >
              <div className="row" style={{ justifyContent: 'space-between', flexWrap: 'wrap' }}>
                <div>
                  <div style={{ fontWeight: 700, fontSize: 13.5, color: emailCfg?.configured ? '#065f46' : '#92400e' }}>
                    {emailCfg?.configured
                      ? `✓ Brevo REST API v3 sẵn sàng (${emailCfg.provider} · Nguồn: ${emailCfg.source})`
                      : '⚠ Chưa cấu hình Brevo API v3 (BREVO_API_KEY & BREVO_SENDER_EMAIL)'}
                  </div>
                  <div className="muted" style={{ marginTop: 2 }}>
                    {emailCfg?.note || 'Gửi email mời ký qua Brevo REST API v3 (HTTPS cổng 443) kèm liên kết Cổng ký trực tuyến.'}
                  </div>
                </div>
                <div className="row" style={{ gap: 6 }}>
                  {emailCfg?.hasApiKey && <span className="pill mono" style={{ background: '#fff' }}>Key: {emailCfg.maskedApiKey}</span>}
                  <button type="button" className="btn ghost xs" onClick={() => setShowBrevoCfg(v => !v)}>
                    {showBrevoCfg ? 'Ẩn Cấu hình Brevo' : 'Cấu hình Brevo & Gửi Test'}
                  </button>
                </div>
              </div>
            </div>

            <div className="mc-two-col" style={{ marginBottom: 16 }}>
              {/* Inline Brevo Send Invite */}
              <form
                className="card"
                style={{ background: '#f8fafc', marginBottom: 0 }}
                onSubmit={async (e) => {
                  e.preventDefault()
                  setEmailBusy(true)
                  try {
                    const res = await api.sendContractEmail(c.id, {
                      partyId: emailPartyId ? Number(emailPartyId) : null,
                      overrideEmail: emailOverride.trim() || null,
                      note: emailNote.trim() || null,
                    })
                    flash(true, res.msg || 'Đã gửi email mời ký qua Brevo API v3!')
                    await loadDetail(c.id)
                  } catch (err) {
                    flash(false, err.message)
                  } finally {
                    setEmailBusy(false)
                  }
                }}
              >
                <div className="section-h" style={{ marginTop: 0 }}>Gửi Email mời ký trực tiếp (Brevo API v3)</div>
                <div className="form-grid">
                  <div>
                    <label>Chọn bên ký nhận Email</label>
                    <select
                      value={emailPartyId}
                      onChange={e => {
                        setEmailPartyId(e.target.value)
                        const found = sortedParties.find(p => String(p.id) === e.target.value)
                        if (found?.email) setEmailOverride(found.email)
                      }}
                    >
                      <option value="">— Gửi tới tất cả bên có Email —</option>
                      {sortedParties.map(p => (
                        <option key={p.id} value={p.id}>
                          {p.role}: {p.name} ({p.email || 'Chưa có email'})
                        </option>
                      ))}
                    </select>
                  </div>
                  <div>
                    <label>Email người nhận</label>
                    <input type="email" value={emailOverride} onChange={e => setEmailOverride(e.target.value)} placeholder="doitac@company.vn" />
                  </div>
                  <div style={{ gridColumn: '1 / -1' }}>
                    <label>Lời nhắn mời ký</label>
                    <textarea rows={2} value={emailNote} onChange={e => setEmailNote(e.target.value)} />
                  </div>
                </div>
                <div className="row" style={{ justifyContent: 'flex-end' }}>
                  <button type="submit" className="btn success sm" disabled={emailBusy}>
                    {emailBusy ? 'Đang gửi qua Brevo...' : 'Gửi Email mời ký ngay'}
                  </button>
                </div>
              </form>

              {/* Quick Multi-Channel Resend */}
              <div className="card" style={{ background: '#f8fafc', marginBottom: 0 }}>
                <div className="section-h" style={{ marginTop: 0 }}>Gửi lại Thông báo đa kênh (Email / SMS / Zalo)</div>
                <div className="form-grid" style={{ marginBottom: 10 }}>
                  <div>
                    <label>Kênh gửi lại</label>
                    <select value={resendChannel} onChange={e => setResendChannel(e.target.value)}>
                      <option value="EMAIL">EMAIL</option>
                      <option value="SMS">SMS</option>
                      <option value="ZALO">ZALO OA</option>
                    </select>
                  </div>
                  <div style={{ display: 'flex', alignItems: 'flex-end' }}>
                    <button
                      type="button"
                      className="btn sm"
                      style={{ width: '100%' }}
                      onClick={() => {
                        const targets = sortedParties.filter(p => !p.hasSigned)
                        const list = (targets.length ? targets : sortedParties).map(p => ({
                          partyCode: p.partyCode || `PARTY_${p.id}`,
                          partyName: p.customerName || p.name,
                          userName: p.representName || p.name,
                          userToken: p.userToken || c.code,
                          channelType: resendChannel,
                          bulletinType: 'CONTRACT',
                          infoReceive: resendChannel === 'EMAIL' ? (p.email || '') : resendChannel === 'ZALO' ? (p.zaloUserID || p.phone || '') : (p.phone || ''),
                          remark: `Gửi lại từ hồ sơ ${c.code}`,
                        }))
                        act(() => api.resend(c.id, list), `Đã ghi nhận gửi lại qua kênh ${resendChannel}!`)
                      }}
                    >
                      Gửi lại cho các bên chưa ký ({resendChannel})
                    </button>
                  </div>
                </div>
                <div className="muted" style={{ fontSize: 12 }}>
                  Hỗ trợ phát lại đồng bộ toàn bộ các bên chưa hoàn tất ký và ghi nhận đầy đủ vào nhật ký <code>ContractSendHist</code>.
                </div>
              </div>
            </div>

            {/* Collapsible Inline Brevo Config & Test */}
            {showBrevoCfg && (
              <div className="mc-two-col" style={{ marginBottom: 16 }}>
                <form
                  className="card"
                  style={{ background: '#ffffff', marginBottom: 0 }}
                  onSubmit={async (e) => {
                    e.preventDefault()
                    setBrevoSaveBusy(true)
                    try {
                      const res = await api.saveEmailConfig({
                        provider: 'BREVO',
                        apiKey: brevoForm.apiKey.trim() || undefined,
                        senderEmail: brevoForm.senderEmail.trim(),
                        senderName: brevoForm.senderName.trim(),
                        replyToEmail: brevoForm.replyToEmail.trim() || undefined,
                      })
                      setEmailCfg(res.config)
                      setBrevoForm(p => ({ ...p, apiKey: '' }))
                      flash(true, res.msg || 'Đã lưu cấu hình Brevo Email.')
                    } catch (err) {
                      flash(false, err.message)
                    } finally {
                      setBrevoSaveBusy(false)
                    }
                  }}
                >
                  <div className="section-h" style={{ marginTop: 0 }}>Cấu hình Brevo API v3 (Admin)</div>
                  <div className="form-grid">
                    <div style={{ gridColumn: '1 / -1' }}>
                      <label>Brevo API v3 Key</label>
                      <input
                        type="password"
                        autoComplete="off"
                        value={brevoForm.apiKey}
                        onChange={e => setBrevoForm(p => ({ ...p, apiKey: e.target.value }))}
                        placeholder={emailCfg?.hasApiKey ? `Đã lưu (${emailCfg.maskedApiKey}) — nhập mới để đổi` : 'xkeysib-...'}
                      />
                    </div>
                    <div>
                      <label>Email người gửi *</label>
                      <input type="email" required value={brevoForm.senderEmail} onChange={e => setBrevoForm(p => ({ ...p, senderEmail: e.target.value }))} />
                    </div>
                    <div>
                      <label>Tên hiển thị</label>
                      <input value={brevoForm.senderName} onChange={e => setBrevoForm(p => ({ ...p, senderName: e.target.value }))} />
                    </div>
                  </div>
                  <div className="row" style={{ justifyContent: 'flex-end' }}>
                    <button type="submit" className="btn sm" disabled={brevoSaveBusy}>{brevoSaveBusy ? 'Đang lưu...' : 'Lưu cấu hình Brevo'}</button>
                  </div>
                </form>

                <form
                  className="card"
                  style={{ background: '#ffffff', marginBottom: 0 }}
                  onSubmit={async (e) => {
                    e.preventDefault()
                    if (!brevoTestTo.trim()) return flash(false, 'Nhập địa chỉ email nhận test.')
                    setBrevoTestBusy(true)
                    try {
                      const res = await api.testEmail({ toEmail: brevoTestTo.trim() })
                      flash(true, `${res.msg} (${res.provider}${res.messageId ? ` · ${res.messageId}` : ''})`)
                    } catch (err) {
                      flash(false, err.message)
                    } finally {
                      setBrevoTestBusy(false)
                    }
                  }}
                >
                  <div className="section-h" style={{ marginTop: 0 }}>Gửi Email Kiểm thử (POST /api/v1/email/test)</div>
                  <div className="form-grid">
                    <div style={{ gridColumn: '1 / -1' }}>
                      <label>Email nhận thử nghiệm *</label>
                      <input type="email" required value={brevoTestTo} onChange={e => setBrevoTestTo(e.target.value)} placeholder="ban@company.vn" />
                    </div>
                  </div>
                  <div className="row" style={{ justifyContent: 'flex-end' }}>
                    <button type="submit" className="btn success sm" disabled={brevoTestBusy}>{brevoTestBusy ? 'Đang gửi thử...' : 'Gửi Email Test'}</button>
                  </div>
                </form>
              </div>
            )}

            {/* ContractSendHist Table */}
            <div className="section-h">Nhật ký Gửi Email / SMS / Zalo / OTP (ContractSendHist · {sendHists.length})</div>
            <div className="table-wrap" data-no-row-detail="true">
              <table>
                <thead>
                  <tr><th>Thời gian gửi</th><th>Bên nhận</th><th>Kênh</th><th>Loại tin</th><th>Địa chỉ nhận</th><th>Ghi chú / Phản hồi</th><th>Trạng thái</th></tr>
                </thead>
                <tbody>
                  {sendHists.map(h => (
                    <tr key={h.id}>
                      <td>{fmtDateTime(h.dTimeSend)}</td>
                      <td><b>{h.partyName || h.userName || h.partyCode || '—'}</b></td>
                      <td><span className="pill">{h.channelType}</span></td>
                      <td>{h.bulletinType}</td>
                      <td className="mono">{h.infoReceive || '—'}</td>
                      <td className="muted">{h.remark || '—'}</td>
                      <td><StatusBadge value={h.flagActive} /></td>
                    </tr>
                  ))}
                  {sendHists.length === 0 && <tr><td colSpan={7} className="center muted">Chưa có lịch sử gửi thông báo cho hợp đồng này.</td></tr>}
                </tbody>
              </table>
            </div>
          </div>
        )}

        {/* ══════════════════════════════════════════════════════════════════
            TAB 6: CHỨNG NHẬN & WORKFLOW AUDIT + ESIGN PROCESSING JOBS
           ══════════════════════════════════════════════════════════════════ */}
        {tab === 'audit' && (
          <div>
            <div className="cert-card">
              <div className="cert-header">
                <div className="cert-seal">
                  <svg width="36" height="36" viewBox="0 0 48 48" fill="none" aria-hidden="true">
                    <rect width="48" height="48" rx="12" fill={isCompleted ? '#059669' : '#0284c7'} />
                    <path d="M24 9L36 14V23C36 30.7 30.8 37.5 24 39.5C17.2 37.5 12 30.7 12 23V14L24 9Z" fill="#ffffff" fillOpacity="0.2" stroke="#ffffff" strokeWidth="2" />
                    <path d="M18.5 24.5L22.2 28.2L30 20.4" stroke="#ffffff" strokeWidth="2.8" strokeLinecap="round" strokeLinejoin="round" />
                  </svg>
                  <div>
                    <div style={{ fontWeight: 800, color: isCompleted ? '#065f46' : '#0369a1', fontSize: 14 }}>
                      {isCompleted ? 'CHỨNG NHẬN HOÀN TẤT KÝ SỐ HỢP ĐỒNG ĐIỆN TỬ' : 'HỒ SƠ THEO DÕI CHỨNG THỰC & KIỂM TOÁN KÝ SỐ'}
                    </div>
                    <div className="muted">
                      Mã chứng nhận: <span className="mono">CERT-{c.code}</span> · Đã ký: <b>{signedCount}/{sortedParties.length}</b> bên · {c.completedAt ? `Hoàn tất lúc ${fmtDateTime(c.completedAt)}` : `Trạng thái: ${effectiveStage}`}
                    </div>
                  </div>
                </div>
                <div className="row" style={{ gap: 6 }}>
                  <button type="button" className="btn success sm" onClick={() => openA4Pdf()}>
                    <Icon name="printer" size={14} />
                    <span>In PDF Chứng nhận A4</span>
                  </button>
                  <NavLink className="btn ghost sm" to={`/ESign/Success?contractId=${c.id}&contractCode=${encodeURIComponent(c.code)}`}>
                    Mở trang Chứng nhận
                  </NavLink>
                </div>
              </div>
              {(c.signatures || []).length > 0 && (
                <div style={{ fontSize: 12.5, color: '#334155', borderTop: '1px solid #d1fae5', paddingTop: 10 }}>
                  {c.signatures.map((s, idx) => (
                    <div key={s.id || idx} style={{ padding: '4px 0' }}>
                      <b>{s.signerName}</b> · {s.method} ({s.signType || 'USBTOKEN'}) · Serial: <span className="mono">{s.serialNumberCA || s.certSubject || 'X.509 RSA-SHA256'}</span> · SHA-256: <span className="mono">{String(s.sha256Hash || '').slice(0, 22)}…</span> · {fmtDateTime(s.signedAt)}
                    </div>
                  ))}
                </div>
              )}
            </div>

            {/* Workflow Audit Timeline */}
            <div className="section-h">
              <span>Nhật ký Quy trình Phê duyệt &amp; Ký kết (ContractWorkflowAudit · {audits.length})</span>
            </div>
            <div className="table-wrap" data-no-row-detail="true" style={{ marginBottom: 18 }}>
              <table>
                <thead>
                  <tr><th>Thời gian (UTC)</th><th>Chuyển trạng thái</th><th>Chế độ ký</th><th>Hành động</th><th>Người thực hiện</th><th>Ghi chú</th></tr>
                </thead>
                <tbody>
                  {audits.map(a => (
                    <tr key={a.id}>
                      <td>{fmtDateTime(a.createdAtUtc)}</td>
                      <td className="mono"><b>{a.fromStage}</b> → <b>{a.toStage}</b></td>
                      <td><StatusBadge value={a.signingMode} /></td>
                      <td className="mono">{a.action}</td>
                      <td>{a.actor}</td>
                      <td>{a.note || '—'}</td>
                    </tr>
                  ))}
                  {audits.length === 0 && <tr><td colSpan={6} className="center muted">Chưa có nhật ký chuyển bước quy trình cho hợp đồng này.</td></tr>}
                </tbody>
              </table>
            </div>

            {/* ESignProcessingJob */}
            <div className="section-h">
              <span>Tiến trình xử lý Ký số (ESignProcessingJob · {jobs.length})</span>
              <button
                type="button"
                className="btn ghost xs"
                onClick={() => act(() => api.createProcessingJob({
                  contractCode: c.code,
                  signType: c.signType || 'USBTOKEN',
                  totalSteps: Math.max(1, sortedParties.length),
                  completedSteps: signedCount,
                  progressPercent: sortedParties.length ? Math.round((signedCount / sortedParties.length) * 100) : 0,
                  status: isCompleted ? 'COMPLETED' : 'PROCESSING',
                  message: `Đồng bộ tiến trình ký cho ${c.code}`,
                }), 'Đã ghi nhận phiên theo dõi tiến trình ký!')}
              >
                + Ghi nhận phiên tiến trình ký
              </button>
            </div>
            <div className="table-wrap" data-no-row-detail="true">
              <table>
                <thead>
                  <tr><th>Mã phiên</th><th>Giải pháp ký</th><th>Tiến độ</th><th>Trạng thái</th><th>Thông điệp</th><th>Thời điểm</th></tr>
                </thead>
                <tbody>
                  {jobs.map(j => (
                    <tr key={j.id}>
                      <td className="mono">{j.jobCode || `#${j.id}`}</td>
                      <td><span className="pill">{j.signType || 'USBTOKEN'}</span></td>
                      <td style={{ minWidth: 130 }}>
                        <div className="progress-track"><div className="progress-fill" style={{ width: `${j.progressPercent ?? 0}%` }} /></div>
                        <div className="muted" style={{ fontSize: 11 }}>{j.progressPercent ?? 0}%</div>
                      </td>
                      <td><StatusBadge value={j.status || 'PROCESSING'} /></td>
                      <td>{j.message || '—'}</td>
                      <td>{fmtDateTime(j.updatedAt || j.createdAt)}</td>
                    </tr>
                  ))}
                  {jobs.length === 0 && <tr><td colSpan={6} className="center muted">Chưa có phiên xử lý ký số (ESignProcessingJob) cho mã {c.code}.</td></tr>}
                </tbody>
              </table>
            </div>
          </div>
        )}
      </div>

      <BulkEnvelopeCsvModal
        open={Boolean(bulkModalTpl)}
        template={bulkModalTpl}
        onClose={() => setBulkModalTpl(null)}
        onCompleted={(res) => flash(true, `Đã tạo lô ký ${res?.batch?.batchCode || ''} (${res?.importedCount ?? 0} hồ sơ) từ mẫu!`)}
      />
    </div>
  )
}

/* ============================================================================
   FULL-PAGE CONTRACT AUTHORING FORM (/contracts/new & /contracts/:id?edit=1)
   Zero stacked modals: inline pickers for templates, types, customers, clauses, vault.
   ============================================================================ */
function ContractAuthoringFullPage({ mode, initial, loadingInitial, onCancel, onSaved }) {
  const [f, setF] = useState({
    tContractCode: '',
    tContracName: '',
    typeId: '',
    contractNo: '',
    contractRefNo: '',
    title: '',
    value: 0,
    currencyCode: 'VND',
    currencyRate: 1,
    contractDate: new Date().toISOString().slice(0, 10),
    effDateStart: new Date().toISOString().slice(0, 10),
    effDateEnd: new Date(Date.now() + 365 * 86400000).toISOString().slice(0, 10),
    channelTypeContract: 'EMAIL',
    channelTypeOTP: 'EMAIL',
    signType: 'USBTOKEN',
    flagCheckOrderSign: true,
    flagCheckOTP: false,
    flagContractAnnex: false,
    flagCreatePartnerSignFirst: false,
    nntFullName: 'Công ty Cổ phần VinaCore',
    userNameCreate: '',
    positionCreate: '',
    body: '',
    note: '',
  })

  const [parties, setParties] = useState([
    { ...emptyParty(0), name: 'Công ty Cổ phần VinaCore', taxCode: '0100112233', email: 'phapche@vinacore.vn', representName: 'Giám đốc Điều hành', representPosition: 'Giám đốc' },
    emptyParty(1),
  ])
  const [files, setFiles] = useState([])
  const [initCheckers, setInitCheckers] = useState([])
  const [checkerDraft, setCheckerDraft] = useState({ userCode: '', userName: '', email: '', role: 'checker' })

  // Inline lookup data (no stacked modal!)
  const [contractTypes, setContractTypes] = useState([])
  const [tempContracts, setTempContracts] = useState([])
  const [clauses, setClauses] = useState([])
  const [customers, setCustomers] = useState([])
  const [custQuery, setCustQuery] = useState('')
  const [custTargetIdx, setCustTargetIdx] = useState(null)
  const [vaultOpen, setVaultOpen] = useState(false)
  const [vaultDocs, setVaultDocs] = useState([])
  const [noStatus, setNoStatus] = useState(null)
  const [saving, setSaving] = useState(false)
  const [err, setErr] = useState('')

  useEffect(() => {
    Promise.allSettled([
      lookups.contractTypes(''),
      lookups.tempContracts(''),
      api.proClauses({ currentOnly: 'true' }),
      lookups.customers(''),
    ]).then(([tRes, tmpRes, clRes, cuRes]) => {
      if (tRes.status === 'fulfilled') setContractTypes(tRes.value.items || [])
      if (tmpRes.status === 'fulfilled') setTempContracts(tmpRes.value.items || [])
      if (clRes.status === 'fulfilled') setClauses(clRes.value.items || [])
      if (cuRes.status === 'fulfilled') setCustomers(cuRes.value.items || [])
    })
  }, [])

  useEffect(() => {
    if (mode !== 'edit' || !initial) return
    setF({
      tContractCode: initial.tContractCode || '',
      tContracName: initial.tContracName || '',
      typeId: initial.typeId ? String(initial.typeId) : '',
      contractNo: initial.contractNo || '',
      contractRefNo: initial.contractRefNo || '',
      title: initial.title || '',
      value: initial.value ?? 0,
      currencyCode: initial.currencyCode || 'VND',
      currencyRate: initial.currencyRate ?? 1,
      contractDate: initial.contractDate ? String(initial.contractDate).slice(0, 10) : new Date().toISOString().slice(0, 10),
      effDateStart: initial.effDateStart ? String(initial.effDateStart).slice(0, 10) : '',
      effDateEnd: initial.effDateEnd ? String(initial.effDateEnd).slice(0, 10) : '',
      channelTypeContract: initial.channelTypeContract || 'EMAIL',
      channelTypeOTP: initial.channelTypeOTP || 'EMAIL',
      signType: initial.signType || 'USBTOKEN',
      flagCheckOrderSign: Boolean(initial.flagCheckOrderSign),
      flagCheckOTP: Boolean(initial.flagCheckOTP),
      flagContractAnnex: Boolean(initial.flagContractAnnex),
      flagCreatePartnerSignFirst: Boolean(initial.flagCreatePartnerSignFirst),
      nntFullName: initial.nntFullName || '',
      userNameCreate: initial.userNameCreate || '',
      positionCreate: initial.positionCreate || '',
      body: initial.body || '',
      note: initial.note || '',
    })
    if (initial.parties?.length > 0) {
      setParties(initial.parties.map(p => ({
        name: p.name || '',
        customerCodeSys: p.customerCodeSys || '',
        customerCode: p.customerCode || '',
        customerName: p.customerName || p.name || '',
        taxCode: p.taxCode || '',
        email: p.email || '',
        phone: p.phone || '',
        zaloUserID: p.zaloUserID || '',
        representName: p.representName || '',
        representPosition: p.representPosition || '',
        bankName: p.bankName || '',
        bankAccountNo: p.bankAccountNo || '',
        valContract: p.valContract ?? 0,
        role: p.role === 'Bên A' ? 0 : p.role === 'Người làm chứng' ? 2 : 1,
        flagOrgCreate: Boolean(p.flagOrgCreate),
      })))
    }
    if (initial.files?.length > 0) {
      setFiles(initial.files.map(x => ({
        contractFileName: x.contractFileName || '',
        contractFilePath: x.contractFilePath || '',
        contractFileDesc: x.contractFileDesc || '',
        flagPublic: x.flagPublic ?? true,
      })))
    }
  }, [mode, initial])

  const up = (k, v) => setF(p => ({ ...p, [k]: v }))
  const upParty = (idx, patch) => setParties(prev => prev.map((r, i) => (i === idx ? { ...r, ...patch } : r)))

  const onSelectType = async (tidStr) => {
    up('typeId', tidStr)
    if (!tidStr) return
    const tid = Number(tidStr)
    const row = contractTypes.find(x => Number(x.id) === tid)
    try {
      const [sug, def] = await Promise.allSettled([
        api.suggestContractNo(tid),
        api.changeContractType({ typeId: tid }),
      ])
      setF(p => ({
        ...p,
        typeId: tidStr,
        contractNo: (sug.status === 'fulfilled' && sug.value?.contractNo) ? sug.value.contractNo : p.contractNo,
        channelTypeContract: (def.status === 'fulfilled' && def.value?.channelTypeContract) || p.channelTypeContract,
        channelTypeOTP: (def.status === 'fulfilled' && def.value?.channelTypeOTP) || p.channelTypeOTP,
        body: (!p.body && row?.bodyTemplate) ? row.bodyTemplate : p.body,
      }))
    } catch { /* ignore */ }
  }

  const onSelectTemplate = async (tCode) => {
    up('tContractCode', tCode)
    const row = tempContracts.find(x => x.tContractCode === tCode)
    if (!row) return
    try {
      const d = await api.tempContract(row.id)
      setF(p => ({
        ...p,
        tContractCode: d.tContractCode || tCode,
        tContracName: d.tContracName || row.tContracName || '',
        typeId: d.typeId ? String(d.typeId) : p.typeId,
        title: p.title || d.contractName || d.tContracName || '',
        body: d.tContractBody || p.body,
        flagCheckOrderSign: Boolean(d.flagCheckOrderSign),
      }))
      if (d.parties?.length > 0) {
        setParties(d.parties.map((tp, i) => ({
          ...emptyParty(i === 0 ? 0 : 1),
          name: tp.customerName || tp.partyCode || '',
          customerCodeSys: tp.customerCodeSys || '',
          customerCode: tp.customerCode || '',
          customerName: tp.customerName || '',
          taxCode: tp.mst || '',
          email: tp.customerEmail || '',
          phone: tp.customerPhoneNo || '',
          representName: tp.representName || '',
          representPosition: tp.representPosition || '',
          bankName: tp.bankName || '',
          bankAccountNo: tp.bankAccountNo || '',
        })))
      }
    } catch { /* ignore */ }
  }

  const checkDupNo = async () => {
    if (!f.contractNo) return
    try {
      const r = await api.checkContractNo(f.contractNo, initial?.code)
      setNoStatus({ ok: !r.exists, text: r.message })
    } catch (e) {
      setNoStatus({ ok: false, text: e.message })
    }
  }

  const searchCustomers = async (kw) => {
    setCustQuery(kw)
    try {
      const r = await lookups.customers(kw)
      setCustomers(r.items || [])
    } catch { /* ignore */ }
  }

  const submit = async (actionMode) => {
    setErr('')
    if (!f.title.trim()) return setErr('Vui lòng nhập Tiêu đề hợp đồng.')
    const validParties = parties.filter(p => p.name.trim())
    if (validParties.length === 0) return setErr('Cần ít nhất 1 bên tham gia ký hợp đồng.')
    setSaving(true)
    try {
      const payload = {
        actionMode,
        tContractCode: f.tContractCode || null,
        tContracName: f.tContracName || null,
        typeId: f.typeId ? Number(f.typeId) : null,
        contractNo: f.contractNo || null,
        contractRefNo: f.contractRefNo || null,
        title: f.title.trim(),
        value: Number(f.value || 0),
        currencyCode: f.currencyCode || 'VND',
        currencyRate: Number(f.currencyRate || 1),
        contractDate: f.contractDate || null,
        effDateStart: f.effDateStart || null,
        effDateEnd: f.effDateEnd || null,
        channelTypeContract: f.channelTypeContract,
        channelTypeOTP: f.channelTypeOTP,
        signType: f.signType,
        flagCheckOrderSign: f.flagCheckOrderSign,
        flagCheckOTP: f.flagCheckOTP,
        flagContractAnnex: f.flagContractAnnex,
        flagCreatePartnerSignFirst: f.flagCreatePartnerSignFirst,
        nntFullName: f.nntFullName || null,
        userNameCreate: f.userNameCreate || null,
        positionCreate: f.positionCreate || null,
        body: f.body,
        note: f.note,
        parties: validParties.map(p => ({
          ...p,
          valContract: Number(p.valContract || 0),
          role: Number(p.role),
        })),
        files: files.filter(x => x.contractFileName.trim()),
      }
      const res = mode === 'edit' && initial?.id
        ? await api.updateContractFull(initial.id, payload)
        : await api.createContractFull(payload)
      const savedId = res.id || res.contract?.id || initial?.id
      if (savedId && initCheckers.length > 0) {
        await Promise.allSettled(initCheckers.map(ck => api.saveChecker(savedId, ck)))
      }
      onSaved(savedId, res.msg || 'Đã lưu hợp đồng thành công!')
    } catch (e) {
      setErr(e.message)
    } finally {
      setSaving(false)
    }
  }

  if (loadingInitial) {
    return <div className="card"><p className="muted">Đang nạp dữ liệu hợp đồng để chỉnh sửa...</p></div>
  }

  return (
    <div>
      <div className="card">
        <div className="card-header">
          <div>
            <div className="muted" style={{ marginBottom: 4 }}>
              MiniContract / <Link to="/contracts" style={{ color: 'var(--brand)', textDecoration: 'none', fontWeight: 600 }}>Hợp đồng Điện tử</Link> / {mode === 'edit' ? `Chỉnh sửa ${initial?.code}` : 'Lập Hợp đồng mới'}
            </div>
            <h1 className="card-title" style={{ fontSize: 19 }}>
              {mode === 'edit' ? `Cập nhật Hợp đồng Điện tử — ${initial?.code}` : 'Soạn thảo Hợp đồng Điện tử mới (Toàn trang)'}
            </h1>
          </div>
          <div className="row" style={{ gap: 8 }}>
            <button type="button" className="btn gray sm" onClick={onCancel}>← Quay lại danh sách</button>
            <button type="button" className="btn ghost sm" disabled={saving} onClick={() => submit('save')}>
              {saving ? 'Đang lưu...' : 'Lưu Nháp'}
            </button>
            <button type="button" className="btn success sm" disabled={saving} onClick={() => submit('save_send')}>
              {saving ? 'Đang xử lý...' : 'Lưu & Gửi ký ngay'}
            </button>
          </div>
        </div>

        {err && <Flash msg={{ ok: false, text: err }} onClose={() => setErr('')} />}

        {/* Section 1: Metadata */}
        <div className="section-h" style={{ marginTop: 0 }}>1. Thông tin chung, Mẫu &amp; Phân loại Hợp đồng</div>
        <div className="form-grid">
          <div>
            <label>Chọn Mẫu hợp đồng chuẩn</label>
            <select value={f.tContractCode} onChange={e => onSelectTemplate(e.target.value)}>
              <option value="">-- Tự soạn thảo hoặc chọn mẫu --</option>
              {tempContracts.map(tc => (
                <option key={tc.id || tc.tContractCode} value={tc.tContractCode}>
                  {tc.tContractCode} — {tc.tContracName}
                </option>
              ))}
            </select>
          </div>
          <div>
            <label>Loại hợp đồng</label>
            <select value={f.typeId} onChange={e => onSelectType(e.target.value)}>
              <option value="">-- Chọn loại hợp đồng --</option>
              {contractTypes.map(ct => (
                <option key={ct.id} value={ct.id}>{ct.code ? `${ct.code} — ` : ''}{ct.name}</option>
              ))}
            </select>
          </div>
          <div>
            <label>Số hợp đồng</label>
            <div className="picker-box">
              <input value={f.contractNo} onChange={e => up('contractNo', e.target.value)} placeholder="Tự sinh theo loại hoặc nhập..." />
              <button type="button" className="btn gray sm" onClick={checkDupNo}>Kiểm tra</button>
            </div>
            {noStatus && <div style={{ fontSize: 11.5, marginTop: 2, color: noStatus.ok ? 'var(--success)' : 'var(--danger)' }}>{noStatus.text}</div>}
          </div>
          <div>
            <label>Số HĐ gốc (Nếu là phụ lục)</label>
            <input value={f.contractRefNo} onChange={e => up('contractRefNo', e.target.value)} placeholder="VD: HD-2026-001" />
          </div>
        </div>

        <div className="form-grid">
          <div style={{ gridColumn: 'span 2' }}>
            <label>Tiêu đề hợp đồng <span style={{ color: 'var(--danger)' }}>*</span></label>
            <input value={f.title} onChange={e => up('title', e.target.value)} placeholder="VD: Hợp đồng cung cấp dịch vụ phần mềm quản trị doanh nghiệp..." />
          </div>
          <div>
            <label>Giá trị hợp đồng</label>
            <input type="number" value={f.value} onChange={e => up('value', e.target.value)} />
          </div>
          <div>
            <label>Loại tiền tệ</label>
            <select value={f.currencyCode} onChange={e => up('currencyCode', e.target.value)}>
              <option value="VND">VND (Việt Nam Đồng)</option>
              <option value="USD">USD (Đô la Mỹ)</option>
            </select>
          </div>
          <div>
            <label>Ngày lập HĐ</label>
            <input type="date" value={f.contractDate} onChange={e => up('contractDate', e.target.value)} />
          </div>
          <div>
            <label>Hiệu lực từ ngày</label>
            <input type="date" value={f.effDateStart} onChange={e => up('effDateStart', e.target.value)} />
          </div>
          <div>
            <label>Hiệu lực đến ngày</label>
            <input type="date" value={f.effDateEnd} onChange={e => up('effDateEnd', e.target.value)} />
          </div>
          <div>
            <label>Kênh gửi HĐ</label>
            <select value={f.channelTypeContract} onChange={e => up('channelTypeContract', e.target.value)}>
              <option value="EMAIL">EMAIL (Brevo API v3)</option>
              <option value="SMS">SMS</option>
              <option value="ZALO">ZALO OA</option>
            </select>
          </div>
          <div>
            <label>Phương thức ký số</label>
            <select value={f.signType} onChange={e => up('signType', e.target.value)}>
              <option value="USBTOKEN">USBTOKEN (PKCS#11)</option>
              <option value="SERVER">SERVER HSM</option>
              <option value="REMOTE">REMOTE CA</option>
            </select>
          </div>
          <div>
            <label>Đơn vị tạo HĐ</label>
            <input value={f.nntFullName} onChange={e => up('nntFullName', e.target.value)} placeholder="Tên doanh nghiệp lập HĐ..." />
          </div>
        </div>

        <div className="row" style={{ gap: 18, marginBottom: 14, flexWrap: 'wrap' }}>
          <label style={{ display: 'flex', alignItems: 'center', gap: 6, margin: 0, cursor: 'pointer' }}>
            <input type="checkbox" checked={f.flagCheckOrderSign} onChange={e => up('flagCheckOrderSign', e.target.checked)} />
            Ký theo thứ tự tuần tự (SEQUENTIAL)
          </label>
          <label style={{ display: 'flex', alignItems: 'center', gap: 6, margin: 0, cursor: 'pointer' }}>
            <input type="checkbox" checked={f.flagCheckOTP} onChange={e => up('flagCheckOTP', e.target.checked)} />
            Bắt buộc xác thực OTP trước khi ký
          </label>
          <label style={{ display: 'flex', alignItems: 'center', gap: 6, margin: 0, cursor: 'pointer' }}>
            <input type="checkbox" checked={f.flagContractAnnex} onChange={e => up('flagContractAnnex', e.target.checked)} />
            Là Phụ lục hợp đồng
          </label>
          <label style={{ display: 'flex', alignItems: 'center', gap: 6, margin: 0, cursor: 'pointer' }}>
            <input type="checkbox" checked={f.flagCreatePartnerSignFirst} onChange={e => up('flagCreatePartnerSignFirst', e.target.checked)} />
            Bên tạo ký trước
          </label>
        </div>

        {/* Section 2: Parties multi-row */}
        <div className="section-h">
          <span>2. Các bên tham gia ký kết (Bên A / Bên B / Người làm chứng · {parties.length} bên)</span>
          <button type="button" className="btn ghost xs" onClick={() => setParties(p => [...p, emptyParty(1)])}>
            + Thêm bên ký
          </button>
        </div>
        <div className="table-wrap" data-no-row-detail="true" style={{ marginBottom: 10 }}>
          <table style={{ tableLayout: 'fixed', width: '100%' }}>
            <thead>
              <tr>
                <th style={{ width: '4%' }}>TT</th>
                <th style={{ width: '12%' }}>Vai trò</th>
                <th style={{ width: '17%' }}>Tên đơn vị / Cá nhân *</th>
                <th style={{ width: '12%' }}>MST / CCCD</th>
                <th style={{ width: '14%' }}>Email</th>
                <th style={{ width: '11%' }}>SĐT</th>
                <th style={{ width: '12%' }}>Người đại diện</th>
                <th style={{ width: '9%' }}>Giá trị</th>
                <th style={{ width: '9%' }}>Chọn KH / Xóa</th>
              </tr>
            </thead>
            <tbody>
              {parties.map((p, idx) => (
                <tr key={idx}>
                  <td className="center">{idx + 1}</td>
                  <td>
                    <select value={p.role} onChange={e => upParty(idx, { role: Number(e.target.value), flagOrgCreate: Number(e.target.value) === 0 })}>
                      {ROLES.map((r, ri) => <option key={ri} value={ri}>{r}</option>)}
                    </select>
                  </td>
                  <td><input value={p.name} placeholder="Tên bên ký" onChange={e => upParty(idx, { name: e.target.value, customerName: e.target.value })} /></td>
                  <td><input value={p.taxCode} placeholder="MST/CCCD" onChange={e => upParty(idx, { taxCode: e.target.value })} /></td>
                  <td><input value={p.email} placeholder="email@..." onChange={e => upParty(idx, { email: e.target.value })} /></td>
                  <td><input value={p.phone} placeholder="09..." onChange={e => upParty(idx, { phone: e.target.value })} /></td>
                  <td><input value={p.representName} placeholder="Đại diện" onChange={e => upParty(idx, { representName: e.target.value })} /></td>
                  <td><input type="number" value={p.valContract} onChange={e => upParty(idx, { valContract: e.target.value })} /></td>
                  <td>
                    <div className="row" style={{ gap: 4 }}>
                      <button
                        type="button"
                        className={`btn xs ${custTargetIdx === idx ? '' : 'ghost'}`}
                        onClick={() => setCustTargetIdx(custTargetIdx === idx ? null : idx)}
                      >
                        Chọn KH
                      </button>
                      {parties.length > 1 && (
                        <button type="button" className="btn danger xs" onClick={() => setParties(prev => prev.filter((_, i) => i !== idx))}>×</button>
                      )}
                    </div>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>

        {/* Inline Customer Picker Panel (no stacked modal!) */}
        {custTargetIdx !== null && (
          <div className="card" style={{ background: '#f8fafc', marginBottom: 14 }}>
            <div className="row" style={{ justifyContent: 'space-between', marginBottom: 8 }}>
              <b>Chọn Đối tác / Khách hàng điền vào Bên #{custTargetIdx + 1}</b>
              <div className="row" style={{ gap: 6 }}>
                <input
                  style={{ width: 240 }}
                  value={custQuery}
                  onChange={e => searchCustomers(e.target.value)}
                  placeholder="Tìm mã, tên, MST đối tác..."
                />
                <button type="button" className="btn gray xs" onClick={() => setCustTargetIdx(null)}>Đóng</button>
              </div>
            </div>
            <div className="table-wrap" data-no-row-detail="true" style={{ maxHeight: 220, overflowY: 'auto' }}>
              <table>
                <thead><tr><th>Mã KH</th><th>Tên đối tác</th><th>MST</th><th>Email</th><th>SĐT</th><th></th></tr></thead>
                <tbody>
                  {customers.slice(0, 15).map(cust => (
                    <tr key={cust.id || cust.customerCode}>
                      <td className="mono">{cust.customerCode}</td>
                      <td><b>{cust.customerName}</b></td>
                      <td className="mono">{cust.mst || cust.taxCode || '—'}</td>
                      <td>{cust.customerEmail || '—'}</td>
                      <td>{cust.customerPhoneNo || '—'}</td>
                      <td>
                        <button
                          type="button"
                          className="btn xs"
                          onClick={() => {
                            upParty(custTargetIdx, {
                              name: cust.customerName || cust.customerCode || '',
                              customerName: cust.customerName || '',
                              customerCodeSys: cust.customerCodeSys || '',
                              customerCode: cust.customerCode || '',
                              taxCode: cust.mst || cust.taxCode || '',
                              email: cust.customerEmail || cust.contactEmail || '',
                              phone: cust.customerPhoneNo || cust.customerMobilePhone || '',
                              zaloUserID: cust.zaloUserID || '',
                              representName: cust.representName || '',
                              representPosition: cust.representPosition || '',
                              bankName: cust.bankName || '',
                              bankAccountNo: cust.bankAccountNo || '',
                            })
                            setCustTargetIdx(null)
                          }}
                        >
                          Áp dụng
                        </button>
                      </td>
                    </tr>
                  ))}
                  {customers.length === 0 && <tr><td colSpan={6} className="center muted">Không có đối tác phù hợp.</td></tr>}
                </tbody>
              </table>
            </div>
          </div>
        )}

        {/* Section 3: Body & Standard Clauses Inserter */}
        <div className="section-h">
          <span>3. Nội dung &amp; Chèn Điều khoản pháp lý chuẩn</span>
        </div>
        <div className="mc-contract-split" style={{ marginBottom: 14 }}>
          <div>
            <label>Nội dung / Điều khoản chi tiết hợp đồng</label>
            <textarea
              rows={8}
              value={f.body}
              onChange={e => up('body', e.target.value)}
              placeholder="Soạn thảo nội dung điều khoản hợp đồng hoặc bấm chèn nhanh từ Thư viện Điều khoản bên phải..."
            />
            <div style={{ marginTop: 10 }}>
              <label>Ghi chú nội bộ</label>
              <input value={f.note} onChange={e => up('note', e.target.value)} placeholder="Ghi chú thêm về tiến độ, điều kiện nghiệm thu..." />
            </div>
          </div>
          <div className="card" style={{ background: '#f8fafc', marginBottom: 0, maxHeight: 290, overflowY: 'auto' }}>
            <div style={{ fontWeight: 700, fontSize: 12.5, marginBottom: 8 }}>Thư viện Điều khoản hiện hành ({clauses.length})</div>
            {clauses.length === 0 && <div className="muted">Chưa có điều khoản mẫu.</div>}
            <div style={{ display: 'grid', gap: 8 }}>
              {clauses.slice(0, 10).map(cl => (
                <div key={cl.id} style={{ background: '#fff', border: '1px solid var(--border)', borderRadius: 8, padding: '8px 10px' }}>
                  <div className="row" style={{ justifyContent: 'space-between', marginBottom: 4 }}>
                    <span className="mono" style={{ fontWeight: 700, fontSize: 11.5 }}>{cl.clauseCode} ({cl.versionTag})</span>
                    <button
                      type="button"
                      className="btn ghost xs"
                      onClick={() => up('body', `${f.body ? `${f.body}\n\n` : ''}[${cl.title}]\n${cl.body}`)}
                    >
                      + Chèn
                    </button>
                  </div>
                  <div style={{ fontWeight: 600, fontSize: 12.5 }}>{cl.title}</div>
                  <div className="muted" style={{ fontSize: 11.5 }}>{String(cl.body || '').slice(0, 95)}…</div>
                </div>
              ))}
            </div>
          </div>
        </div>

        {/* Section 4: Initial Checkers + Attachments */}
        <div className="mc-two-col">
          <div>
            <div className="section-h">4. Người kiểm tra / Phê duyệt ({initCheckers.length})</div>
            <div className="filter-bar">
              <div className="f-item">
                <label>Mã User</label>
                <input value={checkerDraft.userCode} onChange={e => setCheckerDraft(p => ({ ...p, userCode: e.target.value }))} placeholder="phapche01" />
              </div>
              <div className="f-item">
                <label>Họ tên</label>
                <input value={checkerDraft.userName} onChange={e => setCheckerDraft(p => ({ ...p, userName: e.target.value }))} placeholder="Trưởng phòng PC" />
              </div>
              <div className="f-item">
                <label>Vai trò</label>
                <select value={checkerDraft.role} onChange={e => setCheckerDraft(p => ({ ...p, role: e.target.value }))}>
                  <option value="checker">Checker</option>
                  <option value="confirmer">Confirmer</option>
                </select>
              </div>
              <button
                type="button"
                className="btn ghost sm"
                onClick={() => {
                  if (!checkerDraft.userCode.trim()) return
                  setInitCheckers(prev => [...prev, { ...checkerDraft, userName: checkerDraft.userName || checkerDraft.userCode }])
                  setCheckerDraft({ userCode: '', userName: '', email: '', role: 'checker' })
                }}
              >
                + Thêm
              </button>
            </div>
            {initCheckers.length > 0 && (
              <div className="table-wrap" data-no-row-detail="true">
                <table>
                  <thead><tr><th>Mã</th><th>Họ tên</th><th>Vai trò</th><th></th></tr></thead>
                  <tbody>
                    {initCheckers.map((ck, i) => (
                      <tr key={i}>
                        <td className="mono">{ck.userCode}</td>
                        <td>{ck.userName}</td>
                        <td><span className="pill">{ck.role}</span></td>
                        <td><button type="button" className="btn danger xs" onClick={() => setInitCheckers(p => p.filter((_, idx) => idx !== i))}>×</button></td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            )}
          </div>

          <div>
            <div className="section-h">
              <span>5. Tệp đính kèm ({files.length})</span>
              <div className="row" style={{ gap: 6 }}>
                <button
                  type="button"
                  className="btn ghost xs"
                  onClick={async () => {
                    const next = !vaultOpen
                    setVaultOpen(next)
                    if (next) {
                      try {
                        const r = await api.documents({ page: 0, pageSize: 20 })
                        setVaultDocs(r.items || [])
                      } catch { setVaultDocs([]) }
                    }
                  }}
                >
                  {vaultOpen ? 'Ẩn Kho tài liệu' : 'Chọn từ Kho tài liệu'}
                </button>
                <button
                  type="button"
                  className="btn ghost xs"
                  onClick={() => setFiles(prev => [...prev, { contractFileName: '', contractFilePath: '', contractFileDesc: '', flagPublic: true }])}
                >
                  + Thêm dòng tệp
                </button>
              </div>
            </div>

            {vaultOpen && (
              <div className="card" style={{ background: '#f8fafc', marginBottom: 10 }}>
                <div className="table-wrap" data-no-row-detail="true" style={{ maxHeight: 190, overflowY: 'auto' }}>
                  <table>
                    <thead><tr><th>Tên tệp</th><th>Thư mục</th><th></th></tr></thead>
                    <tbody>
                      {vaultDocs.map(d => (
                        <tr key={d.id}>
                          <td><b>{d.fileName}</b></td>
                          <td><span className="pill">{d.folderPath}</span></td>
                          <td>
                            <button
                              type="button"
                              className="btn xs"
                              onClick={() => setFiles(prev => [...prev, { contractFileName: d.fileName, contractFilePath: d.fileUrl || '', contractFileDesc: d.description || '', flagPublic: true }])}
                            >
                              Đính kèm
                            </button>
                          </td>
                        </tr>
                      ))}
                      {vaultDocs.length === 0 && <tr><td colSpan={3} className="center muted">Kho tài liệu trống.</td></tr>}
                    </tbody>
                  </table>
                </div>
              </div>
            )}

            {files.length > 0 && (
              <div className="table-wrap" data-no-row-detail="true">
                <table>
                  <thead><tr><th>Tên tệp</th><th>Đường dẫn / URL</th><th>Mô tả</th><th style={{ width: 46 }}></th></tr></thead>
                  <tbody>
                    {files.map((fl, idx) => (
                      <tr key={idx}>
                        <td><input value={fl.contractFileName} onChange={e => setFiles(prev => prev.map((x, i) => i === idx ? { ...x, contractFileName: e.target.value } : x))} /></td>
                        <td><input value={fl.contractFilePath} onChange={e => setFiles(prev => prev.map((x, i) => i === idx ? { ...x, contractFilePath: e.target.value } : x))} /></td>
                        <td><input value={fl.contractFileDesc} onChange={e => setFiles(prev => prev.map((x, i) => i === idx ? { ...x, contractFileDesc: e.target.value } : x))} /></td>
                        <td><button type="button" className="btn danger xs" onClick={() => setFiles(prev => prev.filter((_, i) => i !== idx))}>×</button></td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            )}
          </div>
        </div>

        <div className="row" style={{ justifyContent: 'flex-end', gap: 8, marginTop: 18, paddingTop: 14, borderTop: '1px solid var(--border)' }}>
          <button type="button" className="btn gray" onClick={onCancel}>Hủy &amp; Quay lại</button>
          <button type="button" className="btn ghost" disabled={saving} onClick={() => submit('save')}>
            {saving ? 'Đang lưu...' : 'Lưu Nháp'}
          </button>
          <button type="button" className="btn success" disabled={saving} onClick={() => submit('save_send')}>
            {saving ? 'Đang xử lý...' : 'Lưu & Gửi ký ngay'}
          </button>
        </div>
      </div>
    </div>
  )
}
