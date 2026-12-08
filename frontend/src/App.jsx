import { useEffect, useState } from 'react'

const API = import.meta.env.VITE_API_URL || 'http://localhost:5000'
const DEMO = [
  { key: 'guest', ar: 'زائر', en: 'Guest' },
  { key: 'company', ar: 'شركة (عميل)', en: 'Company Client', email: 'company@bountyhub.local', password: 'User@123' },
  { key: 'ahmed', ar: 'طالب / مطوّر', en: 'Student / Developer', email: 'ahmed@bountyhub.local', password: 'User@123' },
  { key: 'sara', ar: 'مهندسة AI', en: 'AI Developer', email: 'sara@bountyhub.local', password: 'User@123' },
  { key: 'admin', ar: 'أدمن', en: 'Admin', email: 'admin@bountyhub.local', password: 'Admin@123' },
]
const T = {
  ar: { problems: 'المشكلات والمكافآت', projects: 'سوق المشاريع الجاهزة', dash: 'لوحتي', admin: 'لوحة الأدمن', escrow: 'التمويل مؤمّن (Escrow Verified)', deadline: 'الموعد النهائي', bounty: 'المكافأة', submit: 'قدّم حلّك (خاص — لا يراه إلا صاحب المشكلة)', standard: 'رخصة استخدام قياسية', exclusive: 'رخصة ملكية حصرية', buy: 'شراء', disclaimer: 'تنبيه النزاهة الأكاديمية: المشاريع المعروضة للبيع مخصّصة للتعلّم والبحث وتسريع بناء منتج تجاري (MVP) — وليست للغش أو الانتحال الأكاديمي.', wallet: 'المحفظة', deposit: 'إيداع', withdraw: 'سحب' },
  en: { problems: 'Bounty Problems', projects: 'Project Marketplace', dash: 'My Dashboard', admin: 'Admin Panel', escrow: 'Escrow Verified', deadline: 'Deadline', bounty: 'Bounty', submit: 'Submit solution (private — visible only to the problem creator)', standard: 'Standard License', exclusive: 'Exclusive License', buy: 'Buy', disclaimer: 'Academic Integrity: projects are sold for learning, research and commercial MVP acceleration — not for academic plagiarism.', wallet: 'Wallet', deposit: 'Deposit', withdraw: 'Withdraw' },
}

async function api(path, token, opts = {}) {
  const r = await fetch(API + path, { ...opts, headers: { 'Content-Type': 'application/json', ...(token ? { Authorization: `Bearer ${token}` } : {}), ...(opts.headers || {}) } })
  const data = await r.json().catch(() => ({}))
  if (!r.ok) throw new Error(data.error || `HTTP ${r.status}`)
  return data
}

export default function App() {
  const [lang, setLang] = useState('ar')
  const [user, setUser] = useState(null) // {token,name,role,...}
  const [tab, setTab] = useState('problems')
  const [problems, setProblems] = useState([])
  const [projects, setProjects] = useState([])
  const [wallet, setWallet] = useState(null)
  const [my, setMy] = useState({ problems: [], subs: [], projects: [], purchases: [] })
  const [pending, setPending] = useState([])
  const [analytics, setAnalytics] = useState(null)
  const [msg, setMsg] = useState(null)
  const [err, setErr] = useState(null)
  const t = T[lang]

  useEffect(() => { document.documentElement.lang = lang; document.documentElement.dir = lang === 'ar' ? 'rtl' : 'ltr' }, [lang])
  const loadPublic = async () => { try { setProblems(await api('/api/problems')); setProjects(await api('/api/projects')) } catch (e) { setErr(e.message) } }
  useEffect(() => { loadPublic() }, [])
  const loadPrivate = async (token) => {
    if (!token) return
    try {
      setWallet(await api('/api/wallet', token))
      setMy({ problems: await api('/api/problems/my', token), subs: await api('/api/submissions/my', token), projects: await api('/api/projects/my', token), purchases: await api('/api/orders/my', token) })
    } catch {}
  }
  useEffect(() => { if (user?.token) loadPrivate(user.token) }, [user])

  const switchRole = async (d) => {
    setErr(null); setMsg(null)
    if (d.key === 'guest') { setUser(null); setTab('problems'); return }
    try { const res = await api('/api/auth/login', null, { method: 'POST', body: JSON.stringify({ email: d.email, password: d.password }) }); setUser(res); setMsg(`${res.name} — ${res.role}`) }
    catch (e) { setErr(e.message) }
  }
  const act = async (fn, okMsg) => { setErr(null); try { await fn(); setMsg(okMsg); await loadPublic(); if (user) await loadPrivate(user.token); if (user?.role === 'Admin') loadAdmin() } catch (e) { setErr(e.message) } }
  const loadAdmin = async () => { if (user?.role !== 'Admin') return; try { setPending(await api('/api/admin/projects/pending', user.token)); setAnalytics(await api('/api/admin/analytics', user.token)) } catch {} }
  useEffect(() => { loadAdmin() }, [user, tab])

  const [pitch, setPitch] = useState({})
  const [amount, setAmount] = useState(1000)
  const [method, setMethod] = useState('VodafoneCash')
  const methods = [['VodafoneCash', 'فودافون كاش Vodafone Cash'], ['InstaPay', 'إنستاباي InstaPay'], ['Card', 'Visa / Mastercard'], ['PayPal', 'PayPal']]

  return (
    <div>
      <header>
        <div><h1>🎯 BountyHub</h1><p>{lang === 'ar' ? 'منصة حل المشكلات بالمكافآت + سوق المشاريع الجاهزة' : 'Bounty Problem-Solving Hub + Ready-Made Project Marketplace'}</p></div>
        <div style={{ display: 'flex', gap: 8 }}>
          <button className="ghost" style={{ color: '#fff' }} onClick={() => setLang(lang === 'ar' ? 'en' : 'ar')}>{lang === 'ar' ? 'English' : 'العربية'}</button>
          <a href={`${API}/swagger`} target="_blank" rel="noreferrer"><button className="ghost" style={{ color: '#fff' }}>Swagger API</button></a>
        </div>
      </header>
      <main>
        <div className="rolebar">
          <strong>{lang === 'ar' ? 'مبدّل الأدوار التجريبي:' : 'Demo Role Switcher:'}</strong>
          {DEMO.map(d => <button key={d.key} className="slate" onClick={() => switchRole(d)}>{lang === 'ar' ? d.ar : d.en}</button>)}
          {user && <span className="badge escrow">{user.name} · {user.role}</span>}
        </div>
        {err && <div className="err">{err}</div>}{msg && <div className="ok">{msg}</div>}
        <div className="tabs">
          {['problems', 'projects', ...(user ? ['dash'] : []), ...(user?.role === 'Admin' ? ['admin'] : [])].map(x => <button key={x} className={tab === x ? 'active' : ''} onClick={() => setTab(x)}>{t[x]}</button>)}
        </div>

        {tab === 'problems' && <div className="grid">{problems.map(p => (
          <div className="card" key={p.id}>
            <h3>{p.title}</h3><div className="muted">{p.creatorName} · {p.category}</div>
            <p>{p.description}</p>
            {p.escrowVerified && <span className="badge escrow">🛡️ {t.escrow}</span>}{' '}
            <span className="badge cat">{p.status}</span>
            <p className="price">{p.bountyAmount} {p.currency}</p>
            <div className="muted">{t.deadline}: {new Date(p.deadline).toLocaleDateString(lang === 'ar' ? 'ar-EG' : 'en-GB')} · {p.submissionsCount} {lang === 'ar' ? 'حل مقدّم' : 'submissions'}</div>
            {user && user.role !== 'Admin' && <>
              <textarea placeholder={t.submit} value={pitch[p.id] || ''} onChange={e => setPitch({ ...pitch, [p.id]: e.target.value })} />
              <button onClick={() => act(() => api(`/api/problems/${p.id}/submissions`, user.token, { method: 'POST', body: JSON.stringify({ pitchText: pitch[p.id] || '' }) }), lang === 'ar' ? 'تم إرسال الحل بسرية' : 'Solution submitted privately')}>{t.submit.split('(')[0]}</button>
            </>}
          </div>))}</div>}

        {tab === 'projects' && <>
          <div className="disclaimer">⚠️ {t.disclaimer}</div>
          <div className="grid">{projects.map(p => (
            <div className="card" key={p.id}>
              <h3>{p.title}</h3><div className="muted">{p.sellerName} · {p.techStack}</div>
              <p>{p.description}</p>
              <div className="muted">🎬 <a href={p.demoVideoUrl} target="_blank" rel="noreferrer">Demo Video</a> · 📄 {p.documentationIncluded ? (lang === 'ar' ? 'توثيق مرفق' : 'Docs included') : '—'} · {p.salesCount} {lang === 'ar' ? 'عملية شراء' : 'sales'}</div>
              <p>{t.standard}: <span className="price">{p.standardPrice} EGP</span><br />{t.exclusive}: <span className="price">{p.exclusivePrice} EGP</span></p>
              {user && <div style={{ display: 'flex', gap: 8 }}>
                <button onClick={() => act(() => api('/api/orders', user.token, { method: 'POST', body: JSON.stringify({ projectId: p.id, licenseType: 'Standard', paymentMethod: method }) }), 'Standard license purchased')}>{t.buy} — {t.standard}</button>
                <button className="slate" onClick={() => act(() => api('/api/orders', user.token, { method: 'POST', body: JSON.stringify({ projectId: p.id, licenseType: 'Exclusive', paymentMethod: method }) }), 'Exclusive license purchased — project removed from sale')}>{t.buy} — {t.exclusive}</button>
              </div>}
            </div>))}</div>
        </>}

        {tab === 'dash' && user && <div>
          {wallet && <div className="card" style={{ marginBottom: 14 }}><h3>💰 {t.wallet}</h3>
            <p>{lang === 'ar' ? 'المتاح' : 'Available'}: <b>{wallet.walletBalance} EGP</b> · {lang === 'ar' ? 'محجوز Escrow' : 'In Escrow'}: <b>{wallet.escrowBalance} EGP</b></p>
            <div style={{ display: 'flex', gap: 8, flexWrap: 'wrap' }}><input type="number" style={{ maxWidth: 140 }} value={amount} onChange={e => setAmount(+e.target.value)} />
              <select style={{ maxWidth: 220 }} value={method} onChange={e => setMethod(e.target.value)}>{methods.map(m => <option key={m[0]} value={m[0]}>{m[1]}</option>)}</select>
              <button onClick={() => act(() => api('/api/wallet/deposit', user.token, { method: 'POST', body: JSON.stringify({ amount, paymentMethod: method }) }), t.deposit + ' ✓')}>{t.deposit}</button>
              <button className="slate" onClick={() => act(() => api('/api/wallet/withdraw', user.token, { method: 'POST', body: JSON.stringify({ amount, paymentMethod: method }) }), t.withdraw + ' ✓')}>{t.withdraw}</button></div>
            <table><thead><tr><th>Type</th><th>Amount</th><th>Method</th><th>Date</th></tr></thead><tbody>{wallet.transactions.map(x => <tr key={x.id}><td>{x.type}</td><td>{x.amount}</td><td>{x.paymentMethod}</td><td>{new Date(x.createdAt).toLocaleString()}</td></tr>)}</tbody></table>
          </div>}
          <div className="grid">
            <div className="card"><h3>{lang === 'ar' ? 'مشكلاتي المنشورة' : 'My Posted Problems'}</h3>{my.problems.map(p => <p key={p.id}>{p.title} — {p.status} {p.escrowVerified ? '🛡️' : ''}</p>)}</div>
            <div className="card"><h3>{lang === 'ar' ? 'حلولّي المقدّمة' : 'My Solutions'}</h3>{my.subs.map(s => <p key={s.id}>{s.pitchText.slice(0, 80)}… — {s.status} 🔒</p>)}</div>
            <div className="card"><h3>{lang === 'ar' ? 'مشاريعي المعروضة' : 'My Listed Projects'}</h3>{my.projects.map(p => <p key={p.id}>{p.title} — {p.status}</p>)}</div>
            <div className="card"><h3>{lang === 'ar' ? 'مشاريع اشتريتها' : 'Purchased Projects'}</h3>{my.purchases.map(o => <p key={o.id}>{o.projectTitle} — {o.licenseType} — {o.amountPaid} EGP</p>)}</div>
          </div>
        </div>}

        {tab === 'admin' && user?.role === 'Admin' && <div>
          {analytics && <div className="card" style={{ marginBottom: 14 }}><h3>📊 Platform Revenue Analytics</h3>
            <p>GMV: <b>{analytics.totalGmv} EGP</b> · Escrow Held: <b>{analytics.escrowHeld} EGP</b> · Net Commissions (15%): <b>{analytics.totalCommissions} EGP</b><br />
            Users: {analytics.usersCount} · Problems: {analytics.problemsCount} · Projects: {analytics.projectsCount} · Orders: {analytics.ordersCount} · Open Disputes: {analytics.openDisputes}</p></div>}
          <h3>{lang === 'ar' ? 'طابور مراجعة الجودة QC' : 'Project QC Queue'}</h3>
          <div className="grid">{pending.map(p => <div className="card" key={p.id}><h3>{p.title}</h3><div className="muted">{p.sellerName} · {p.techStack}</div>
            <p>🎬 <a href={p.demoVideoUrl} target="_blank" rel="noreferrer">Demo Video (required)</a> · 📄 Docs: {p.documentationIncluded ? '✓' : '✗'}</p>
            <div style={{ display: 'flex', gap: 8 }}><button onClick={() => act(() => api(`/api/admin/projects/${p.id}/approve`, user.token, { method: 'PATCH' }), 'Approved ✓')}>Approve</button>
            <button className="slate" onClick={() => act(() => api(`/api/admin/projects/${p.id}/reject`, user.token, { method: 'PATCH', body: JSON.stringify({ approve: false, notes: 'QC rejected' }) }), 'Rejected')}>Reject</button></div></div>)}</div>
        </div>}
      </main>
    </div>
  )
}
