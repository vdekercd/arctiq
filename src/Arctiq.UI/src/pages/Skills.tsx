import { useEffect, useState } from 'react'
import { useNavigate } from 'react-router-dom'
import { formatRelativeTime } from '../utils/formatRelativeTime'

interface Skill {
  id: string
  name: string
  slug: string
  description?: string
  repositoryName?: string
  evalCaseCount: number
  assertionCount: number
  latestScore?: number
  updatedAt: string
}

type Filter = 'all' | 'active' | 'archived'

export default function Skills() {
  const navigate = useNavigate()
  const [skills, setSkills] = useState<Skill[]>([])
  const [loading, setLoading] = useState(true)
  const [search, setSearch] = useState('')
  const [filter, setFilter] = useState<Filter>('all')

  useEffect(() => {
    fetch('/api/skills')
      .then(r => (r.ok ? r.json() : []))
      .then(setSkills)
      .finally(() => setLoading(false))
  }, [])

  const filtered = skills.filter(s => {
    const matchesSearch =
      s.name.toLowerCase().includes(search.toLowerCase()) ||
      s.slug.toLowerCase().includes(search.toLowerCase()) ||
      (s.description ?? '').toLowerCase().includes(search.toLowerCase())
    return matchesSearch
  })

  return (
    <div style={{ background: 'var(--snow)', minHeight: 'calc(100vh - 56px)' }}>
      <div style={{ maxWidth: 1280, margin: '0 auto', padding: '24px 80px', display: 'flex', flexDirection: 'column', gap: 24 }}>

        {/* Header */}
        <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between' }}>
          <h1 style={{ fontSize: 'var(--fs-xl)', fontWeight: 600, color: 'var(--slate)', margin: 0 }}>
            Skills
          </h1>
          <div style={{ display: 'flex', alignItems: 'center', gap: 12 }}>
            <div style={{ display: 'flex', alignItems: 'center', gap: 8, padding: '8px 12px', borderRadius: 'var(--radius-md)', border: '1px solid var(--mist)', background: 'var(--pure-white)' }}>
              <svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="var(--ash)" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round">
                <circle cx="11" cy="11" r="8" /><line x1="21" y1="21" x2="16.65" y2="16.65" />
              </svg>
              <input
                type="text"
                placeholder="Search skills..."
                value={search}
                onChange={e => setSearch(e.target.value)}
                style={{ border: 'none', outline: 'none', background: 'none', fontSize: 'var(--fs-sm)', color: 'var(--slate)', width: 160 }}
              />
            </div>
            <button style={{ padding: '8px 14px', borderRadius: 'var(--radius-md)', border: '1px solid var(--mist)', background: 'var(--pure-white)', color: 'var(--slate)', fontSize: 'var(--fs-sm)', fontWeight: 500, cursor: 'pointer' }}>
              Import Skill
            </button>
            <button
              onClick={() => navigate('/skills/new')}
              style={{ padding: '8px 14px', borderRadius: 'var(--radius-md)', border: 'none', background: 'var(--glacier-blue)', color: '#fff', fontSize: 'var(--fs-sm)', fontWeight: 600, cursor: 'pointer' }}
            >
              Create Skill
            </button>
          </div>
        </div>

        {/* Stats bar */}
        <div style={{ display: 'flex', alignItems: 'center', gap: 24 }}>
          <span style={{ fontSize: 'var(--fs-sm)', fontWeight: 600, color: 'var(--slate)' }}>
            {skills.length} skill{skills.length !== 1 ? 's' : ''}
          </span>
          <div style={{ display: 'flex', gap: 8 }}>
            {(['all', 'active', 'archived'] as Filter[]).map(f => (
              <button
                key={f}
                onClick={() => setFilter(f)}
                style={{
                  padding: '4px 12px',
                  borderRadius: 'var(--radius-pill)',
                  border: 'none',
                  background: filter === f ? 'var(--glacier-blue)' : 'var(--mist)',
                  color: filter === f ? '#fff' : f === 'archived' ? 'var(--ash)' : 'var(--slate)',
                  fontSize: 'var(--fs-xs)',
                  fontWeight: 500,
                  cursor: 'pointer',
                  fontFamily: 'var(--font-heading)',
                }}
              >
                {f.charAt(0).toUpperCase() + f.slice(1)}
              </button>
            ))}
          </div>
        </div>

        {/* Loading */}
        {loading && (
          <span style={{ color: 'var(--ash)', fontSize: 'var(--fs-sm)' }}>Loading…</span>
        )}

        {/* Empty state */}
        {!loading && skills.length === 0 && (
          <div style={{ background: 'var(--pure-white)', border: '1px solid var(--mist)', borderRadius: 'var(--radius-lg)', padding: '64px 32px', display: 'flex', flexDirection: 'column', alignItems: 'center', gap: 16, textAlign: 'center' }}>
            <h3 style={{ fontSize: 'var(--fs-base)', fontWeight: 600, color: 'var(--slate)', margin: 0 }}>No skills imported yet</h3>
            <p style={{ fontSize: 'var(--fs-sm)', color: 'var(--ash)', margin: 0, maxWidth: 360 }}>
              Link a repository and scan it to import skill definitions.
            </p>
            <button
              onClick={() => navigate('/repositories')}
              style={{ padding: '9px 20px', borderRadius: 'var(--radius-md)', border: 'none', background: 'var(--glacier-blue)', color: '#fff', fontSize: 'var(--fs-sm)', fontWeight: 600, cursor: 'pointer' }}
            >
              Go to Repositories
            </button>
          </div>
        )}

        {/* No search results */}
        {!loading && skills.length > 0 && filtered.length === 0 && (
          <span style={{ color: 'var(--ash)', fontSize: 'var(--fs-sm)' }}>No skills match your search.</span>
        )}

        {/* Skill grid — 2 columns */}
        {!loading && filtered.length > 0 && (
          <div style={{ display: 'flex', flexDirection: 'column', gap: 16 }}>
            {chunk(filtered, 2).map((row, ri) => (
              <div key={ri} style={{ display: 'flex', gap: 16 }}>
                {row.map(skill => (
                  <SkillCard key={skill.id} skill={skill} onClick={() => navigate(`/skills/${skill.id}`)} />
                ))}
                {row.length === 1 && <div style={{ flex: 1 }} />}
              </div>
            ))}
          </div>
        )}

      </div>
    </div>
  )
}

// ── Skill card ────────────────────────────────────────────────

function SkillCard({ skill, onClick }: { skill: Skill; onClick: () => void }) {
  return (
    <div
      onClick={onClick}
      style={{
        flex: 1,
        padding: 20,
        background: 'var(--pure-white)',
        border: '1px solid var(--mist)',
        borderRadius: 'var(--radius-lg)',
        boxShadow: '0 1px 3px rgba(13,34,87,0.07)',
        display: 'flex',
        flexDirection: 'column',
        gap: 12,
        cursor: 'pointer',
      }}
      onMouseEnter={e => (e.currentTarget.style.borderColor = 'var(--glacier-blue)')}
      onMouseLeave={e => (e.currentTarget.style.borderColor = 'var(--mist)')}
    >
      {/* Top: name + score */}
      <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between' }}>
        <span style={{ fontSize: 'var(--fs-base)', fontWeight: 600, color: 'var(--slate)' }}>
          {skill.name}
        </span>
        {skill.latestScore != null && <ScoreChip score={skill.latestScore} />}
      </div>

      {/* Description */}
      {skill.description && (
        <p style={{ fontSize: 'var(--fs-sm)', color: 'var(--ash)', lineHeight: 1.5, margin: 0, display: '-webkit-box', WebkitLineClamp: 2, WebkitBoxOrient: 'vertical', overflow: 'hidden' }}>
          {skill.description}
        </p>
      )}

      {/* Meta: repo badge */}
      {skill.repositoryName && (
        <div style={{ display: 'flex', alignItems: 'center', gap: 8 }}>
          <Badge label={skill.repositoryName} />
        </div>
      )}

      {/* Footer: assertions · cases | last run */}
      <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between' }}>
        <span style={{ fontSize: 'var(--fs-xs)', color: 'var(--ash)' }}>
          {skill.assertionCount} assertion{skill.assertionCount !== 1 ? 's' : ''} · {skill.evalCaseCount} case{skill.evalCaseCount !== 1 ? 's' : ''}
        </span>
        <span style={{ fontSize: 'var(--fs-xs)', color: 'var(--ash)' }}>
          Last run {formatRelativeTime(skill.updatedAt)}
        </span>
      </div>
    </div>
  )
}

// ── Badge ─────────────────────────────────────────────────────

function Badge({ label }: { label: string }) {
  return (
    <span style={{ display: 'inline-flex', alignItems: 'center', justifyContent: 'center', padding: '4px 10px', borderRadius: 'var(--radius-pill)', background: 'var(--mist)', color: 'var(--slate)', fontSize: 'var(--fs-xs)', fontWeight: 500 }}>
      {label}
    </span>
  )
}

// ── Score chip ────────────────────────────────────────────────

function ScoreChip({ score }: { score: number }) {
  const rounded = Math.round(score)
  const bg = rounded >= 80 ? 'var(--success)' : rounded >= 50 ? 'var(--warning)' : 'var(--error)'
  return (
    <span style={{ display: 'inline-flex', alignItems: 'center', justifyContent: 'center', padding: '4px 12px', borderRadius: 'var(--radius-pill)', background: bg, color: '#fff', fontSize: 'var(--fs-xs)', fontFamily: 'var(--font-mono)', fontWeight: 600 }}>
      {rounded}%
    </span>
  )
}

// ── Helpers ───────────────────────────────────────────────────

function chunk<T>(arr: T[], size: number): T[][] {
  const result: T[][] = []
  for (let i = 0; i < arr.length; i += size) result.push(arr.slice(i, i + size))
  return result
}
