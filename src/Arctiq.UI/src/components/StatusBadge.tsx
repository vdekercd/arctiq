import { PulsingDot } from './PulsingDot'

const STATUS_CONFIG: Record<string, { color: string; bg: string; label: string }> = {
  draft:     { color: 'var(--ash)',     bg: 'var(--mist)',       label: 'Draft' },
  running:   { color: 'var(--warning)', bg: 'var(--warning-bg)', label: 'Running' },
  completed: { color: 'var(--success)', bg: 'var(--success-bg)', label: 'Done' },
  done:      { color: 'var(--success)', bg: 'var(--success-bg)', label: 'Done' },
  failed:    { color: 'var(--error)',   bg: 'var(--error-bg)',   label: 'Failed' },
  pending:   { color: 'var(--ash)',     bg: 'var(--mist)',       label: 'Pending' },
}

export function StatusBadge({ status }: { status: string }) {
  const s = STATUS_CONFIG[status] ?? STATUS_CONFIG.draft
  return (
    <span
      style={{
        display: 'inline-flex',
        alignItems: 'center',
        gap: 5,
        fontSize: 'var(--fs-xs)',
        fontWeight: 500,
        padding: '3px 10px',
        borderRadius: 'var(--radius-pill)',
        background: s.bg,
        color: s.color,
      }}
    >
      {status === 'running' && <PulsingDot />}
      {s.label}
    </span>
  )
}
