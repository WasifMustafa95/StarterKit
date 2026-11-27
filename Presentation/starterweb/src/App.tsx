import { useEffect, useRef, useState } from 'react'
import type { FormEvent, InputHTMLAttributes } from 'react'
import { ApiError, messageFor, request } from './lib/api'
import { forgetSession, protectedRequest, restoreSession, signIn, signOut, useAuth } from './lib/auth'
import { navigate, usePath } from './lib/navigation'
import './App.css'

type AuthMode = 'login' | 'register' | 'forgot-password' | 'verify-code' | 'reset-password'
type ResetContext = { email: string; code: string }
const titles: Record<AuthMode, string> = {
  login: 'Welcome back.', register: 'Make yourself at home.', 'forgot-password': 'Let’s get you back in.',
  'verify-code': 'Check your inbox.', 'reset-password': 'A fresh start.',
}

function Brand() {
  return <a className="brand" href="#/" aria-label="StarterKit home"><span className="brand-mark" aria-hidden="true"><i /><i /></span>StarterKit<span className="brand-dot">.</span></a>
}

function Arrow({ diagonal = false }: { diagonal?: boolean }) { return <span aria-hidden="true">{diagonal ? '↗' : '→'}</span> }

function Redirect({ to }: { to: string }) {
  useEffect(() => { navigate(to) }, [to])
  return <div className="loading-state" role="status">One moment…</div>
}

function Landing() {
  const auth = useAuth()
  const destination = auth.session ? '/app' : '/register'
  return <>
    <section className="hero wrap">
      <div className="hero-copy">
        <p className="eyebrow"><span className="small-line" /> A GOOD PLACE TO BEGIN</p>
        <h1>Your next chapter<br />starts <span className="serif-word">here.</span></h1>
        <p className="hero-description">A simple space to sign in, pick up where you left off, and make it your own. A little less friction. A lot more possibility.</p>
        <div className="hero-actions"><a className="button primary" href={`#${destination}`}>{auth.session ? 'Open your workspace' : 'Get started'} <Arrow /></a><a className="text-link" href={auth.session ? '#/app' : '#/login'}>{auth.session ? 'Your account' : 'I already have an account'} <Arrow /></a></div>
        <div className="hero-footnote"><span className="check-dot">✓</span> Your account. Your space. Ready when you are.</div>
      </div>
      <div className="hero-art" aria-label="An illustrative preview of your account workspace" role="img">
        <div className="art-orbit orbit-one" /><div className="art-orbit orbit-two" />
        <div className="workspace-preview">
          <div className="preview-bar"><span className="window-dots"><i /><i /><i /></span><span>YOUR WORKSPACE</span><span className="preview-badge">PREVIEW</span></div>
          <div className="preview-body"><div className="preview-sidebar"><span className="mini-mark">S<span>.</span></span><span className="sidebar-active">⌂</span><span>☷</span><span>⚙</span><i /></div>
            <div className="preview-content"><p className="preview-overline">A NEW BEGINNING</p><h2>Welcome to<br />your own little corner.</h2><p>There’s room for what comes next.</p><div className="preview-profile"><div className="avatar">Y</div><div><strong>Your name</strong><span>Your account, all in one place.</span></div><span className="profile-check">✓</span></div><div className="preview-bottom"><span className="status-dot" /> A simple place to start <span>↗</span></div></div>
          </div>
        </div>
        <div className="floating-note"><span className="note-icon">✦</span><div><strong>Make it yours.</strong><span>One small step. A new possibility.</span></div></div>
        <span className="art-caption">LESS SETUP. MORE WHAT’S NEXT.</span>
      </div>
    </section>
    <section className="principles wrap" id="features" aria-labelledby="features-title">
      <div className="section-intro"><p className="eyebrow">THOUGHTFULLY SIMPLE</p><h2 id="features-title">The essentials.<br /><span className="muted">With room to grow.</span></h2><p>A familiar foundation that gets out of your way.</p></div>
      <div className="principle"><span className="feature-number">01 /</span><h3>A familiar welcome.</h3><p>Sign in, create an account, or reset your password. Clear steps, without the guesswork.</p><a href="#/register">Create your account <Arrow /></a></div>
      <div className="principle"><span className="feature-number">02 /</span><h3>Pick up where you left off.</h3><p>Your session is remembered, so coming back feels as simple as getting started.</p><a href="#/login">Welcome back <Arrow /></a></div>
      <div className="principle"><span className="feature-number">03 /</span><h3>A space for your next idea.</h3><p>A clean starting point. Shape the experience around whatever you’re building next.</p><a href={`#${destination}`}>Find your starting point <Arrow /></a></div>
    </section>
    <section className="closing wrap"><span className="closing-spark" aria-hidden="true">✳</span><div><p className="eyebrow">WHENEVER YOU’RE READY</p><h2>Something good starts with a hello.</h2></div><a className="button primary" href={`#${destination}`}>{auth.session ? 'Open workspace' : 'Let’s get started'} <Arrow diagonal /></a></section>
  </>
}

interface FieldProps extends InputHTMLAttributes<HTMLInputElement> { label: string; error?: string[]; hint?: string }
function Field({ label, error, hint, type = 'text', name, ...props }: FieldProps) {
  const [show, setShow] = useState(false)
  const id = `field-${name}`
  return <div className="field"><label htmlFor={id}>{label}</label><div className="input-wrap"><input {...props} name={name} id={id} type={type === 'password' && show ? 'text' : type} aria-invalid={Boolean(error?.length)} aria-describedby={error?.length ? `${id}-error` : hint ? `${id}-hint` : undefined} />{type === 'password' && <button type="button" className="password-toggle" aria-label={`${show ? 'Hide' : 'Show'} ${label.toLowerCase()}`} aria-pressed={show} onClick={() => setShow(!show)}>{show ? 'Hide' : 'Show'}</button>}</div>{hint && !error?.length && <small id={`${id}-hint`}>{hint}</small>}{error?.length ? <span className="field-error" id={`${id}-error`}>{error.join(' ')}</span> : null}</div>
}

function AuthScreen({ mode, reset, setReset, notify }: { mode: AuthMode; reset: ResetContext; setReset: (value: ResetContext) => void; notify: (message: string) => void }) {
  const [values, setValues] = useState({ email: reset.email, code: reset.code, username: '', usernameOrEmail: '', password: '', confirmPassword: '' })
  const [errors, setErrors] = useState<Record<string, string[]>>({})
  const [error, setError] = useState('')
  const [busy, setBusy] = useState(false)
  const [resendUntil, setResendUntil] = useState(() => mode === 'verify-code' && reset.email ? Date.now() + 60_000 : 0)
  const [now, setNow] = useState(Date.now)
  const alive = useRef(true)
  const submitting = useRef(false)
  useEffect(() => { alive.current = true; return () => { alive.current = false } }, [])
  // Each form consumes its recovery context; leaving it discards the code.
  useEffect(() => { setReset({ email: '', code: '' }) }, [setReset])
  useEffect(() => {
    if (!resendUntil) return
    const timer = window.setInterval(() => {
      const current = Date.now()
      setNow(current)
      if (current >= resendUntil) window.clearInterval(timer)
    }, 1000)
    return () => window.clearInterval(timer)
  }, [resendUntil])
  const descriptions: Record<AuthMode, string> = {
    login: 'Your space is right where you left it.', register: 'A few details, and you’re ready for what’s next.',
    'forgot-password': 'Enter your email and we’ll send a six-digit reset code if your account is registered.',
    'verify-code': 'Enter the six-digit code sent to your email. It’s valid for 10 minutes.',
    'reset-password': 'Choose a new password that’s just for this account.',
  }
  const field = (name: keyof typeof values, label: string, props: InputHTMLAttributes<HTMLInputElement> = {}) => <Field key={name} name={name} label={label} value={values[name]} error={errors[name.toLowerCase()]} required onChange={event => { setValues(current => ({ ...current, [name]: event.target.value })); setErrors(current => ({ ...current, [name.toLowerCase()]: [] })) }} {...props} />

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    if (submitting.current) return
    if ((mode === 'register' || mode === 'reset-password') && values.password !== values.confirmPassword) { setErrors({ confirmpassword: ['The passwords don’t match.'] }); return }
    submitting.current = true; setBusy(true); setError(''); setErrors({}); notify('')
    try {
      if (mode === 'login') { await signIn(values.usernameOrEmail.trim(), values.password); if (alive.current) navigate('/app') }
      if (mode === 'register') {
        await request('/api/Auth/CreateUser', { method: 'POST', body: JSON.stringify({ username: values.username.trim(), email: values.email.trim(), password: values.password }) })
        if (alive.current) { notify('Your account is ready. Sign in to get started.'); navigate('/login') }
      }
      if (mode === 'forgot-password') {
        await request('/api/Auth/ForgotPassword', { method: 'POST', body: JSON.stringify({ email: values.email.trim() }) })
        if (alive.current) { setReset({ email: values.email.trim(), code: '' }); navigate('/verify-code') }
      }
      if (mode === 'verify-code') {
        await request('/api/Auth/VerifyResetCode', { method: 'POST', body: JSON.stringify({ email: values.email.trim(), code: values.code }) })
        if (alive.current) { setReset({ email: values.email.trim(), code: values.code }); navigate('/reset-password') }
      }
      if (mode === 'reset-password') {
        await request('/api/Auth/ResetPassword', { method: 'POST', body: JSON.stringify({ email: values.email.trim(), code: values.code, newPassword: values.password }) })
        forgetSession()
        if (alive.current) { setReset({ email: '', code: '' }); notify('Password updated. Sign in with your new password.'); navigate('/login') }
      }
    } catch (failure) {
      if (alive.current) {
        if (failure instanceof ApiError) {
          const next = { ...failure.errors }
          if (next.newpassword) { next.password = next.newpassword; delete next.newpassword }
          setErrors(next)
        }
        setError(messageFor(failure))
      }
    } finally { submitting.current = false; if (alive.current) setBusy(false) }
  }

  async function resend() {
    if (busy || Date.now() < resendUntil) return
    if (!values.email.trim()) { setErrors({ email: ['Enter your email address first.'] }); return }
    setBusy(true); setError('')
    try {
      await request('/api/Auth/ForgotPassword', { method: 'POST', body: JSON.stringify({ email: values.email.trim() }) })
      if (alive.current) { setResendUntil(Date.now() + 60_000); notify('If your email is registered, a new code is on its way.') }
    } catch (failure) { if (alive.current) setError(messageFor(failure)) }
    finally { if (alive.current) setBusy(false) }
  }

  return <section className="auth-layout wrap">
    <aside className="auth-story"><p className="eyebrow">YOUR NEXT CHAPTER</p><h2>Good things<br />start with a<br /><span className="serif-word">simple hello.</span></h2><div className="story-line" /><p>A familiar welcome.<br />A space to make your own.</p><span className="story-spark" aria-hidden="true">✳</span></aside>
    <div className="auth-form-area"><a className="back-link" href="#/">← Back to home</a><p className="eyebrow">{mode === 'register' ? 'LET’S GET STARTED' : mode === 'login' ? 'NICE TO SEE YOU' : 'ACCOUNT RECOVERY'}</p><h1>{titles[mode]}</h1><p className="auth-description">{descriptions[mode]}</p>
      {error && <div className="notice error-notice" role="alert">{error}</div>}
      <form onSubmit={submit} aria-busy={busy}>
        {mode === 'login' && field('usernameOrEmail', 'Username or email', { autoComplete: 'username', maxLength: 254, autoFocus: true })}
        {mode === 'register' && field('username', 'Username', { autoComplete: 'username', minLength: 3, maxLength: 50, pattern: '[a-zA-Z0-9._\\-]+', autoFocus: true })}
        {mode !== 'login' && field('email', 'Email address', { type: 'email', autoComplete: 'email', maxLength: 254, autoFocus: mode === 'forgot-password' })}
        {(mode === 'verify-code' || mode === 'reset-password') && field('code', 'Reset code', { inputMode: 'numeric', pattern: '[0-9]{6}', minLength: 6, maxLength: 6, autoComplete: 'one-time-code' })}
        {(mode === 'login' || mode === 'register' || mode === 'reset-password') && field('password', mode === 'reset-password' ? 'New password' : 'Password', { type: 'password', autoComplete: mode === 'login' ? 'current-password' : 'new-password', minLength: mode === 'login' ? 1 : 12, maxLength: 128 })}
        {(mode === 'register' || mode === 'reset-password') && <p className="password-hint">Use at least 12 characters. Spaces are welcome.</p>}
        {(mode === 'register' || mode === 'reset-password') && field('confirmPassword', 'Confirm password', { type: 'password', autoComplete: 'new-password', maxLength: 128 })}
        {mode === 'login' && <a className="forgot-link" href="#/forgot-password">Forgot your password?</a>}
        <button className="button primary full-width" disabled={busy} type="submit">{busy ? 'One moment…' : { login: 'Sign in', register: 'Create account', 'forgot-password': 'Send reset code', 'verify-code': 'Verify code', 'reset-password': 'Update password' }[mode]}{!busy && <Arrow />}</button>
      </form>
      {mode === 'login' ? <p className="form-footer">New around here? <a href="#/register">Create an account</a></p> : mode === 'register' ? <p className="form-footer">Already have an account? <a href="#/login">Sign in</a></p> : <p className="form-footer">Remember your password? <a href="#/login">Back to sign in</a></p>}
      {mode === 'verify-code' && <button className="text-link resend-link" type="button" disabled={busy || now < resendUntil} onClick={() => void resend()}>{now < resendUntil ? `Resend available in ${Math.ceil((resendUntil - now) / 1000)}s` : 'Didn’t receive a code? Resend'}</button>}
    </div>
  </section>
}

function Workspace() {
  const auth = useAuth()
  const [status, setStatus] = useState('Checking your session…')
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState('')
  useEffect(() => {
    let alive = true
    void protectedRequest('/api/BrowserAuth/Session').then(() => { if (alive) setStatus('Connected and ready') }).catch(failure => { if (alive) { setStatus('Connection needs attention'); setError(messageFor(failure)) } })
    return () => { alive = false }
  }, [auth.session?.sessionId])
  async function logout() {
    setBusy(true); setError('')
    try { await signOut(); navigate('/') } catch (failure) { setError(messageFor(failure)) }
    finally { setBusy(false) }
  }
  return <section className="account-page wrap"><div className="account-heading"><p className="eyebrow">YOUR WORKSPACE</p><h1>Welcome back,<br /><span className="serif-word">{auth.session?.userName}.</span></h1><p>A little space to call your own. You’re ready for what comes next.</p></div>{error && <div className="notice error-notice" role="alert">{error}</div>}<div className="account-grid"><div className="account-card"><div className="avatar large">{auth.session?.userName.charAt(0).toUpperCase()}</div><h2>Your account</h2><dl><div><dt>Username</dt><dd>{auth.session?.userName}</dd></div><div><dt>Account type</dt><dd>{auth.session?.userRole === 1 ? 'Administrator' : 'Member'}</dd></div></dl><p className="account-status"><span className="status-dot" />{status}</p></div><div className="account-card account-actions"><span className="feature-number">A FEW USEFUL THINGS</span><h2>Make yourself<br />at home.</h2><a className="account-action" href="#/forgot-password">Reset your password <Arrow /></a><a className="account-action" href="#/">Back to the home page <Arrow /></a><button className="button secondary" onClick={() => void logout()} disabled={busy}>{busy ? 'Signing out…' : 'Sign out'} <Arrow /></button></div></div></section>
}

function App() {
  const path = usePath()
  const auth = useAuth()
  const [reset, setReset] = useState<ResetContext>({ email: '', code: '' })
  const [flash, setFlash] = useState('')
  useEffect(() => { void restoreSession().catch(() => undefined) }, [])
  useEffect(() => { document.title = path === '/' ? 'StarterKit — A good place to begin' : path === '/app' ? 'Your workspace — StarterKit' : `${titles[path.slice(1) as AuthMode] ?? 'Page not found'} — StarterKit` }, [path])
  useEffect(() => { window.scrollTo(0, 0) }, [path])
  const mode = path.slice(1) as AuthMode
  const isAuthPage = Object.hasOwn(titles, mode)
  let content
  if (auth.phase === 'checking') content = <div className="loading-state" role="status"><span className="spinner" />Restoring your session…</div>
  else if (path === '/app' && auth.phase === 'unavailable') content = <div className="loading-state"><h1>Let’s reconnect.</h1><p>Your saved session is still available.</p><button className="button primary" onClick={() => void restoreSession().catch(() => undefined)}>Try again <Arrow /></button></div>
  else if (path === '/app') content = auth.session ? <Workspace /> : <Redirect to="/login" />
  else if (isAuthPage && auth.session && (mode === 'login' || mode === 'register')) content = <Redirect to="/app" />
  else if (isAuthPage) content = <AuthScreen key={mode} mode={mode} reset={reset} setReset={setReset} notify={setFlash} />
  else if (path === '/') content = <Landing />
  else content = <div className="loading-state"><h1>A little off track.</h1><p>We couldn’t find that page.</p><a className="button primary" href="#/">Back to home <Arrow /></a></div>
  return <><a className="skip-link" href="#main" onClick={event => { event.preventDefault(); document.getElementById('main')?.focus() }}>Skip to content</a><header className="site-header wrap"><Brand /><nav aria-label="Main navigation"><a href="#/" className={path === '/' ? 'nav-current' : ''}>Overview</a><a className="nav-account" href={auth.session ? '#/app' : '#/login'}>{auth.session ? 'Your workspace' : 'Sign in'}</a><a className="button small secondary" href={auth.session ? '#/app' : '#/register'}>{auth.session ? 'Open workspace' : 'Get started'} <Arrow diagonal /></a></nav></header><main id="main" tabIndex={-1}>{auth.notice && <div className="notice wrap global-notice" role="status">{auth.notice}{auth.phase === 'unavailable' && <button onClick={() => void restoreSession().catch(() => undefined)}>Retry</button>}</div>}{flash && <div className="notice success-notice wrap" role="status">{flash}</div>}{content}</main><footer className="site-footer wrap"><Brand /><span>A starting point for your next idea.</span><a href={auth.session ? '#/app' : '#/login'}>{auth.session ? 'Your workspace' : 'Make yourself at home'} <Arrow diagonal /></a></footer></>
}

export default App
