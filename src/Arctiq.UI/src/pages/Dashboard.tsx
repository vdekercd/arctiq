import { useEffect, useState } from 'react'
import { useNavigate } from 'react-router-dom'
import type { RunDto } from '../types/api'
import { formatRelativeTime } from '../utils/formatRelativeTime'
import { StatusBadge } from '../components/StatusBadge'

const COL_WIDTHS = {
  skill:   220,
  version: 70,
  score:   80,
  status:  100,
  cost:    70,
  time:    120,
}

export default function Dashboard() {
  const navigate = useNavigate()
  const [runs, setRuns] = useState<RunDto[]>([])
  const [loading, setLoading] = useState(true)

  useEffect(() => {
    fetch('/api/runs')
      .then(r => r.ok ? r.json() : [])
      .then(setRuns)
      .finally(() => setLoading(false))
  }, [])

  function handleRowClick(run: RunDto) {
    if (run.status === 'draft') navigate(`/runs/${run.id}/confirm`)
    else navigate(`/runs/${run.id}/progress`)
  }

  return (
    <div style={{ background: 'var(--snow)', minHeight: 'calc(100vh - 56px)' }}>
      <div style={{ maxWidth: 1280, margin: '0 auto', padding: '24px 80px' }}>

        {/* Header */}
        <div style={{
          display: 'flex',
          alignItems: 'center',
          justifyContent: 'space-between',
          marginBottom: 24,
        }}>
          <h1 style={{
            fontSize: 'var(--fs-xl)',
            fontWeight: 600,
            color: 'var(--slate)',
            letterSpacing: '-0.3px',
            margin: 0,
          }}>
            Recent Runs
          </h1>
          <div style={{ display: 'flex', gap: 12 }}>
            <button style={{
              padding: '7px 14px',
              borderRadius: 'var(--radius-md)',
              border: '1px solid var(--mist)',
              background: 'var(--pure-white)',
              color: 'var(--slate)',
              fontSize: 'var(--fs-sm)',
              fontWeight: 500,
              cursor: 'pointer',
            }}>
              Import Skill
            </button>
            <button
              onClick={() => navigate('/runs/new')}
              style={{
                padding: '7px 14px',
                borderRadius: 'var(--radius-md)',
                border: 'none',
                background: 'var(--glacier-blue)',
                color: 'var(--pure-white)',
                fontSize: 'var(--fs-sm)',
                fontWeight: 600,
                cursor: 'pointer',
              }}
            >
              + New Run
            </button>
          </div>
        </div>

        {/* Table */}
        {loading ? null : runs.length === 0 ? (
          <EmptyState onNewRun={() => navigate('/runs/new')} />
        ) : (
          <div style={{
            background: 'var(--pure-white)',
            border: '1px solid var(--mist)',
            borderRadius: 'var(--radius-lg)',
            overflow: 'hidden',
          }}>
            {/* Header row */}
            <div style={{
              display: 'flex',
              alignItems: 'center',
              gap: 12,
              height: 44,
              padding: '0 16px',
              background: 'var(--snow)',
              borderBottom: '1px solid var(--mist)',
            }}>
              {[
                { label: 'Skill',   width: COL_WIDTHS.skill },
                { label: 'Version', width: COL_WIDTHS.version },
                { label: 'Score',   width: COL_WIDTHS.score },
                { label: 'Status',  width: COL_WIDTHS.status },
                { label: 'Model',   width: undefined },
                { label: 'Cost',    width: COL_WIDTHS.cost },
                { label: 'Time',    width: COL_WIDTHS.time },
                { label: '',        width: 60 },
              ].map(col => (
                <span key={col.label} style={{
                  flex: col.width ? `0 0 ${col.width}px` : 1,
                  fontSize: 'var(--fs-xs)',
                  fontWeight: 600,
                  color: 'var(--ash)',
                  textTransform: 'uppercase',
                  letterSpacing: '0.05em',
                }}>
                  {col.label}
                </span>
              ))}
            </div>

            {/* Data rows */}
            {runs.map((run, i) => (
              <RunRow
                key={run.id}
                run={run}
                isLast={i === runs.length - 1}
                onClick={() => handleRowClick(run)}
                onEdit={() => navigate(`/runs/${run.id}/edit`)}
              />
            ))}
          </div>
        )}
      </div>
    </div>
  )
}

// ── Run row ───────────────────────────────────────────────────

function RunRow({ run, isLast, onClick, onEdit }: { run: RunDto; isLast: boolean; onClick: () => void; onEdit: () => void }) {
  return (
    <div
      onClick={onClick}
      style={{
        display: 'flex',
        alignItems: 'center',
        gap: 12,
        height: 48,
        padding: '0 16px',
        borderBottom: isLast ? 'none' : '1px solid var(--mist)',
        cursor: 'pointer',
      }}
      onMouseEnter={e => (e.currentTarget.style.background = 'var(--snow)')}
      onMouseLeave={e => (e.currentTarget.style.background = '')}
    >
      <span style={{
        flex: `0 0 ${COL_WIDTHS.skill}px`,
        fontSize: 'var(--fs-sm)',
        fontWeight: 500,
        color: 'var(--slate)',
        overflow: 'hidden',
        textOverflow: 'ellipsis',
        whiteSpace: 'nowrap',
      }}>
        {run.skillName}
      </span>

      <div style={{ flex: `0 0 ${COL_WIDTHS.version}px` }}>
        {run.skillVersion != null ? (
          <VersionBadge version={run.skillVersion} />
        ) : (
          <span style={{ fontSize: 'var(--fs-xs)', color: 'var(--mist)' }}>—</span>
        )}
      </div>

      <div style={{ flex: `0 0 ${COL_WIDTHS.score}px` }}>
        {run.score != null ? (
          <ScoreChip score={run.score} />
        ) : (
          <span style={{ fontSize: 'var(--fs-sm)', color: 'var(--mist)' }}>—</span>
        )}
      </div>

      <div style={{ flex: `0 0 ${COL_WIDTHS.status}px` }}>
        <StatusBadge status={run.status} />
      </div>

      <span style={{
        flex: 1,
        fontSize: 'var(--fs-xs)',
        fontFamily: 'var(--font-mono, monospace)',
        color: 'var(--ash)',
        overflow: 'hidden',
        textOverflow: 'ellipsis',
        whiteSpace: 'nowrap',
      }}>
        {run.model}
      </span>

      <span style={{
        flex: `0 0 ${COL_WIDTHS.cost}px`,
        fontSize: 'var(--fs-sm)',
        fontFamily: 'var(--font-mono, monospace)',
        color: run.totalCostDollars != null ? 'var(--slate)' : 'var(--mist)',
      }}>
        {run.totalCostDollars != null ? `$${run.totalCostDollars.toFixed(2)}` : '—'}
      </span>

      <span style={{
        flex: `0 0 ${COL_WIDTHS.time}px`,
        fontSize: 'var(--fs-xs)',
        color: 'var(--ash)',
      }}>
        {formatRelativeTime(run.createdAt)}
      </span>

      <div style={{ flex: '0 0 60px', display: 'flex', justifyContent: 'flex-end' }} onClick={e => e.stopPropagation()}>
        <button
          onClick={onEdit}
          style={{
            padding: '3px 10px',
            borderRadius: 'var(--radius-md)',
            border: '1px solid var(--mist)',
            background: 'var(--pure-white)',
            color: 'var(--ash)',
            fontSize: 'var(--fs-xs)',
            fontWeight: 500,
            cursor: 'pointer',
          }}
        >
          Edit
        </button>
      </div>
    </div>
  )
}

// ── Version badge ─────────────────────────────────────────────

function VersionBadge({ version }: { version: number }) {
  return (
    <span style={{
      display: 'inline-block',
      fontSize: 'var(--fs-xs)',
      fontWeight: 600,
      padding: '2px 7px',
      borderRadius: 'var(--radius-pill)',
      background: '#EBF4FF',
      color: 'var(--glacier-blue)',
    }}>
      v{version}
    </span>
  )
}

// ── Score chip ────────────────────────────────────────────────

function ScoreChip({ score }: { score: number }) {
  const rounded = Math.round(score)
  const color = rounded >= 80
    ? 'var(--success)'
    : rounded >= 50
    ? 'var(--warning)'
    : 'var(--error)'
  const bg = rounded >= 80
    ? 'var(--success-bg)'
    : rounded >= 50
    ? 'var(--warning-bg)'
    : 'var(--error-bg)'

  return (
    <span style={{
      display: 'inline-block',
      fontSize: 'var(--fs-xs)',
      fontWeight: 600,
      padding: '2px 7px',
      borderRadius: 'var(--radius-pill)',
      background: bg,
      color,
    }}>
      {rounded}%
    </span>
  )
}

// ── Empty state ───────────────────────────────────────────────

function EmptyState({ onNewRun }: { onNewRun: () => void }) {
  return (
    <div style={{
      background: 'var(--pure-white)',
      border: '1px solid var(--mist)',
      borderRadius: 'var(--radius-lg)',
      padding: '64px 32px',
      display: 'flex',
      flexDirection: 'column',
      alignItems: 'center',
      gap: 20,
    }}>
      <EmptyStateIllustration />
      <div style={{ textAlign: 'center', maxWidth: 400 }}>
        <h2 style={{ fontSize: 'var(--fs-base)', fontWeight: 600, color: 'var(--slate)', marginBottom: 8, marginTop: 0 }}>
          No runs yet
        </h2>
        <p style={{ fontSize: 'var(--fs-sm)', color: 'var(--ash)', lineHeight: 1.6, margin: 0 }}>
          Import a skill and run its eval suite to see assertion-level results here.
        </p>
      </div>
      <div style={{ display: 'flex', gap: 10, marginTop: 4 }}>
        <button style={{
          padding: '9px 20px',
          borderRadius: 'var(--radius-md)',
          border: '1px solid var(--mist)',
          background: 'var(--pure-white)',
          color: 'var(--slate)',
          fontSize: 'var(--fs-sm)',
          fontWeight: 500,
          cursor: 'pointer',
        }}>
          Import Skill
        </button>
        <button onClick={onNewRun} style={{
          padding: '9px 20px',
          borderRadius: 'var(--radius-md)',
          border: 'none',
          background: 'var(--glacier-blue)',
          color: 'var(--pure-white)',
          fontSize: 'var(--fs-sm)',
          fontWeight: 600,
          cursor: 'pointer',
        }}>
          + New Run
        </button>
      </div>
    </div>
  )
}

// ── SVG illustration ──────────────────────────────────────────

function EmptyStateIllustration() {
  return (
    <svg width="96" height="80" viewBox="0 0 96 80" fill="none" xmlns="http://www.w3.org/2000/svg" aria-hidden="true">
      <path d="M10 68L34 22L58 68H10Z" fill="var(--frost)" />
      <path d="M36 68L62 10L88 68H36Z" fill="var(--ice-blue)" />
      <path d="M62 10L54 30L70 30L62 10Z" fill="var(--pure-white)" />
      <path d="M80 16L81.5 20L85.5 21.5L81.5 23L80 27L78.5 23L74.5 21.5L78.5 20L80 16Z" fill="var(--glacier-blue)" opacity="0.7" />
      <line x1="4" y1="68" x2="92" y2="68" stroke="var(--mist)" strokeWidth="2" strokeLinecap="round" />
    </svg>
  )
}
