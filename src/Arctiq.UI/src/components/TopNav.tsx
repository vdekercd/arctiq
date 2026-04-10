import { useState, useRef, useEffect } from 'react'
import { NavLink, useNavigate } from 'react-router-dom'
import { useApiHealth } from '../hooks/useApiHealth'
import type { HealthStatus } from '../hooks/useApiHealth'

// ── API health badge ────────────────────────────────────────
function ApiHealthBadge() {
  const health = useApiHealth()

  const dotColor: Record<HealthStatus, string> = {
    checking: 'var(--warning)',
    ok: 'var(--success)',
    error: 'var(--error)',
  }

  const label: Record<HealthStatus, string> = {
    checking: 'Connecting…',
    ok: health.latencyMs !== null ? `API  ${health.latencyMs}ms` : 'API',
    error: 'API unreachable',
  }

  return (
    <div
      title={health.error ?? label[health.status]}
      style={{
        display: 'flex',
        alignItems: 'center',
        gap: 6,
        padding: '4px 10px',
        borderRadius: 'var(--radius-xl)',
        background: 'var(--snow)',
        border: '1px solid var(--mist)',
        fontSize: 'var(--fs-xs)',
        color: 'var(--ash)',
        fontFamily: 'var(--font-mono)',
        userSelect: 'none',
        cursor: 'default',
      }}
    >
      {/* Dot — pulses while checking */}
      <span
        style={{
          width: 7,
          height: 7,
          borderRadius: '50%',
          backgroundColor: dotColor[health.status],
          flexShrink: 0,
          animation: health.status === 'checking' ? 'pulse 1.2s ease-in-out infinite' : 'none',
        }}
      />
      {label[health.status]}

      {/* Keyframe injected inline once */}
      <style>{`
        @keyframes pulse {
          0%, 100% { opacity: 1; }
          50% { opacity: 0.3; }
        }
      `}</style>
    </div>
  )
}

// ── Nav link ────────────────────────────────────────────────
interface NavItemProps {
  to: string
  label: string
}

function NavItem({ to, label }: NavItemProps) {
  return (
    <NavLink
      to={to}
      style={({ isActive }) => ({
        display: 'flex',
        alignItems: 'center',
        height: '100%',
        padding: '0 12px',
        fontSize: 'var(--fs-sm)',
        fontWeight: isActive ? 600 : 400,
        color: isActive ? 'var(--glacier-blue)' : 'var(--ash)',
        borderBottom: isActive
          ? '2px solid var(--glacier-blue)'
          : '2px solid transparent',
        textDecoration: 'none',
        transition: 'color 0.15s, border-color 0.15s',
        whiteSpace: 'nowrap',
      })}
    >
      {label}
    </NavLink>
  )
}

// ── User menu ───────────────────────────────────────────────
function UserMenu() {
  const [open, setOpen] = useState(false)
  const ref = useRef<HTMLDivElement>(null)
  const navigate = useNavigate()

  useEffect(() => {
    function handleClick(e: MouseEvent) {
      if (ref.current && !ref.current.contains(e.target as Node)) setOpen(false)
    }
    document.addEventListener('mousedown', handleClick)
    return () => document.removeEventListener('mousedown', handleClick)
  }, [])

  return (
    <div ref={ref} style={{ position: 'relative', display: 'flex', alignItems: 'center', gap: 8 }}>
      <button
        onClick={() => setOpen(o => !o)}
        style={{
          display: 'flex',
          alignItems: 'center',
          gap: 8,
          background: 'none',
          border: 'none',
          cursor: 'pointer',
          padding: '4px 0',
        }}
      >
        <div
          style={{
            width: 32,
            height: 32,
            borderRadius: '50%',
            background: 'var(--glacier-blue)',
            display: 'flex',
            alignItems: 'center',
            justifyContent: 'center',
            fontSize: 11,
            fontWeight: 600,
            color: 'var(--pure-white)',
            flexShrink: 0,
          }}
        >
          U
        </div>
        <span style={{ fontSize: 'var(--fs-sm)', fontWeight: 500, color: 'var(--slate)' }}>
          User
        </span>
        <svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="var(--ash)" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round">
          <polyline points="6 9 12 15 18 9" />
        </svg>
      </button>

      {open && (
        <div
          style={{
            position: 'absolute',
            top: 'calc(100% + 8px)',
            right: 0,
            background: 'var(--pure-white)',
            border: '1px solid var(--mist)',
            borderRadius: 'var(--radius-lg)',
            boxShadow: 'var(--shadow-md)',
            minWidth: 200,
            zIndex: 200,
            overflow: 'hidden',
          }}
        >
          <div style={{ padding: '6px 0' }}>
            <button
              onClick={() => { navigate('/providers'); setOpen(false) }}
              style={{
                display: 'flex',
                alignItems: 'center',
                gap: 10,
                width: '100%',
                padding: '9px 16px',
                background: 'none',
                border: 'none',
                fontSize: 'var(--fs-sm)',
                color: 'var(--slate)',
                cursor: 'pointer',
                textAlign: 'left',
              }}
              onMouseEnter={e => (e.currentTarget.style.background = 'var(--snow)')}
              onMouseLeave={e => (e.currentTarget.style.background = 'none')}
            >
              <svg width="15" height="15" viewBox="0 0 24 24" fill="none" stroke="var(--ash)" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round">
                <circle cx="12" cy="12" r="3" />
                <path d="M19.07 4.93a10 10 0 0 1 0 14.14M4.93 4.93a10 10 0 0 0 0 14.14" />
              </svg>
              Provider Settings
            </button>
          </div>
        </div>
      )}
    </div>
  )
}

// ── TopNav ──────────────────────────────────────────────────
export default function TopNav() {
  const navigate = useNavigate()

  return (
    <header
      style={{
        height: 56,
        backgroundColor: 'var(--pure-white)',
        borderBottom: '1px solid var(--mist)',
        display: 'flex',
        alignItems: 'center',
        justifyContent: 'space-between',
        padding: '0 24px',
        position: 'sticky',
        top: 0,
        zIndex: 100,
        boxShadow: 'var(--shadow-sm)',
      }}
    >
      {/* Left — brand */}
      <div style={{ display: 'flex', alignItems: 'center', gap: 10, flexShrink: 0 }}>
        <img
          src="/logo.png"
          alt="Arctiq"
          style={{ height: 28, width: 'auto', objectFit: 'contain' }}
        />
        <span
          style={{
            fontFamily: 'var(--font-sans)',
            fontSize: 16,
            fontWeight: 700,
            letterSpacing: '-0.5px',
            color: 'var(--arctic-navy)',
          }}
        >
          Arctiq
        </span>
      </div>

      {/* Centre — navigation */}
      <nav
        style={{
          display: 'flex',
          alignItems: 'center',
          height: '100%',
          gap: 4,
        }}
      >
        <NavItem to="/skills" label="Skills" />
        <NavItem to="/runs" label="Runs" />
        <NavItem to="/repositories" label="Repositories" />
        <NavItem to="/providers" label="Providers" />
      </nav>

      {/* Right — actions */}
      <div style={{ display: 'flex', alignItems: 'center', gap: 12, flexShrink: 0 }}>
        <ApiHealthBadge />

        <div style={{ width: 1, height: 20, backgroundColor: 'var(--mist)' }} />

        <button
          style={{
            display: 'flex',
            alignItems: 'center',
            gap: 6,
            padding: '7px 14px',
            borderRadius: 'var(--radius-md)',
            background: 'var(--glacier-blue)',
            color: 'var(--pure-white)',
            fontSize: 'var(--fs-sm)',
            fontWeight: 600,
            border: 'none',
            cursor: 'pointer',
            transition: 'background 0.15s',
            whiteSpace: 'nowrap',
          }}
          onMouseEnter={e =>
            ((e.currentTarget as HTMLButtonElement).style.background = 'var(--royal-blue)')
          }
          onMouseLeave={e =>
            ((e.currentTarget as HTMLButtonElement).style.background = 'var(--glacier-blue)')
          }
          onClick={() => navigate('/runs/new')}
        >
          + New Run
        </button>

        <div style={{ width: 1, height: 20, backgroundColor: 'var(--mist)' }} />

        <UserMenu />
      </div>
    </header>
  )
}
