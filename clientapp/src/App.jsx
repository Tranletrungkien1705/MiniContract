/**
 * App.jsx — Khung ứng dụng QContract eSign Pro (Giao diện Doanh nghiệp 2 cấp).
 * - Top Navbar cố định màu Indigo (#4338ca) gồm các phân hệ chính + Danh mục Master + Tất cả Màn hình 1:1 + Ctrl+K.
 * - Left Sub-Sidebar trắng sáng thu gọn được, hiển thị chức năng thuộc module đang chọn.
 * - Giữ nguyên toàn bộ route nghiệp vụ, Command Palette (Ctrl+K) và Modal chuyển đổi Sys_User.
 */
import React, { useEffect, useMemo, useState } from 'react'
import { NavLink, Outlet, Route, Routes, useLocation, useNavigate } from 'react-router-dom'
import { api, exportContractsPdfUrl, exportContractsXlsxUrl } from './api'
import { CATALOG_REGISTRY } from './data/catalogRegistry'
import { REPORTS_CATALOG } from './data/reportsCatalog'
import { CommandPalette, Icon } from './components/EnterprisePrimitives'
import { Flash, Modal } from './components/UiKit'
import { VinaConsentCheckbox, VinaCopilotDrawer, submitVinaConsent } from './vinacore-ui/index.js'
import DashboardPage from './pages/DashboardPage'
import ContractsPage from './pages/ContractsPage'
import CreateMultiPage from './pages/CreateMultiPage'
import SignMultiPage from './pages/SignMultiPage'
import ContractPartiesPage from './pages/ContractPartiesPage'
import TempContractsPage from './pages/TempContractsPage'
import PdfTemplatesPage from './pages/PdfTemplatesPage'
import ESignPortalPage from './pages/ESignPortalPage'
import DocumentVaultPage from './pages/DocumentVaultPage'
import ESignWorkbenchPage from './pages/ESignWorkbenchPage'
import CustomersPage from './pages/CustomersPage'
import ProductsPage from './pages/ProductsPage'
import OrgAndUsersPage from './pages/OrgAndUsersPage'
import SystemAccessPage from './pages/SystemAccessPage'
import SurveysAndContentPage from './pages/SurveysAndContentPage'
import GenericModulePage from './pages/GenericModulePage'
import ReportsHubPage from './pages/ReportsHubPage'
import ScreensLauncherPage from './pages/ScreensLauncherPage'
import ContractGovernancePage from './pages/ContractGovernancePage'
import ContractTemplatesLibraryPage from './pages/ContractTemplatesLibraryPage'
import NetworkProvisioningPage from './pages/NetworkProvisioningPage'
import { CustomerSignPublicPage, ESignSuccessPublicPage } from './pages/CustomerSignPublicPage'
import { SCREENS_110 } from './data/screens110'

const GROUP_ICONS = {
  'Danh mục Hợp đồng & Kênh gửi': 'layers',
  'Danh mục Địa chính & Khách hàng': 'folder',
  'Hàng hóa, Đối tác & Đơn hàng': 'warehouse',
  'Hệ thống & Phân quyền': 'shield',
}

function isLinkMatched(to, loc) {
  const [p, qs] = to.split('?')
  if (qs) {
    if (loc.pathname !== p) return false
    const targetSp = new URLSearchParams(qs)
    const curSp = new URLSearchParams(loc.search)
    for (const [k, v] of targetSp.entries()) {
      if (curSp.get(k) !== v) return false
    }
    return true
  }
  if (loc.pathname !== p) return false
  if ((p === '/governance' || p === '/esign-portal' || p === '/esign-workbench') && loc.search.includes('tab=')) return false
  return true
}

function buildProcessTiers() {
  const masterItems = CATALOG_REGISTRY.map(m => ({
    to: `/catalog/${m.id}`,
    label: m.title,
    sub: m.code,
    icon: GROUP_ICONS[m.group] || 'layers',
  }))

  return {
    topTabs: [
      { key: 'overview', label: 'Tổng quan', icon: 'dashboard', defaultTo: '/' },
      { key: 'tier1', label: '1. Soạn & Mẫu HĐ', icon: 'layers', defaultTo: '/service-templates' },
      { key: 'tier2', label: '2. Duyệt & eKYC/OTP', icon: 'signature', defaultTo: '/governance?tab=workflow' },
      { key: 'tier3', label: '3. Ký số & Gia hạn', icon: 'shield', defaultTo: '/contracts/sign-multi' },
      { key: 'tier4', label: `4. Lưu trữ & Master (${SCREENS_110.length})`, icon: 'chart', defaultTo: '/document-vault' },
    ],
    tiers: [
      {
        key: 'tier1',
        tierNo: 1,
        phase: 'input',
        title: 'Tầng 1 · Soạn thảo & Mẫu Hợp đồng',
        items: [
          { to: '/', label: 'Tổng quan điều hành', icon: 'dashboard', end: true },
          { to: '/service-templates', label: 'Mẫu HĐ Dịch vụ & Import', icon: 'layers' },
          { to: '/temp-contracts', label: 'Mẫu hợp đồng (Temp)', icon: 'fileCheck' },
          { to: '/pdf-templates', label: 'Mẫu PDF & Ô ký', icon: 'wrench' },
          { to: '/contracts', label: 'Quản lý Hợp đồng', icon: 'order', end: true },
          { to: '/contracts/create-multi', label: 'Tạo HĐ hàng loạt', icon: 'layers' },
        ],
      },
      {
        key: 'tier2',
        tierNo: 2,
        phase: 'approve',
        title: 'Tầng 2 · Trình duyệt & Xác thực eKYC',
        items: [
          { to: '/governance?tab=workflow', label: 'Ma trận Duyệt & Ký đa bên', icon: 'shield' },
          { to: '/contract-parties', label: 'Các bên ký kết', icon: 'users' },
          { to: '/esign-portal?tab=otp', label: 'Xác thực eKYC / OTP & QR', icon: 'qr' },
          { to: '/customers', label: 'Đối tác & Khách hàng', icon: 'users' },
          { to: '/products', label: 'Hàng hóa & Định mức', icon: 'warehouse' },
        ],
      },
      {
        key: 'tier3',
        tierNo: 3,
        phase: 'process',
        title: 'Tầng 3 · Ký số PAdES/CeCA & Gia hạn',
        items: [
          { to: '/contracts/sign-multi', label: 'Ký số PAdES & Gửi nhiều HĐ', icon: 'signature' },
          { to: '/esign-portal?tab=portal', label: 'Cổng Ký Đối tác & CeCA', icon: 'qr' },
          { to: '/esign-workbench?tab=processing', label: 'Kiểm thử & Tiến trình Ký số', icon: 'activity' },
          { to: '/governance?tab=renewals', label: 'Thanh toán & Gia hạn 30/60/90d', icon: 'finance' },
        ],
      },
      {
        key: 'tier4',
        tierNo: 4,
        phase: 'done',
        title: 'Tầng 4 · Lưu trữ, SLA, BI & Master',
        items: [
          { to: '/document-vault', label: 'Kho lưu trữ tài liệu số', icon: 'folder' },
          { to: '/reports', label: `Trung tâm ${REPORTS_CATALOG.length} Báo cáo SLA & BI`, icon: 'chart', count: REPORTS_CATALOG.length },
          { to: '/screens-1-1', label: `Tất cả Màn hình SPA (${SCREENS_110.length})`, icon: 'activity', count: SCREENS_110.length },
          { to: '/org-branches', label: 'Đơn vị & Chứng thư số', icon: 'shield' },
          { to: '/network-provisioning', label: 'Cấp phát Tenant Network', icon: 'layers' },
          { to: '/system-ops', label: 'Phân quyền · Kênh · License', icon: 'settings' },
          { to: '/surveys', label: 'Khảo sát đại lý & Mẫu Email', icon: 'finance' },
        ],
        masterItems,
      },
    ],
  }
}

function resolveCanonicalTabKey(pathname, search, tiers) {
  if (pathname === '/') return 'overview'
  for (const tier of tiers) {
    if (tier.items.some(it => it.to !== '/' && isLinkMatched(it.to, { pathname, search }))) {
      return tier.key
    }
  }
  if (pathname.startsWith('/screens-1-1') || pathname.startsWith('/catalog/') || pathname.startsWith('/reports')) return 'tier4'
  if (pathname.startsWith('/contracts/sign-multi')) return 'tier3'
  if (pathname.startsWith('/contracts') || pathname.startsWith('/temp') || pathname.startsWith('/service-templates')) return 'tier1'
  if (pathname.startsWith('/governance') || pathname.startsWith('/esign')) return 'tier2'
  return 'overview'
}

/**
 * Khung giao diện Doanh nghiệp 2 cấp (Top Navbar 56px + Left Sub-Sidebar 236px + Workspace).
 * @returns {JSX.Element}
 */
function Shell() {
  const { topTabs, tiers } = useMemo(() => buildProcessTiers(), [])
  const loc = useLocation()
  const nav = useNavigate()

  const [activeTabKey, setActiveTabKey] = useState(() => resolveCanonicalTabKey(loc.pathname, loc.search, tiers))
  const [sidebarCollapsed, setSidebarCollapsed] = useState(false)
  const [mobileNavOpen, setMobileNavOpen] = useState(false)
  const [navQuery, setNavQuery] = useState('')
  const [masterOpen, setMasterOpen] = useState(() => loc.pathname.startsWith('/catalog/'))
  const [cmdOpen, setCmdOpen] = useState(false)
  const [operator, setOperator] = useState(() => {
    try {
      const saved = JSON.parse(localStorage.getItem('mc_operator') || 'null')
      if (saved && saved.userCode) return saved
    } catch {}
    return { userCode: 'GUEST', userName: 'Khách (Đăng nhập)', roles: ['Guest'], authenticated: false }
  })
  const [loginModal, setLoginModal] = useState(false)
  const [consentModal, setConsentModal] = useState(false)
  const [sysUsers, setSysUsers] = useState([])
  const [loginCode, setLoginCode] = useState('kinhdoanh@htc.vn')
  const [loginPwd, setLoginPwd] = useState('User@123')
  const [loginTier1, setLoginTier1] = useState(true)
  const [loginTier2, setLoginTier2] = useState(true)
  const [loginConsentErr, setLoginConsentErr] = useState(false)
  const [loginBusy, setLoginBusy] = useState(false)
  const [loginMsg, setLoginMsg] = useState(null)
  const [consentEmail, setConsentEmail] = useState('')
  const [consentName, setConsentName] = useState('')
  const [consentTier1, setConsentTier1] = useState(true)
  const [consentTier2, setConsentTier2] = useState(true)
  const [consentBusy, setConsentBusy] = useState(false)
  const [consentMsg, setConsentMsg] = useState(null)

  useEffect(() => {
    fetch('/api/v1/auth/me', { credentials: 'include' })
      .then(r => (r.ok ? r.json() : null))
      .then(d => {
        if (!d) return
        if (d.authenticated) {
          const next = {
            userCode: d.userCode,
            userName: d.fullName || d.userCode,
            eMail: d.email || '',
            roles: d.roles || [],
            authenticated: true
          }
          setOperator(next)
          localStorage.setItem('mc_operator', JSON.stringify(next))
        } else {
          setOperator({ userCode: 'GUEST', userName: 'Khách (Đăng nhập)', roles: ['Guest'], authenticated: false })
        }
      })
      .catch(() => {})
  }, [])

  useEffect(() => {
    setMobileNavOpen(false)
    setActiveTabKey(resolveCanonicalTabKey(loc.pathname, loc.search, tiers))
    if (loc.pathname.startsWith('/catalog/')) setMasterOpen(true)
  }, [loc.pathname, loc.search, tiers])

  useEffect(() => {
    const onKeyDown = (e) => {
      if ((e.ctrlKey || e.metaKey) && e.key.toLowerCase() === 'k') {
        e.preventDefault()
        setCmdOpen(v => !v)
      } else if (e.key === 'Escape') {
        setCmdOpen(false)
        setMobileNavOpen(false)
      }
    }
    window.addEventListener('keydown', onKeyDown)
    return () => window.removeEventListener('keydown', onKeyDown)
  }, [])

  useEffect(() => {
    if (loginModal) {
      setLoginMsg(null)
      api.users({ page: 0, pageSize: 50 }).then(r => setSysUsers(r.items || [])).catch(() => {})
    }
  }, [loginModal])

  useEffect(() => {
    if (consentModal) {
      setConsentMsg(null)
      setConsentName(operator?.authenticated ? (operator.userName || operator.userCode) : 'Nhân viên Pháp chế / Kinh doanh')
      setConsentEmail(operator?.eMail || (operator?.userCode?.includes('@') ? operator.userCode : 'phapche@htc.vn'))
    }
  }, [consentModal, operator])

  const activeModule = useMemo(
    () => topTabs.find(m => m.key === activeTabKey) || topTabs[0],
    [topTabs, activeTabKey]
  )

  const commandItems = useMemo(() => {
    const list = []
    const seen = new Set()
    for (const tier of tiers) {
      for (const it of tier.items) {
        if (seen.has(it.to)) continue
        seen.add(it.to)
        list.push({ label: it.label, group: tier.title, path: it.to })
      }
      for (const it of (tier.masterItems || [])) {
        if (seen.has(it.to)) continue
        seen.add(it.to)
        list.push({ label: it.label, group: 'Danh mục Master', path: it.to })
      }
    }
    return list
  }, [tiers])

  const activeBreadcrumb = useMemo(() => {
    for (const tier of tiers) {
      for (const it of tier.items) {
        if (isLinkMatched(it.to, loc)) return { group: tier.title, page: it.label }
      }
      for (const it of (tier.masterItems || [])) {
        if (loc.pathname === it.to) return { group: 'Danh mục Master', page: it.label }
      }
    }
    return { group: activeModule.label, page: 'Chi tiết phân hệ' }
  }, [activeModule, tiers, loc])

  const q = navQuery.trim().toLowerCase()
  const filterItems = (items) => {
    if (!q) return items
    return items.filter(it =>
      it.label.toLowerCase().includes(q) ||
      (it.sub || '').toLowerCase().includes(q) ||
      it.to.toLowerCase().includes(q)
    )
  }

  const handleSelectTopTab = (mod) => {
    setActiveTabKey(mod.key)
    if (mod.key === 'tier4') setMasterOpen(true)
    setNavQuery('')
    setMobileNavOpen(false)
    nav(mod.defaultTo)
  }

  const doSignIn = async (u, customPwd) => {
    const account = (u?.userCode || loginCode || '').trim()
    const pwd = (customPwd ?? loginPwd ?? '').trim()
    if (!account || !pwd) {
      setLoginMsg({ ok: false, text: 'Vui lòng nhập tài khoản và mật khẩu.' })
      return
    }
    if (!loginTier1) {
      setLoginConsentErr(true)
      setLoginMsg({ ok: false, text: 'Vui lòng tích đồng ý Mức 1 (NĐ 13/2023/NĐ-CP) trước khi đăng nhập.' })
      return
    }
    setLoginConsentErr(false)
    setLoginBusy(true)
    setLoginMsg(null)
    try {
      const res = await fetch('/api/v1/auth/login', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        credentials: 'include',
        body: JSON.stringify({ userCode: account, password: pwd, rememberMe: true })
      })
      const data = await res.json().catch(() => ({}))
      if (!res.ok || !data.ok) {
        throw new Error(data.error || `Đăng nhập thất bại (${res.status})`)
      }
      const next = {
        userCode: data.user?.userCode || account,
        userName: data.user?.userName || account,
        eMail: data.user?.eMail || '',
        roles: data.roles || ['Kinh doanh B2B'],
        authenticated: true
      }
      await submitVinaConsent('', {
        userId: next.userCode,
        email: next.eMail || (next.userCode.includes('@') ? next.userCode : `${next.userCode}@minicontract.local`),
        fullName: next.userName,
        role: next.roles[0] || 'Kinh doanh B2B',
        systemCode: 'MiniContract',
        consentProfileAndLogin: loginTier1,
        consentPreferencesAndAiHistory: loginTier2
      }).catch(() => {})
      setOperator(next)
      localStorage.setItem('mc_operator', JSON.stringify(next))
      setLoginModal(false)
    } catch (err) {
      setLoginMsg({ ok: false, text: err.message })
    } finally {
      setLoginBusy(false)
    }
  }

  const doSignOut = async () => {
    await fetch('/api/v1/auth/logout', { method: 'POST', credentials: 'include' }).catch(() => {})
    localStorage.removeItem('mc_operator')
    setOperator({ userCode: 'GUEST', userName: 'Khách (Đăng nhập)', roles: ['Guest'], authenticated: false })
    setLoginModal(false)
  }

  const saveStandaloneConsent = async (e) => {
    e.preventDefault()
    setConsentMsg(null)
    setConsentBusy(true)
    try {
      const saved = await submitVinaConsent('', {
        userId: operator?.authenticated ? operator.userCode : consentEmail.trim(),
        email: consentEmail.trim(),
        fullName: consentName.trim(),
        role: (operator?.roles || [])[0] || 'Kinh doanh B2B',
        systemCode: 'MiniContract',
        consentProfileAndLogin: consentTier1,
        consentPreferencesAndAiHistory: consentTier2
      })
      setConsentMsg({ ok: true, text: `Đã lưu đồng thuận NĐ 13/2023 (phiên bản ${saved.policyVersion || '2026.1'}).` })
    } catch (err) {
      setConsentMsg({ ok: false, text: err.message })
    } finally {
      setConsentBusy(false)
    }
  }

  return (
    <div className="mc-shell">
      <header className="mc-topbar">
        <button
          type="button"
          className="vc-hamburger-btn"
          onClick={() => setMobileNavOpen(v => !v)}
          aria-label="Mở menu điều hướng"
          style={{ background: 'rgba(255,255,255,0.16)', color: '#fff', borderColor: 'rgba(255,255,255,0.28)' }}
        >
          ☰
        </button>
        <NavLink to="/" className="mc-brand" onClick={() => { setActiveTabKey('overview'); setMobileNavOpen(false) }}>
          <div className="mc-brand-mark">QC</div>
          <div>
            <div className="mc-brand-name">QContract Pro</div>
            <div className="mc-brand-sub">Hợp đồng ĐT</div>
          </div>
        </NavLink>

        <nav className="mc-top-tabs" aria-label="Phân hệ chính">
          {topTabs.map(mod => (
            <button
              key={mod.key}
              type="button"
              className={`mc-top-tab ${activeModule.key === mod.key ? 'active' : ''}`}
              onClick={() => handleSelectTopTab(mod)}
            >
              <Icon name={mod.icon} size={14} />
              <span>{mod.label}</span>
            </button>
          ))}
        </nav>

        <div className="mc-top-right">
          <button type="button" className="mc-top-btn" onClick={() => setCmdOpen(true)} title="Tìm nhanh phân hệ (Ctrl+K)">
            <Icon name="search" size={14} />
            <span>Tìm nhanh</span>
            <span className="mc-kbd">Ctrl+K</span>
          </button>
          <a
            className="mc-top-btn"
            href="https://minisso.onrender.com/customer"
            target="_blank"
            rel="noreferrer"
            title="Mở Cổng Khách hàng MiniSSO"
          >
            <Icon name="qr" size={14} />
            <span>Cổng KH</span>
          </a>
          <button
            type="button"
            className="mc-top-btn"
            onClick={() => setLoginModal(true)}
            title="Chuyển đổi tài khoản vận hành"
          >
            <Icon name="users" size={14} />
            <span>{operator.userCode}</span>
          </button>
        </div>
      </header>

      <div className="mc-body">
        {mobileNavOpen && (
          <div
            className="mobile-nav-backdrop vc-mobile-backdrop"
            onClick={() => setMobileNavOpen(false)}
            aria-hidden="true"
          />
        )}
        <aside className={`mc-sidebar ${sidebarCollapsed ? 'collapsed' : ''} ${mobileNavOpen ? 'mobile-open' : ''}`}>
          <div className="mc-sidebar-head">
            <span className="mc-sidebar-title">Quy trình 4 Tầng · HĐĐT</span>
            <div style={{ display: 'flex', alignItems: 'center', gap: 6 }}>
              <button
                type="button"
                className="mc-collapse-btn"
                onClick={() => setSidebarCollapsed(v => !v)}
                title={sidebarCollapsed ? 'Mở rộng menu trái' : 'Thu gọn menu trái'}
                aria-label={sidebarCollapsed ? 'Mở rộng menu trái' : 'Thu gọn menu trái'}
              >
                {sidebarCollapsed ? '›' : '‹'}
              </button>
              <button
                type="button"
                className="vc-sidebar-close"
                onClick={() => setMobileNavOpen(false)}
                aria-label="Đóng menu"
                style={{ background: '#f1f5f9', color: '#0f172a', border: '1px solid var(--border)' }}
              >
                ✕
              </button>
            </div>
          </div>

          <div className="mc-sidebar-search">
            <input
              placeholder="Lọc chức năng & Master..."
              value={navQuery}
              onChange={e => setNavQuery(e.target.value)}
            />
          </div>

          <nav className="mc-subnav" aria-label="Chức năng phân hệ">
            {tiers.map(tier => {
              const visible = filterItems(tier.items)
              const mVis = filterItems(tier.masterItems || [])
              const showMaster = tier.key === 'tier4' && (masterOpen || Boolean(q) || loc.pathname.startsWith('/catalog/'))
              if (visible.length === 0 && mVis.length === 0) return null
              const isTierActive = activeTabKey === tier.key
              return (
                <div key={tier.key} className={`mc-tier-block ${isTierActive ? 'tier-active' : ''}`}>
                  <div className={`mc-tier-head tier-phase-${tier.phase}`} title={tier.title}>
                    <span className="mc-tier-no">{tier.tierNo}</span>
                    <span className="mc-tier-name">{tier.title.replace(/^Tầng \d+ · /, '')}</span>
                  </div>
                  {visible.map(it => {
                    const active = isLinkMatched(it.to, loc)
                    return (
                      <NavLink
                        key={it.to}
                        to={it.to}
                        end={it.end}
                        title={sidebarCollapsed ? it.label : undefined}
                        onClick={() => setMobileNavOpen(false)}
                        className={() => `mc-sublink ${active ? 'active' : ''}`}
                      >
                        <Icon name={it.icon || 'order'} size={15} />
                        <span className="mc-sublink-label">{it.label}</span>
                        {it.count !== undefined && <span className="nav-badge">{it.count}</span>}
                      </NavLink>
                    )
                  })}
                  {tier.key === 'tier4' && (tier.masterItems?.length || 0) > 0 && (
                    <>
                      <button
                        type="button"
                        className="mc-master-toggle"
                        onClick={() => setMasterOpen(o => !o)}
                        aria-expanded={showMaster}
                      >
                        <span>Danh mục Master ({CATALOG_REGISTRY.length})</span>
                        <span>{showMaster ? '▴' : '▾'}</span>
                      </button>
                      {showMaster && mVis.map(it => (
                        <NavLink
                          key={it.to}
                          to={it.to}
                          title={sidebarCollapsed ? it.label : undefined}
                          onClick={() => setMobileNavOpen(false)}
                          className={({ isActive }) => `mc-sublink ${isActive ? 'active' : ''}`}
                        >
                          <Icon name={it.icon || 'layers'} size={14} />
                          <span className="mc-sublink-label">{it.label}</span>
                        </NavLink>
                      ))}
                    </>
                  )}
                </div>
              )
            })}
          </nav>

          <div className="mc-sidebar-foot">
            <button type="button" onClick={() => { setConsentModal(true); setMobileNavOpen(false) }}>Quyền riêng tư NĐ 13/2023</button>
            <NavLink to="/ESign/CustomerSign" onClick={() => setMobileNavOpen(false)}>Cổng Ký</NavLink>
          </div>
        </aside>

        <div className="mc-main">
          <div className="mc-subbar">
            <div className="breadcrumb">
              <span>{activeBreadcrumb.group}</span>
              <span>/</span>
              <strong>{activeBreadcrumb.page}</strong>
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
              <NavLink to="/contracts?new=1" className="btn ghost sm">+ Lập Hợp đồng</NavLink>
              <NavLink to="/contracts/sign-multi" className="btn sm">
                <Icon name="signature" size={14} />
                <span>Ký nhiều HĐ</span>
              </NavLink>
            </div>
          </div>

          <main className="content-body">
            <Outlet />
          </main>
        </div>
      </div>

      <CommandPalette
        open={cmdOpen}
        onClose={() => setCmdOpen(false)}
        items={commandItems}
        onNavigate={(path) => nav(path)}
      />

      {loginModal && (
        <Modal title="Đăng nhập & Phân quyền ContractCopilot" onClose={() => setLoginModal(false)}>
          {loginMsg && <Flash msg={loginMsg} onClose={() => setLoginMsg(null)} />}
          {operator.authenticated && (
            <div className="flash ok" style={{ marginBottom: 12 }}>
              <span>Đang đăng nhập: <strong>{operator.userName}</strong> ({(operator.roles || []).join(', ')})</span>
              <button type="button" className="btn xs gray" onClick={doSignOut}>Đăng xuất</button>
            </div>
          )}
          <div className="form-grid" style={{ marginBottom: 10 }}>
            <div>
              <label>Tài khoản (UserCode / Email)</label>
              <input placeholder="VD: kinhdoanh@htc.vn" value={loginCode} onChange={e => setLoginCode(e.target.value)} />
            </div>
            <div>
              <label>Mật khẩu</label>
              <input type="password" placeholder="Nhập mật khẩu..." value={loginPwd} onChange={e => setLoginPwd(e.target.value)} />
            </div>
          </div>
          <div style={{ marginBottom: 12 }}>
            <VinaConsentCheckbox
              consentProfileAndLogin={loginTier1}
              consentPreferencesAndAiHistory={loginTier2}
              onChangeTier1={setLoginTier1}
              onChangeTier2={setLoginTier2}
              showError={loginConsentErr}
            />
          </div>
          <div className="toolbar" style={{ justifyContent: 'space-between' }}>
            <div className="row">
              <button type="button" className="btn xs ghost" onClick={() => { setLoginCode('admin@htc.vn'); setLoginPwd('Admin@123') }}>Admin</button>
              <button type="button" className="btn xs ghost" onClick={() => { setLoginCode('phapche@htc.vn'); setLoginPwd('User@123') }}>Pháp chế</button>
              <button type="button" className="btn xs ghost" onClick={() => { setLoginCode('kinhdoanh@htc.vn'); setLoginPwd('User@123') }}>Kinh doanh B2B</button>
            </div>
            <button type="button" className="btn sm" disabled={loginBusy || !loginTier1} onClick={() => doSignIn(null)}>
              {loginBusy ? 'Đang xác thực...' : 'Đăng nhập'}
            </button>
          </div>
          <div className="muted" style={{ fontSize: 12, marginBottom: 8 }}>
            Demo: <span className="mono">admin@htc.vn</span> / <span className="mono">Admin@123</span> · <span className="mono">phapche@htc.vn</span> hoặc <span className="mono">kinhdoanh@htc.vn</span> / <span className="mono">User@123</span>
          </div>
          <div className="table-wrap" style={{ maxHeight: 220, overflowY: 'auto' }}>
            <table>
              <thead><tr><th>Mã tài khoản</th><th>Họ tên</th><th>Phòng ban</th><th>Loại</th><th></th></tr></thead>
              <tbody>
                {sysUsers.map(u => (
                  <tr key={u.id} className="clickable" onClick={() => {
                    const pwd = u.userCode.toLowerCase().includes('admin') ? 'Admin@123' : 'User@123'
                    setLoginCode(u.userCode)
                    setLoginPwd(pwd)
                  }}>
                    <td className="mono">{u.userCode}</td>
                    <td><b>{u.userName}</b></td>
                    <td>{u.departmentName || u.eMail || '—'}</td>
                    <td>{u.userType}</td>
                    <td><button type="button" className="btn xs">Điền</button></td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </Modal>
      )}

      {consentModal && (
        <Modal
          title="Quyền riêng tư & Đồng thuận Dữ liệu (NĐ 13/2023)"
          onClose={() => setConsentModal(false)}
          footer={
            <>
              <button type="button" className="btn gray" onClick={() => setConsentModal(false)}>Đóng</button>
              <button type="submit" form="mc-consent-form" className="btn" disabled={consentBusy || !consentTier1}>
                {consentBusy ? 'Đang lưu...' : 'Lưu xác nhận'}
              </button>
            </>
          }
        >
          <form id="mc-consent-form" onSubmit={saveStandaloneConsent}>
            {consentMsg && <Flash msg={consentMsg} onClose={() => setConsentMsg(null)} />}
            <div className="form-grid" style={{ marginBottom: 10 }}>
              <div><label>Họ và tên *</label><input value={consentName} onChange={e => setConsentName(e.target.value)} required /></div>
              <div><label>Email *</label><input type="email" value={consentEmail} onChange={e => setConsentEmail(e.target.value)} required /></div>
            </div>
            <VinaConsentCheckbox
              consentProfileAndLogin={consentTier1}
              consentPreferencesAndAiHistory={consentTier2}
              onChangeTier1={setConsentTier1}
              onChangeTier2={setConsentTier2}
              showError={!consentTier1}
            />
          </form>
        </Modal>
      )}

      <VinaCopilotDrawer
        key={operator?.authenticated ? operator.userCode : 'guest'}
        botName="ContractCopilot"
        roleLabel={operator?.authenticated ? (operator.roles?.join(', ') || 'Kinh doanh B2B') : 'Guest (Đăng nhập để soạn HĐ)'}
        providerLabel="Gemini 3.5 Flash"
        onActionConfirmed={() => window.dispatchEvent(new CustomEvent('vinacore:refresh'))}
        welcomeMessage="Xin chào! Tôi là ContractCopilot — trợ lý Pháp chế & Kinh doanh B2B của QContract Pro. Bạn có thể xem mẫu HĐDV, kiểm tra hợp đồng sắp hết hạn, theo dõi trạng thái ký số hoặc tạo dự thảo hợp đồng dịch vụ (qua Thẻ Xác Nhận)."
        suggestedPrompts={[
          'Xem danh sách mẫu HĐDV chuẩn và doanh nghiệp',
          'Danh sách hợp đồng sắp hết hạn trong 90 ngày',
          'Kiểm tra trạng thái ký các bên hợp đồng',
          'Tạo hợp đồng dịch vụ nháp trị giá 50.000.000 đ'
        ]}
      />
    </div>
  )
}

/**
 * Định tuyến toàn bộ phân hệ của QContract eSign Pro.
 * @returns {JSX.Element}
 */
export default function App() {
  return (
    <Routes>
      <Route path="/ESign/CustomerSign" element={<CustomerSignPublicPage />} />
      <Route path="/esign/customersign" element={<CustomerSignPublicPage />} />
      <Route path="/ESign/Success" element={<ESignSuccessPublicPage />} />
      <Route path="/esign/success" element={<ESignSuccessPublicPage />} />
      <Route element={<Shell />}>
        <Route path="/" element={<DashboardPage />} />
        <Route path="/contracts" element={<ContractsPage />} />
        <Route path="/governance" element={<ContractGovernancePage />} />
        <Route path="/contracts/create-multi" element={<CreateMultiPage />} />
        <Route path="/contracts/sign-multi" element={<SignMultiPage />} />
        <Route path="/contract-parties" element={<ContractPartiesPage />} />
        <Route path="/temp-contracts" element={<TempContractsPage />} />
        <Route path="/service-templates" element={<ContractTemplatesLibraryPage />} />
        <Route path="/pdf-templates" element={<PdfTemplatesPage />} />
        <Route path="/esign-portal" element={<ESignPortalPage />} />
        <Route path="/document-vault" element={<DocumentVaultPage />} />
        <Route path="/esign-workbench" element={<ESignWorkbenchPage />} />
        <Route path="/customers" element={<CustomersPage />} />
        <Route path="/products" element={<ProductsPage />} />
        <Route path="/org-branches" element={<OrgAndUsersPage />} />
        <Route path="/network-provisioning" element={<NetworkProvisioningPage />} />
        <Route path="/system-ops" element={<SystemAccessPage />} />
        <Route path="/surveys" element={<SurveysAndContentPage />} />
        <Route path="/reports" element={<ReportsHubPage />} />
        <Route path="/screens-1-1" element={<ScreensLauncherPage />} />
        <Route path="/catalog/:moduleId" element={<GenericModulePage />} />
        <Route path="*" element={<DashboardPage />} />
      </Route>
    </Routes>
  )
}
