import React, { useEffect, useMemo, useState } from 'react'
import { NavLink, Outlet, Route, Routes, useLocation } from 'react-router-dom'
import { api } from './api'
import { CATALOG_REGISTRY } from './data/catalogRegistry'
import { REPORTS_CATALOG } from './data/reportsCatalog'
import { Flash, Modal } from './components/UiKit'
import DashboardPage from './pages/DashboardPage'
import ContractsPage from './pages/ContractsPage'
import CreateMultiPage from './pages/CreateMultiPage'
import SignMultiPage from './pages/SignMultiPage'
import ContractPartiesPage from './pages/ContractPartiesPage'
import TempContractsPage from './pages/TempContractsPage'
import PdfTemplatesPage from './pages/PdfTemplatesPage'
import ESignPortalPage from './pages/ESignPortalPage'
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
    title: '1. Nghiệp vụ Hợp đồng (QContract)',
    items: [
      { to: '/', label: 'Tổng quan Hợp đồng', end: true },
      { to: '/contracts', label: 'Quản lý Hợp đồng (Đa dòng)' },
      { to: '/contracts/create-multi', label: 'Tạo HĐ hàng loạt (Batch)' },
      { to: '/contracts/sign-multi', label: 'Ký & Gửi nhiều HĐ' },
      { to: '/contract-parties', label: 'Các bên & Người ký' },
      { to: '/temp-contracts', label: 'Mẫu hợp đồng (TempContract)' },
      { to: '/pdf-templates', label: 'Template Ô ký PDF & Tham số' },
      { to: '/esign-portal', label: 'Cổng ký Đối tác & OTP/QR' },
      { to: '/reports', label: 'Trung tâm Báo cáo & CSV', count: REPORTS_CATALOG.length },
    ]
  },
  {
    key: 'business',
    title: '2. Đối tác, Hàng hóa & Hệ thống',
    items: [
      { to: '/customers', label: 'Đối tác & Khách hàng' },
      { to: '/products', label: 'Hàng hóa & BOM' },
      { to: '/org-branches', label: 'Chi nhánh & Chứng thư số' },
      { to: '/system-ops', label: 'Kênh gửi · Phân quyền · License' },
      { to: '/surveys', label: 'Khảo sát Idealer & Mẫu Email' },
    ]
  }
]

function Shell() {
  const [navQuery, setNavQuery] = useState('')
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
      items: items.map(m => ({ to: `/catalog/${m.id}`, label: m.title, sub: m.code }))
    }))
  }, [])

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
          <h1>MiniContract</h1>
          <span>React SPA</span>
        </div>
        <div className="sidebar-search">
          <input
            placeholder="Tìm nhanh màn nghiệp vụ..."
            value={navQuery}
            onChange={e => setNavQuery(e.target.value)}
          />
        </div>
        <nav className="sidebar-nav">
          {[...CORE_GROUPS, ...dynamicGroups].map(g => {
            const visible = filterItems(g.items)
            if (visible.length === 0) return null
            const isOpen = q ? true : Boolean(openGroups[g.key])
            return (
              <div key={g.key}>
                <div className="nav-group-title" onClick={() => toggleGroup(g.key)}>
                  <span>{g.title}</span>
                  <span>{isOpen ? '▾' : '▸'} {visible.length}</span>
                </div>
                {isOpen && visible.map(it => (
                  <NavLink key={it.to} to={it.to} end={it.end} className={({ isActive }) => `nav-link ${isActive ? 'active' : ''}`}>
                    <span style={{ overflow: 'hidden', textOverflow: 'ellipsis', whiteSpace: 'nowrap' }}>{it.label}</span>
                    {it.count !== undefined && <span className="cnt">{it.count}</span>}
                  </NavLink>
                ))}
              </div>
            )
          })}
        </nav>
        <div className="sidebar-footer">
          <a href="/Legacy">Chế độ Razor cũ</a>
          <button type="button" onClick={() => setLoginModal(true)}>Tài khoản ({operator.userCode})</button>
        </div>
      </aside>

      <div className="main-col">
        <header className="topbar">
          <div className="topbar-title">
            <span>Hệ thống Hợp đồng điện tử MiniContract (QContract)</span>
            <span className="pill">{loc.pathname}</span>
          </div>
          <div className="topbar-actions">
            <button type="button" className="btn gray sm" onClick={() => setLoginModal(true)}>
              {operator.userName} ({operator.userCode})
            </button>
            <NavLink to="/contracts?new=1" className="btn ghost sm">+ Lập Hợp đồng</NavLink>
            <NavLink to="/contracts/sign-multi" className="btn ghost sm">Ký nhiều HĐ</NavLink>
            <NavLink to="/reports" className="btn sm">{REPORTS_CATALOG.length} Báo cáo</NavLink>
          </div>
        </header>
        <main className="content">
          <Outlet />
        </main>
      </div>

      {loginModal && (
        <Modal title="Đăng nhập / Chuyển phiên người dùng (Sys_User)" onClose={() => setLoginModal(false)}>
          {loginMsg && <Flash msg={loginMsg} onClose={() => setLoginMsg(null)} />}
          <div className="toolbar">
            <input placeholder="Nhập UserCode..." value={loginCode} onChange={e => setLoginCode(e.target.value)} />
            <button type="button" className="btn sm" onClick={() => {
              const found = sysUsers.find(x => x.userCode.toLowerCase() === loginCode.trim().toLowerCase())
              if (found) doSignIn(found)
              else if (loginCode.trim()) doSignIn({ userCode: loginCode.trim().toUpperCase(), userName: loginCode.trim() })
              else setLoginMsg({ ok: false, text: 'Nhập UserCode hoặc chọn bên dưới.' })
            }}>Đăng nhập</button>
          </div>
          <div className="table-wrap" style={{ maxHeight: 300, overflowY: 'auto' }}>
            <table>
              <thead><tr><th>UserCode</th><th>Họ tên</th><th>Email</th><th>Loại</th><th></th></tr></thead>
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
