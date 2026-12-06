/**
 * App.jsx — Khung ứng dụng QContract eSign Pro (Enterprise Legal Sign Shell).
 * Bao gồm Sidebar phân nhóm có icon SVG, Topbar cố định kèm Breadcrumb,
 * Hộp tìm nhanh toàn cục Ctrl+K (CommandPalette) và quản lý phiên đăng nhập.
 */
import React, { useEffect, useMemo, useState } from 'react'
import { NavLink, Outlet, Route, Routes, useLocation, useNavigate } from 'react-router-dom'
import { api } from './api'
import { CATALOG_REGISTRY } from './data/catalogRegistry'
import { REPORTS_CATALOG } from './data/reportsCatalog'
import { CommandPalette, Icon } from './components/EnterprisePrimitives'
import { Flash, Modal } from './components/UiKit'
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

const CORE_GROUPS = [
  {
    key: 'contracts',
    title: 'Nghiệp vụ Hợp đồng',
    items: [
      { to: '/', label: 'Tổng quan điều hành', icon: 'dashboard', end: true },
      { to: '/contracts', label: 'Quản lý Hợp đồng', icon: 'order' },
      { to: '/contracts/create-multi', label: 'Lập hợp đồng hàng loạt', icon: 'layers' },
      { to: '/contracts/sign-multi', label: 'Ký & Gửi hàng loạt', icon: 'signature' },
      { to: '/contract-parties', label: 'Các bên & Người ký', icon: 'users' },
      { to: '/temp-contracts', label: 'Mẫu hợp đồng chuẩn', icon: 'fileCheck' },
      { to: '/pdf-templates', label: 'Khung chữ ký PDF & Tham số', icon: 'wrench' },
      { to: '/esign-portal', label: 'Cổng ký Đối tác & QR', icon: 'qr' },
      { to: '/document-vault', label: 'Kho tài liệu (CKFinder)', icon: 'folder' },
      { to: '/esign-workbench', label: 'Kiểm thử & Tiến trình ký', icon: 'activity' },
      { to: '/reports', label: 'Trung tâm Báo cáo & CSV', icon: 'chart', count: REPORTS_CATALOG.length },
    ]
  },
  {
    key: 'business',
    title: 'Đối tác, Hàng hóa & Hệ thống',
    items: [
      { to: '/customers', label: 'Đối tác & Khách hàng', icon: 'users' },
      { to: '/products', label: 'Hàng hóa & Định mức BOM', icon: 'warehouse' },
      { to: '/org-branches', label: 'Chi nhánh & Chứng thư số', icon: 'shield' },
      { to: '/system-ops', label: 'Kênh gửi · Phân quyền · License', icon: 'settings' },
      { to: '/surveys', label: 'Khảo sát đại lý & Mẫu Email', icon: 'finance' },
    ]
  }
]

const GROUP_ICONS = {
  'Danh mục Hợp đồng & Kênh gửi': 'layers',
  'Danh mục LoadData (Địa chính & KH)': 'folder',
  'Hàng hóa, Đối tác & Đơn hàng': 'warehouse',
  'Hệ thống & Phân quyền': 'shield',
}

/**
 * Khung giao diện chính gồm Sidebar, Topbar, Command Palette (Ctrl+K) và vùng nội dung.
 * @returns {JSX.Element}
 */
function Shell() {
  const [navQuery, setNavQuery] = useState('')
  const [cmdOpen, setCmdOpen] = useState(false)
  const [openGroups, setOpenGroups] = useState({
    contracts: true,
    business: true,
    'Danh mục Hợp đồng & Kênh gửi': true,
    'Danh mục LoadData (Địa chính & KH)': false,
    'Hàng hóa, Đối tác & Đơn hàng': false,
    'Hệ thống & Phân quyền': false,
  })
  const [operator, setOperator] = useState(() => {
    try {
      return JSON.parse(localStorage.getItem('mc_operator') || 'null') || { userCode: 'ADMIN', userName: 'Quản trị viên' }
    } catch { return { userCode: 'ADMIN', userName: 'Quản trị viên' } }
  })
  const [loginModal, setLoginModal] = useState(false)
  const [sysUsers, setSysUsers] = useState([])
  const [loginCode, setLoginCode] = useState('')
  const [loginMsg, setLoginMsg] = useState(null)
  const loc = useLocation()
  const nav = useNavigate()

  useEffect(() => {
    const onKeyDown = (e) => {
      if ((e.ctrlKey || e.metaKey) && e.key.toLowerCase() === 'k') {
        e.preventDefault()
        setCmdOpen(v => !v)
      } else if (e.key === 'Escape') {
        setCmdOpen(false)
      }
    }
    window.addEventListener('keydown', onKeyDown)
    return () => window.removeEventListener('keydown', onKeyDown)
  }, [])

  useEffect(() => {
    if (loginModal) {
      api.users({ page: 0, pageSize: 50 }).then(r => setSysUsers(r.items || [])).catch(() => {})
    }
  }, [loginModal])

  const dynamicGroups = useMemo(() => {
    const map = new Map()
    for (const m of CATALOG_REGISTRY) {
      if (!map.has(m.group)) map.set(m.group, [])
      map.get(m.group).push(m)
    }
    return Array.from(map.entries()).map(([title, items]) => ({
      key: title,
      title,
      items: items.map(m => ({ to: `/catalog/${m.id}`, label: m.title, sub: m.code, icon: GROUP_ICONS[title] || 'layers' }))
    }))
  }, [])

  const allGroups = useMemo(() => [...CORE_GROUPS, ...dynamicGroups], [dynamicGroups])

  const commandItems = useMemo(() => {
    const list = []
    for (const g of allGroups) {
      for (const it of g.items) {
        list.push({ label: it.label, group: g.title, path: it.to })
      }
    }
    return list
  }, [allGroups])

  const activeBreadcrumb = useMemo(() => {
    for (const g of allGroups) {
      for (const it of g.items) {
        if (it.to === loc.pathname) return { group: g.title, page: it.label }
      }
    }
    return { group: 'QContract eSign Pro', page: 'Chi tiết phân hệ' }
  }, [allGroups, loc.pathname])

  const q = navQuery.trim().toLowerCase()
  const filterItems = (items) => {
    if (!q) return items
    return items.filter(it => it.label.toLowerCase().includes(q) || (it.sub || '').toLowerCase().includes(q) || it.to.toLowerCase().includes(q))
  }

  const toggleGroup = (k) => setOpenGroups(p => ({ ...p, [k]: !p[k] }))

  const doSignIn = (u) => {
    const next = { userCode: u.userCode, userName: u.userName || u.userCode, eMail: u.eMail }
    setOperator(next)
    localStorage.setItem('mc_operator', JSON.stringify(next))
    setLoginModal(false)
  }

  return (
    <div className="app-shell">
      <aside className="sidebar">
        <div className="sidebar-brand">
          <div className="brand-mark">QC</div>
          <div className="brand-info">
            <div className="brand-title">QContract eSign Pro</div>
            <div className="brand-sub">Hợp đồng điện tử doanh nghiệp</div>
          </div>
        </div>
        <div className="sidebar-search">
          <input
            placeholder="Tìm nhanh chức năng..."
            value={navQuery}
            onChange={e => setNavQuery(e.target.value)}
          />
        </div>
        <nav className="sidebar-nav">
          {allGroups.map(g => {
            const visible = filterItems(g.items)
            if (visible.length === 0) return null
            const isOpen = q ? true : Boolean(openGroups[g.key])
            return (
              <div key={g.key} className="nav-group">
                <button type="button" className="nav-group-btn" onClick={() => toggleGroup(g.key)}>
                  <span>{g.title}</span>
                  <span>{isOpen ? '▾' : '▸'} {visible.length}</span>
                </button>
                {isOpen && visible.map(it => (
                  <NavLink key={it.to} to={it.to} end={it.end} className={({ isActive }) => `nav-link ${isActive ? 'active' : ''}`}>
                    <Icon name={it.icon || 'order'} size={15} />
                    <span style={{ overflow: 'hidden', textOverflow: 'ellipsis', whiteSpace: 'nowrap' }}>{it.label}</span>
                    {it.count !== undefined && <span className="nav-badge">{it.count}</span>}
                  </NavLink>
                ))}
              </div>
            )
          })}
        </nav>
        <div className="sidebar-footer">
          <a href="/Legacy">Giao diện cổ điển</a>
          <button type="button" onClick={() => setLoginModal(true)}>{operator.userCode}</button>
        </div>
      </aside>

      <div className="main-area">
        <header className="topbar">
          <div className="topbar-left">
            <div className="breadcrumb">
              <span>{activeBreadcrumb.group}</span>
              <span>/</span>
              <strong>{activeBreadcrumb.page}</strong>
            </div>
          </div>
          <div className="topbar-right">
            <button type="button" className="cmd-trigger" onClick={() => setCmdOpen(true)}>
              <Icon name="search" size={14} />
              <span>Tìm nhanh phân hệ...</span>
              <span className="kbd">Ctrl+K</span>
            </button>
            <button type="button" className="btn gray sm" onClick={() => setLoginModal(true)}>
              <Icon name="users" size={14} />
              <span>{operator.userName}</span>
            </button>
            <NavLink to="/contracts?new=1" className="btn ghost sm">+ Lập Hợp đồng</NavLink>
            <NavLink to="/contracts/sign-multi" className="btn sm">
              <Icon name="signature" size={14} />
              <span>Ký nhiều HĐ</span>
            </NavLink>
          </div>
        </header>
        <main className="content-body">
          <Outlet />
        </main>
      </div>

      <CommandPalette
        open={cmdOpen}
        onClose={() => setCmdOpen(false)}
        items={commandItems}
        onNavigate={(path) => nav(path)}
      />

      {loginModal && (
        <Modal title="Chuyển đổi phiên người dùng hệ thống" onClose={() => setLoginModal(false)}>
          {loginMsg && <Flash msg={loginMsg} onClose={() => setLoginMsg(null)} />}
          <div className="toolbar">
            <input placeholder="Nhập mã người dùng..." value={loginCode} onChange={e => setLoginCode(e.target.value)} />
            <button type="button" className="btn sm" onClick={() => {
              const found = sysUsers.find(x => x.userCode.toLowerCase() === loginCode.trim().toLowerCase())
              if (found) doSignIn(found)
              else if (loginCode.trim()) doSignIn({ userCode: loginCode.trim().toUpperCase(), userName: loginCode.trim() })
              else setLoginMsg({ ok: false, text: 'Nhập mã người dùng hoặc chọn trong danh sách bên dưới.' })
            }}>Xác nhận</button>
          </div>
          <div className="table-wrap" style={{ maxHeight: 300, overflowY: 'auto' }}>
            <table>
              <thead><tr><th>Mã tài khoản</th><th>Họ tên</th><th>Email</th><th>Vai trò</th><th></th></tr></thead>
              <tbody>
                {sysUsers.map(u => (
                  <tr key={u.id} className="clickable" onClick={() => doSignIn(u)}>
                    <td className="mono">{u.userCode}</td>
                    <td><b>{u.userName}</b></td>
                    <td>{u.eMail || '—'}</td>
                    <td>{u.userType}</td>
                    <td><button type="button" className="btn xs">Chọn</button></td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </Modal>
      )}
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
      <Route element={<Shell />}>
        <Route path="/" element={<DashboardPage />} />
        <Route path="/contracts" element={<ContractsPage />} />
        <Route path="/contracts/create-multi" element={<CreateMultiPage />} />
        <Route path="/contracts/sign-multi" element={<SignMultiPage />} />
        <Route path="/contract-parties" element={<ContractPartiesPage />} />
        <Route path="/temp-contracts" element={<TempContractsPage />} />
        <Route path="/pdf-templates" element={<PdfTemplatesPage />} />
        <Route path="/esign-portal" element={<ESignPortalPage />} />
        <Route path="/document-vault" element={<DocumentVaultPage />} />
        <Route path="/esign-workbench" element={<ESignWorkbenchPage />} />
        <Route path="/customers" element={<CustomersPage />} />
        <Route path="/products" element={<ProductsPage />} />
        <Route path="/org-branches" element={<OrgAndUsersPage />} />
        <Route path="/system-ops" element={<SystemAccessPage />} />
        <Route path="/surveys" element={<SurveysAndContentPage />} />
        <Route path="/reports" element={<ReportsHubPage />} />
        <Route path="/catalog/:moduleId" element={<GenericModulePage />} />
        <Route path="*" element={<DashboardPage />} />
      </Route>
    </Routes>
  )
}
