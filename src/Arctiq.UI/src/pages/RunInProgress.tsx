import { useEffect, useRef, useState, useCallback } from 'react'
import { useNavigate, useParams } from 'react-router-dom'
import type { RunCase, RunDetail } from '../types/api'
import { PulsingDot } from '../components/PulsingDot'
import { StatusBadge } from '../components/StatusBadge'

const GRID = '240px 140px 80px 70px 1fr'

export default function RunInProgress() {
  const { id } = useParams<{ id: string }>()
  const navigate = useNavigate()
  const [run, setRun] = useState<RunDetail | null>(null)
  const [loading, setLoading] = useState(true)
  const [cancelling, setCancelling] = useState(false)
  const [launching, setLaunching] = useState(false)
  const [restarting, setRestarting] = useState(false)
  const intervalRef = useRef<ReturnType<typeof setInterval> | null>(null)
  const abortRef = useRef<AbortController | null>(null)

  const fetchRun = useCallback(() => {
    abortRef.current?.abort()
    const controller = new AbortController()
    abortRef.current = controller
    fetch(`/api/runs/${id}`, { signal: controller.signal })
      .then(r => r.ok ? r.json() : null)
      .then((data: RunDetail | null) => {
        if (!data) return
        setRun(data)
        setLoading(false)
        const terminal = data.status === 'completed' || data.status === 'failed'
        if (terminal && intervalRef.current) {
          clearInterval(intervalRef.current)
          intervalRef.current = null
        }
      })
      .catch(() => { /* aborted */ })
  }, [id])

  useEffect(() => {
    fetchRun()
    intervalRef.current = setInterval(fetchRun, 3000)
    return () => {
      if (intervalRef.current) clearInterval(intervalRef.current)
      abortRef.current?.abort()
    }
  }, [fetchRun])

  async function handleLaunch() {
    setLaunching(true)
    try {
      await fetch(`/api/runs/${id}/launch`, { method: 'POST' })
      fetchRun()
    } finally {
      setLaunching(false)
    }
  }

  async function handleRestart() {
    setRestarting(true)
    try {
      await fetch(`/api/runs/${id}/restart`, { method: 'POST' })
      fetchRun()
      intervalRef.current = setInterval(fetchRun, 3000)
    } finally {
      setRestarting(false)
    }
  }

  async function handleCancel() {
    setCancelling(true)
    try {
      await fetch(`/api/runs/${id}/cancel`, { method: 'POST' })
      navigate('/runs')
    } finally {
      setCancelling(false)
    }
  }

  if (loading || !run) {
    return (
      <div style={{ background: 'var(--snow)', minHeight: 'calc(100vh - 56px)', display: 'flex', alignItems: 'center', justifyContent: 'center' }}>
        <span style={{ color: 'var(--ash)', fontSize: 'var(--fs-sm)' }}>Loading…</span>
      </div>
    )
  }

  const cases = run.cases ?? []
  const doneCount = cases.filter(c => c.caseStatus === 'done' || c.caseStatus === 'failed').length
  const totalCount = cases.length
  const runningCase = cases.find(c => c.caseStatus === 'running')
  const runningIndex = runningCase ? cases.indexOf(runningCase) + 1 : doneCount + 1
  const progressPct = totalCount > 0 ? (doneCount / totalCount) * 100 : 0

  const doneCases = cases.filter(c => c.caseStatus === 'done')
  const totalAssertions = cases.reduce((sum, c) => sum + (c.assertions?.length ?? 0), 0)
  const passedAssertions = cases.reduce((sum, c) => sum + (c.assertions?.filter(a => a.passed).length ?? 0), 0)
  const avgLatency = doneCases.length > 0
    ? doneCases.reduce((sum, c) => sum + (c.latencySeconds ?? 0), 0) / doneCases.length
    : 0
  const totalCost = cases.reduce((sum, c) => sum + (c.costDollars ?? 0), 0)
  const casesWithScore = cases.filter(c => c.score != null)
  const computedScore = run.score != null
    ? run.score
    : casesWithScore.length > 0
      ? Math.round(casesWithScore.reduce((sum, c) => sum + (c.score ?? 0), 0) / casesWithScore.length)
      : null
  const isCompleted = run.status === 'completed'
  const scoreColor = (computedScore ?? 0) >= 80 ? 'var(--success)' : (computedScore ?? 0) >= 50 ? 'var(--warning)' : 'var(--error)'

  return (
    <div style={{ background: 'var(--snow)', minHeight: 'calc(100vh - 56px)' }}>
      <div style={{ maxWidth: 1280, margin: '0 auto', padding: '24px 80px' }}>

        {/* Header */}
        <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', marginBottom: 16 }}>
          <h1 style={{ fontSize: 'var(--fs-xl)', fontWeight: 600, color: 'var(--slate)', letterSpacing: '-0.3px' }}>
            {run.status === 'draft'
              ? 'Ready to Launch'
              : run.status === 'completed'
              ? 'Run Results'
              : run.status === 'failed'
              ? 'Run Failed'
              : 'Run In Progress'} — {run.skillName}
          </h1>
          <div style={{ display: 'flex', alignItems: 'center', gap: 10 }}>
            {run.status === 'draft' && (
              <button
                onClick={() => navigate(`/runs/${id}/edit`)}
                style={{
                  padding: '6px 14px',
                  borderRadius: 'var(--radius-md)',
                  border: '1px solid var(--mist)',
                  background: 'var(--pure-white)',
                  color: 'var(--slate)',
                  fontSize: 'var(--fs-sm)',
                  fontWeight: 500,
                  cursor: 'pointer',
                }}
              >
                Edit
              </button>
            )}
            <StatusBadge status={run.status} />
          </div>
        </div>

        {/* Score + progress (completed) */}
        {isCompleted && computedScore != null ? (
          <div style={{ display: 'flex', alignItems: 'center', gap: 32, marginBottom: 24 }}>
            <span style={{ fontSize: 48, fontWeight: 700, color: scoreColor, lineHeight: 1 }}>
              {computedScore}%
            </span>
            <div style={{ flex: 1, display: 'flex', flexDirection: 'column', gap: 4 }}>
              <span style={{ fontSize: 'var(--fs-sm)', color: 'var(--success)' }}>
                {doneCount} / {totalCount} cases complete
              </span>
              <div style={{ height: 8, background: 'var(--mist)', borderRadius: 'var(--radius-pill)', overflow: 'hidden' }}>
                <div style={{ height: '100%', width: `${totalCount > 0 ? (doneCount / totalCount) * 100 : 0}%`, background: 'var(--success)', borderRadius: 'var(--radius-pill)' }} />
              </div>
            </div>
          </div>
        ) : (
          <div style={{ marginBottom: 24, display: 'flex', flexDirection: 'column', gap: 4 }}>
            <span style={{ fontSize: 'var(--fs-sm)', color: 'var(--ash)' }}>
              {doneCount} / {totalCount} cases complete
            </span>
            <div style={{ height: 8, background: 'var(--mist)', borderRadius: 'var(--radius-pill)', overflow: 'hidden' }}>
              <div style={{ height: '100%', width: `${progressPct}%`, background: 'var(--glacier-blue)', borderRadius: 'var(--radius-pill)', transition: 'width 0.4s ease' }} />
            </div>
          </div>
        )}

        {/* Table */}
        <div style={{
          background: 'var(--pure-white)',
          border: '1px solid var(--mist)',
          borderRadius: 'var(--radius-lg)',
          boxShadow: 'var(--shadow-sm)',
          overflow: 'hidden',
          marginBottom: 24,
        }}>
          <div style={{
            display: 'grid',
            gridTemplateColumns: GRID,
            padding: '0 16px',
            height: 44,
            alignItems: 'center',
            background: 'var(--snow)',
            borderBottom: '1px solid var(--mist)',
          }}>
            {['Case', 'Score', 'Latency', 'Cost', 'Assertions'].map(col => (
              <span key={col} style={{
                fontSize: 'var(--fs-xs)',
                fontWeight: 600,
                color: 'var(--ash)',
                textTransform: 'uppercase',
                letterSpacing: '0.05em',
              }}>
                {col}
              </span>
            ))}
          </div>

          {cases.length === 0 ? (
            <div style={{ padding: '24px 16px', fontSize: 'var(--fs-sm)', color: 'var(--ash)' }}>
              No eval cases found for this skill.
            </div>
          ) : (
            cases.map((c, i) => (
              <CaseRow
                key={c.id}
                caseItem={c}
                isLast={i === cases.length - 1}
              />
            ))
          )}
        </div>

        {isCompleted && (
          <div style={{
            background: 'var(--pure-white)',
            border: '1px solid var(--mist)',
            borderRadius: 'var(--radius-lg)',
            padding: 20,
            display: 'flex',
            alignItems: 'center',
            gap: 40,
            marginBottom: 24,
          }}>
            <div style={{ display: 'flex', flexDirection: 'column', gap: 2 }}>
              <span style={{ fontSize: 'var(--fs-xs)', color: 'var(--ash)' }}>Overall Score</span>
              <span style={{ fontSize: 'var(--fs-xl)', fontWeight: 700, color: scoreColor }}>{computedScore ?? 0}%</span>
            </div>
            <div style={{ display: 'flex', flexDirection: 'column', gap: 2 }}>
              <span style={{ fontSize: 'var(--fs-xs)', color: 'var(--ash)' }}>Pass Rate</span>
              <span style={{ fontSize: 'var(--fs-lg)', fontWeight: 600, color: 'var(--slate)' }}>{passedAssertions}/{totalAssertions}</span>
            </div>
            <div style={{ display: 'flex', flexDirection: 'column', gap: 2 }}>
              <span style={{ fontSize: 'var(--fs-xs)', color: 'var(--ash)' }}>Avg Latency</span>
              <span style={{ fontSize: 'var(--fs-lg)', fontWeight: 500, color: 'var(--slate)', fontFamily: 'var(--font-mono)' }}>{avgLatency.toFixed(1)}s</span>
            </div>
            <div style={{ display: 'flex', flexDirection: 'column', gap: 2 }}>
              <span style={{ fontSize: 'var(--fs-xs)', color: 'var(--ash)' }}>Total Cost</span>
              <span style={{ fontSize: 'var(--fs-lg)', fontWeight: 500, color: 'var(--slate)', fontFamily: 'var(--font-mono)' }}>${totalCost.toFixed(2)}</span>
            </div>
          </div>
        )}

        {/* Footer */}
        <div style={{
          display: 'flex',
          alignItems: 'center',
          justifyContent: 'space-between',
        }}>
          <span style={{ fontSize: 'var(--fs-xs)', color: 'var(--ash)' }}>
            {run.status === 'running'
              ? `Evaluating case ${runningIndex} of ${totalCount}…`
              : run.status === 'completed'
              ? `Completed ${totalCount} of ${totalCount} cases`
              : run.status === 'failed'
              ? 'Run failed'
              : `${totalCount} cases ready to run`}
          </span>

          {run.status === 'draft' ? (
            <button
              onClick={handleLaunch}
              disabled={launching}
              style={{
                display: 'flex', alignItems: 'center', gap: 8,
                padding: '9px 20px',
                borderRadius: 'var(--radius-md)',
                border: 'none',
                background: 'var(--glacier-blue)',
                color: '#fff',
                fontSize: 'var(--fs-sm)',
                fontWeight: 600,
                cursor: launching ? 'not-allowed' : 'pointer',
                opacity: launching ? 0.6 : 1,
              }}
            >
              {launching ? 'Launching…' : 'Launch Evaluation'}
            </button>
          ) : run.status === 'running' ? (
            <button
              onClick={handleCancel}
              disabled={cancelling}
              style={{
                padding: '9px 20px',
                borderRadius: 'var(--radius-md)',
                border: 'none',
                background: 'var(--error)',
                color: '#fff',
                fontSize: 'var(--fs-sm)',
                fontWeight: 600,
                cursor: cancelling ? 'not-allowed' : 'pointer',
                opacity: cancelling ? 0.6 : 1,
              }}
            >
              {cancelling ? 'Cancelling…' : 'Cancel Run'}
            </button>
          ) : run.status === 'failed' ? (
            <div style={{ display: 'flex', gap: 8 }}>
              <button
                onClick={() => navigate('/runs')}
                style={{
                  padding: '9px 20px',
                  borderRadius: 'var(--radius-md)',
                  border: '1px solid var(--mist)',
                  background: 'var(--pure-white)',
                  color: 'var(--slate)',
                  fontSize: 'var(--fs-sm)',
                  fontWeight: 500,
                  cursor: 'pointer',
                }}
              >
                Back to Runs
              </button>
              <button
                onClick={handleRestart}
                disabled={restarting}
                style={{
                  padding: '9px 20px',
                  borderRadius: 'var(--radius-md)',
                  border: 'none',
                  background: 'var(--glacier-blue)',
                  color: '#fff',
                  fontSize: 'var(--fs-sm)',
                  fontWeight: 600,
                  cursor: restarting ? 'not-allowed' : 'pointer',
                  opacity: restarting ? 0.6 : 1,
                }}
              >
                {restarting ? 'Restarting…' : 'Restart Run'}
              </button>
            </div>
          ) : (
            <div style={{ display: 'flex', gap: 8 }}>
              <button
                onClick={() => navigate('/runs')}
                style={{ padding: '9px 20px', borderRadius: 'var(--radius-md)', border: '1px solid var(--mist)', background: 'var(--pure-white)', color: 'var(--slate)', fontSize: 'var(--fs-sm)', fontWeight: 500, cursor: 'pointer' }}
              >
                Back to Runs
              </button>
              <button
                onClick={handleRestart}
                disabled={restarting}
                style={{ padding: '9px 20px', borderRadius: 'var(--radius-md)', border: 'none', background: 'var(--glacier-blue)', color: '#fff', fontSize: 'var(--fs-sm)', fontWeight: 600, cursor: restarting ? 'not-allowed' : 'pointer', opacity: restarting ? 0.6 : 1 }}
              >
                {restarting ? 'Restarting…' : 'Restart Run'}
              </button>
            </div>
          )}
        </div>

      </div>
    </div>
  )
}

// ── Case row ─────────────────────────────────────────────────

function CaseRow({ caseItem, isLast }: {
  caseItem: RunCase
  isLast: boolean
}) {
  const [expanded, setExpanded] = useState(false)
  const isDone = caseItem.caseStatus === 'done' || caseItem.caseStatus === 'failed'
  const hasDetail = isDone || !!caseItem.prompt
  const assertions = Array.isArray(caseItem.assertions) ? caseItem.assertions : []
  const passedCount = assertions.filter(a => a.passed).length
  const totalCount = assertions.length
  const llmResponse = caseItem.llmResponse == null ? '' : String(caseItem.llmResponse)
  const errorMessage = caseItem.errorMessage == null ? '' : String(caseItem.errorMessage)

  return (
    <div style={{ borderBottom: isLast && !expanded ? 'none' : '1px solid var(--mist)' }}>
      <div
        style={{
          display: 'grid',
          gridTemplateColumns: GRID,
          padding: '0 16px',
          height: 48,
          alignItems: 'center',
          background: caseItem.caseStatus === 'running' ? '#FFFBEB' : 'var(--pure-white)',
          cursor: hasDetail ? 'pointer' : 'default',
        }}
        onClick={() => hasDetail && setExpanded(e => !e)}
      >
        <span style={{
          display: 'flex', alignItems: 'center', gap: 6,
          fontSize: 'var(--fs-sm)',
          fontWeight: caseItem.caseStatus === 'running' ? 600 : 400,
          color: 'var(--slate)',
        }}>
          {hasDetail && (
            <span style={{
              fontSize: 10, color: 'var(--ash)',
              transition: 'transform 0.15s', display: 'inline-block',
              transform: expanded ? 'rotate(90deg)' : 'rotate(0deg)',
            }}>
              ▶
            </span>
          )}
          {caseItem.name}
        </span>

        <div>
          {isDone && caseItem.score != null ? (
            <ScoreBar score={caseItem.score} />
          ) : (
            <span style={{ fontSize: 'var(--fs-sm)', color: 'var(--mist)' }}>—</span>
          )}
        </div>

        <span style={{ fontSize: 'var(--fs-sm)', fontFamily: 'var(--font-mono)', color: isDone ? 'var(--slate)' : 'var(--mist)' }}>
          {isDone && caseItem.latencySeconds != null ? `${caseItem.latencySeconds.toFixed(1)}s` : '—'}
        </span>

        <span style={{ fontSize: 'var(--fs-sm)', fontFamily: 'var(--font-mono)', color: isDone ? 'var(--slate)' : 'var(--mist)' }}>
          {isDone && caseItem.costDollars != null ? `$${caseItem.costDollars.toFixed(2)}` : '—'}
        </span>

        <div style={{ display: 'flex', alignItems: 'center' }}>
          {isDone && totalCount > 0 ? (
            <AssertionChip passed={passedCount} total={totalCount} />
          ) : caseItem.caseStatus === 'running' ? (
            <span style={{ display: 'inline-flex', alignItems: 'center', gap: 4, fontSize: 'var(--fs-xs)', fontWeight: 500, padding: '3px 10px', borderRadius: 'var(--radius-pill)', background: 'var(--warning-bg)', color: 'var(--warning)' }}>
              <PulsingDot />
              Running
            </span>
          ) : (
            <span style={{ fontSize: 'var(--fs-sm)', color: 'var(--mist)' }}>—</span>
          )}
        </div>
      </div>

      {expanded && hasDetail && (
        <div style={{ background: 'var(--snow)', borderTop: '1px solid var(--mist)' }}>
{llmResponse && (
        <>
          <div style={{ padding: '8px 16px' }}>
            <span style={sectionLabelStyle}>AI Output</span>
          </div>
          <div style={{ padding: '0 16px 12px' }}>
            <CodeBlock content={llmResponse} />
              </div>
            </>
          )}

          {(assertions.length > 0 || errorMessage) && (
            <>
              <div style={{ padding: '8px 16px', borderTop: llmResponse ? '1px solid var(--mist)' : undefined }}>
                <span style={sectionLabelStyle}>Assertions</span>
              </div>
              {errorMessage && (
                <div style={{ display: 'flex', alignItems: 'flex-start', gap: 10, padding: '10px 12px', margin: '0 16px 8px', background: 'var(--error-bg)', border: '1px solid var(--error)', borderRadius: 'var(--radius-md)' }}>
                  <span style={{ color: 'var(--error)', fontWeight: 700, flexShrink: 0 }}>✗</span>
                  <div>
                    <div style={{ fontSize: 'var(--fs-xs)', fontWeight: 600, color: 'var(--error)', marginBottom: 2 }}>Case error</div>
                    <span style={{ fontSize: 'var(--fs-sm)', color: 'var(--error)', fontFamily: 'monospace', wordBreak: 'break-word' }}>{errorMessage}</span>
                  </div>
                </div>
              )}
              {assertions.map((a, i) => (
                <div key={i} style={{ display: 'flex', alignItems: 'center', gap: 10, padding: '0 16px', height: 36, background: 'var(--pure-white)', borderBottom: '1px solid var(--mist)' }}>
                  <div style={{ width: 20, height: 20, borderRadius: 'var(--radius-pill)', flexShrink: 0, display: 'flex', alignItems: 'center', justifyContent: 'center', background: a.passed ? 'var(--success-bg)' : 'var(--error-bg)' }}>
                    {a.passed ? (
                      <svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="var(--success)" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round">
                        <polyline points="20 6 9 17 4 12" />
                      </svg>
                    ) : (
                      <svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="var(--error)" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round">
                        <line x1="18" y1="6" x2="6" y2="18" />
                        <line x1="6" y1="6" x2="18" y2="18" />
                      </svg>
                    )}
                  </div>
                  <span style={{ fontSize: 'var(--fs-sm)', color: 'var(--slate)', flex: 1 }}>{a.text}</span>
                </div>
              ))}
            </>
          )}
        </div>
      )}
    </div>
  )
}

function AssertionChip({ passed, total }: { passed: number; total: number }) {
  const ratio = total > 0 ? passed / total : 0
  const bg = ratio === 1 ? 'var(--success)' : ratio >= 0.5 ? 'var(--warning)' : 'var(--error)'

  return (
    <span style={{ display: 'inline-flex', alignItems: 'center', justifyContent: 'center', padding: '4px 12px', borderRadius: 'var(--radius-pill)', background: bg, color: '#fff', fontSize: 'var(--fs-xs)', fontFamily: 'var(--font-mono)', fontWeight: 600 }}>
      {passed}/{total}
    </span>
  )
}

function CodeBlock({ content }: { content: string }) {
  return (
    <div style={{ display: 'flex', background: 'var(--snow)', border: '1px solid var(--mist)', borderRadius: 'var(--radius-md)', overflow: 'hidden' }}>
      <div style={{ width: 3, background: 'var(--royal-blue)', flexShrink: 0 }} />
      <div style={{ flex: 1, padding: '14px 16px', maxHeight: 300, overflowY: 'auto' }}>
        <pre style={{ margin: 0, whiteSpace: 'pre-wrap', wordBreak: 'break-word', fontSize: 'var(--fs-sm)', fontFamily: 'var(--font-mono)', color: 'var(--slate)' }}>
          {content}
        </pre>
      </div>
    </div>
  )
}

// ── Score bar ─────────────────────────────────────────────────

function ScoreBar({ score }: { score: number }) {
  const color = score >= 80 ? 'var(--success)' : score >= 50 ? 'var(--warning)' : 'var(--error)'

  return (
    <div style={{ display: 'flex', alignItems: 'center', gap: 8 }}>
      <div style={{
        flex: 1, height: 6,
        background: 'var(--mist)',
        borderRadius: 'var(--radius-pill)',
        overflow: 'hidden', maxWidth: 100,
      }}>
        <div style={{
          height: '100%', width: `${score}%`,
          background: color, borderRadius: 'var(--radius-pill)',
        }} />
      </div>
      <span style={{ fontSize: 'var(--fs-xs)', color: 'var(--ash)', minWidth: 32 }}>
        {score}%
      </span>
    </div>
  )
}

// ── Shared styles ────────────────────────────────────────────

const sectionLabelStyle: React.CSSProperties = {
  fontSize: 'var(--fs-xs)', fontWeight: 600, color: 'var(--ash)',
  marginBottom: 4, textTransform: 'uppercase', letterSpacing: '0.05em',
}
