import { useEffect, useState } from 'react'
import { useNavigate, useParams } from 'react-router-dom'
import type { RunDetail } from '../types/api'

export default function RunConfirmation() {
  const { id } = useParams<{ id: string }>()
  const navigate = useNavigate()
  const [run, setRun] = useState<RunDetail | null>(null)
  const [launching, setLaunching] = useState(false)
  const [loading, setLoading] = useState(true)

  useEffect(() => {
    const controller = new AbortController()
    fetch(`/api/runs/${id}`, { signal: controller.signal })
      .then(r => r.ok ? r.json() : null)
      .then(setRun)
      .finally(() => setLoading(false))
    return () => controller.abort()
  }, [id])

  async function handleLaunch() {
    setLaunching(true)
    try {
      const res = await fetch(`/api/runs/${id}/launch`, { method: 'POST' })
      if (res.ok) navigate(`/runs/${id}/progress`)
    } finally {
      setLaunching(false)
    }
  }

  if (loading || !run) {
    return (
      <div style={{ background: 'var(--snow)', minHeight: 'calc(100vh - 56px)', display: 'flex', alignItems: 'center', justifyContent: 'center' }}>
        <span style={{ color: 'var(--ash)', fontSize: 'var(--fs-sm)' }}>Loading…</span>
      </div>
    )
  }

  const rows: { label: string; value: string }[] = [
    { label: 'Skill',        value: run.skillName },
    { label: 'Versions',     value: '—' },
    { label: 'Provider',     value: run.providerName },
    { label: 'Model',        value: run.model },
    { label: 'Temperature',  value: '—' },
    { label: 'Max Tokens',   value: '—' },
    { label: 'Judge',        value: '—' },
  ]

  return (
    <div style={{ background: 'var(--snow)', minHeight: 'calc(100vh - 56px)' }}>
      <div style={{ maxWidth: 800, margin: '0 auto', padding: '40px 24px' }}>

        <h1 style={{
          fontSize: 'var(--fs-2xl)',
          fontWeight: 700,
          color: 'var(--slate)',
          letterSpacing: '-0.4px',
          marginBottom: 32,
        }}>
          Review &amp; Launch
        </h1>

        <div style={{
          background: 'var(--pure-white)',
          border: '1px solid var(--mist)',
          borderRadius: 'var(--radius-lg)',
          boxShadow: 'var(--shadow-sm)',
          overflow: 'hidden',
          marginBottom: 16,
        }}>
          <div style={{
            padding: '16px 24px',
            borderBottom: '1px solid var(--mist)',
            background: 'var(--snow)',
          }}>
            <span style={{ fontSize: 'var(--fs-sm)', fontWeight: 600, color: 'var(--slate)' }}>
              Configuration Summary
            </span>
          </div>

          {rows.map((row, i) => (
            <div key={row.label} style={{
              display: 'flex',
              alignItems: 'center',
              padding: '0 24px',
              height: 45,
              borderBottom: i < rows.length - 1 ? '1px solid var(--mist)' : 'none',
            }}>
              <span style={{ width: '30%', fontSize: 'var(--fs-sm)', color: 'var(--ash)' }}>
                {row.label}
              </span>
              <span style={{
                fontSize: 'var(--fs-sm)',
                fontWeight: 500,
                color: row.value === '—' ? 'var(--mist)' : 'var(--slate)',
              }}>
                {row.value}
              </span>
            </div>
          ))}
        </div>

        <div style={{
          display: 'flex',
          alignItems: 'center',
          gap: 12,
          padding: '16px 24px',
          background: 'var(--frost)',
          border: '1px solid var(--ice-blue)',
          borderRadius: 'var(--radius-lg)',
          marginBottom: 40,
        }}>
          <div style={{
            width: 18, height: 18, borderRadius: '50%',
            border: '1.5px solid var(--glacier-blue)',
            display: 'flex', alignItems: 'center', justifyContent: 'center',
            flexShrink: 0, fontSize: 11, fontWeight: 700, color: 'var(--glacier-blue)',
          }}>
            i
          </div>
          <div>
            <div style={{ fontSize: 'var(--fs-xs)', color: 'var(--ash)', marginBottom: 2 }}>
              Estimated Cost
            </div>
            <div style={{ fontSize: 'var(--fs-lg)', fontWeight: 700, color: 'var(--slate)' }}>
              $0.00 – $0.00
            </div>
          </div>
        </div>

        <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
          <button
            onClick={() => navigate(`/runs/${id}/edit`)}
            style={{
              background: 'none', border: 'none',
              fontSize: 'var(--fs-sm)', color: 'var(--ash)',
              cursor: 'pointer', padding: 0,
            }}
          >
            Back
          </button>

          <button
            onClick={handleLaunch}
            disabled={launching}
            style={{
              display: 'flex', alignItems: 'center', gap: 8,
              padding: '10px 20px',
              borderRadius: 'var(--radius-md)',
              border: 'none',
              background: launching ? 'var(--ash)' : 'var(--glacier-blue)',
              color: '#fff',
              fontSize: 'var(--fs-sm)',
              fontWeight: 600,
              cursor: launching ? 'not-allowed' : 'pointer',
            }}
          >
            {launching ? 'Launching…' : 'Launch Evaluation'}
          </button>
        </div>

      </div>
    </div>
  )
}
