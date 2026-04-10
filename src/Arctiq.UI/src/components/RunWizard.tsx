import type { SkillDto, ProviderDto } from '../types/api'
import { formatRelativeTime } from '../utils/formatRelativeTime'

// ── Styles ──────────────────────────────────────────────────

export const controlStyle: React.CSSProperties = {
  padding: '8px 12px',
  borderRadius: 'var(--radius-md)',
  border: '1px solid var(--mist)',
  background: 'var(--pure-white)',
  color: 'var(--slate)',
  fontSize: 'var(--fs-sm)',
  width: '100%',
  outline: 'none',
}

const ghostBtnStyle: React.CSSProperties = {
  background: 'none',
  border: 'none',
  color: 'var(--ash)',
  fontSize: 'var(--fs-sm)',
  cursor: 'pointer',
  padding: 0,
}

// ── Constants ───────────────────────────────────────────────

export const STEPS = ['Skill', 'Provider & Model', 'Parameters', 'Judge']

// ── Stepper ─────────────────────────────────────────────────

export function Stepper({ currentStep }: { currentStep: number }) {
  return (
    <div style={{ display: 'flex', alignItems: 'center' }}>
      {STEPS.map((label, i) => (
        <div
          key={i}
          style={{
            display: 'flex',
            alignItems: 'center',
            flex: i < STEPS.length - 1 ? 1 : 'none',
          }}
        >
          <div style={{ display: 'flex', alignItems: 'center', gap: 8, flexShrink: 0 }}>
            <div
              style={{
                width: 28,
                height: 28,
                borderRadius: '50%',
                display: 'flex',
                alignItems: 'center',
                justifyContent: 'center',
                fontSize: 13,
                fontWeight: 600,
                background: i <= currentStep ? 'var(--glacier-blue)' : 'var(--pure-white)',
                color: i <= currentStep ? '#fff' : 'var(--ash)',
                border: i <= currentStep ? 'none' : '1.5px solid var(--mist)',
                flexShrink: 0,
              }}
            >
              {i < currentStep ? '✓' : i + 1}
            </div>
            <span
              style={{
                fontSize: 'var(--fs-sm)',
                fontWeight: i === currentStep ? 600 : 400,
                color: i === currentStep ? 'var(--slate)' : 'var(--ash)',
                whiteSpace: 'nowrap',
              }}
            >
              {label}
            </span>
          </div>
          {i < STEPS.length - 1 && (
            <div
              style={{
                flex: 1,
                height: 2,
                margin: '0 8px',
                background: i < currentStep ? 'var(--glacier-blue)' : 'var(--mist)',
              }}
            />
          )}
        </div>
      ))}
    </div>
  )
}

// ── Step 1: Skill ───────────────────────────────────────────

export function StepSkill({
  skills,
  selectedId,
  onSelect,
}: {
  skills: SkillDto[]
  selectedId: string | null
  onSelect: (id: string) => void
}) {
  return (
    <div>
      <p style={{ fontSize: 'var(--fs-sm)', color: 'var(--ash)', marginBottom: 16 }}>Select a skill</p>
      <div
        style={{
          background: 'var(--pure-white)',
          border: '1px solid var(--mist)',
          borderRadius: 'var(--radius-lg)',
          overflow: 'hidden',
          boxShadow: 'var(--shadow-sm)',
        }}
      >
        {skills.length === 0 ? (
          <p style={{ padding: 24, fontSize: 'var(--fs-sm)', color: 'var(--ash)' }}>
            No skills available. Import a skill first.
          </p>
        ) : (
          skills.map((s, i) => (
            <SkillCard
              key={s.id}
              skill={s}
              selected={s.id === selectedId}
              isLast={i === skills.length - 1}
              onSelect={() => onSelect(s.id)}
            />
          ))
        )}
      </div>
    </div>
  )
}

function SkillCard({
  skill,
  selected,
  isLast,
  onSelect,
}: {
  skill: SkillDto
  selected: boolean
  isLast: boolean
  onSelect: () => void
}) {
  return (
    <div
      onClick={onSelect}
      style={{
        display: 'flex',
        alignItems: 'center',
        justifyContent: 'space-between',
        padding: '16px',
        cursor: 'pointer',
        background: selected ? '#EFF6FF' : 'var(--pure-white)',
        borderLeft: `3px solid ${selected ? 'var(--glacier-blue)' : 'transparent'}`,
        borderBottom: isLast ? 'none' : '1px solid var(--mist)',
        transition: 'background 0.1s',
      }}
    >
      <div style={{ flex: 1, minWidth: 0 }}>
        <div style={{ fontSize: 'var(--fs-sm)', fontWeight: 600, color: 'var(--slate)', marginBottom: 4 }}>
          {skill.name}
        </div>
        <div style={{ fontSize: 'var(--fs-xs)', color: 'var(--ash)' }}>
          {skill.evalCaseCount} eval{skill.evalCaseCount !== 1 ? 's' : ''} · Last updated{' '}
          {formatRelativeTime(skill.updatedAt)}
        </div>
      </div>
      <div style={{ display: 'flex', alignItems: 'center', gap: 10, marginLeft: 12 }}>
        <span
          style={{
            fontSize: 'var(--fs-xs)',
            fontWeight: 600,
            padding: '3px 8px',
            borderRadius: 'var(--radius-pill)',
            background: 'var(--mist)',
            color: 'var(--ash)',
          }}
        >
          {skill.evalCaseCount}
        </span>
        <span style={{ color: 'var(--mist)', fontSize: 18 }}>›</span>
      </div>
    </div>
  )
}

// ── Step 2: Provider & Model ────────────────────────────────

export function StepProviderModel({
  providers,
  selectedProviderId,
  model,
  onProviderChange,
  onModelChange,
}: {
  providers: ProviderDto[]
  selectedProviderId: string
  model: string
  onProviderChange: (id: string) => void
  onModelChange: (m: string) => void
}) {
  return (
    <div>
      <p style={{ fontSize: 'var(--fs-sm)', color: 'var(--ash)', marginBottom: 24 }}>
        Select provider & model
      </p>
      <div style={{ display: 'flex', flexDirection: 'column', gap: 20 }}>
        <FormField label="Provider">
          <select
            value={selectedProviderId}
            onChange={e => onProviderChange(e.target.value)}
            style={controlStyle}
          >
            <option value="">Select a provider…</option>
            {providers.map(p => (
              <option key={p.id} value={p.id}>
                {p.displayName}
                {p.status !== 'connected' ? ' (not connected)' : ''}
              </option>
            ))}
          </select>
        </FormField>
        <FormField label="Model">
          <input
            type="text"
            value={model}
            onChange={e => onModelChange(e.target.value)}
            placeholder="e.g. gpt-4o"
            style={controlStyle}
          />
        </FormField>
      </div>
    </div>
  )
}

// ── Placeholder step ────────────────────────────────────────

export function StepPlaceholder({ label }: { label: string }) {
  return (
    <p style={{ fontSize: 'var(--fs-sm)', color: 'var(--ash)' }}>
      {label} configuration coming soon.
    </p>
  )
}

// ── Run Summary ─────────────────────────────────────────────

export function RunSummary({
  skill,
  provider,
  model,
  isLastStep,
  canAdvance,
  saving,
  onNext,
  onSave,
  onBack,
  backLabel,
}: {
  skill?: SkillDto
  provider?: ProviderDto
  model: string
  isLastStep: boolean
  canAdvance: boolean
  saving: boolean
  onNext: () => void
  onSave: () => void
  onBack: () => void
  backLabel: string
}) {
  return (
    <div
      style={{
        background: 'var(--pure-white)',
        border: '1px solid var(--mist)',
        borderRadius: 'var(--radius-lg)',
        boxShadow: 'var(--shadow-sm)',
        overflow: 'hidden',
      }}
    >
      <div style={{ padding: '16px 20px', borderBottom: '1px solid var(--mist)' }}>
        <span style={{ fontSize: 'var(--fs-sm)', fontWeight: 600, color: 'var(--slate)' }}>
          Run Summary
        </span>
      </div>
      <div style={{ padding: 20, display: 'flex', flexDirection: 'column', gap: 14 }}>
        <SummaryRow label="Skill" value={skill?.name} />
        <SummaryRow label="Version" value={skill ? 'latest' : undefined} />
        <SummaryRow
          label="Provider"
          value={provider ? `${provider.displayName}${model ? ` · ${model}` : ''}` : undefined}
        />
        <SummaryRow label="Est. Cost" value="$0.00 – $0.00" />
      </div>
      <div
        style={{
          padding: '12px 20px',
          borderTop: '1px solid var(--mist)',
          display: 'flex',
          justifyContent: 'space-between',
          alignItems: 'center',
        }}
      >
        <button onClick={onBack} style={ghostBtnStyle}>
          {backLabel}
        </button>
        <button
          onClick={isLastStep ? onSave : onNext}
          disabled={!canAdvance || saving}
          style={{
            padding: '9px 20px',
            borderRadius: 'var(--radius-md)',
            border: 'none',
            background: 'var(--glacier-blue)',
            color: '#fff',
            fontSize: 'var(--fs-sm)',
            fontWeight: 600,
            cursor: canAdvance && !saving ? 'pointer' : 'not-allowed',
            opacity: canAdvance && !saving ? 1 : 0.4,
          }}
        >
          {isLastStep ? (saving ? 'Saving…' : 'Save Run') : 'Next Step'}
        </button>
      </div>
    </div>
  )
}

function SummaryRow({ label, value }: { label: string; value?: string }) {
  return (
    <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
      <span style={{ fontSize: 'var(--fs-xs)', color: 'var(--ash)' }}>{label}</span>
      <span
        style={{
          fontSize: 'var(--fs-xs)',
          fontWeight: 500,
          color: value ? 'var(--slate)' : 'var(--mist)',
        }}
      >
        {value ?? '—'}
      </span>
    </div>
  )
}

// ── Form field ──────────────────────────────────────────────

export function FormField({ label, children }: { label: string; children: React.ReactNode }) {
  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: 6 }}>
      <label
        style={{
          fontSize: 'var(--fs-xs)',
          fontWeight: 500,
          color: 'var(--ash)',
          textTransform: 'uppercase',
          letterSpacing: '0.05em',
        }}
      >
        {label}
      </label>
      {children}
    </div>
  )
}
