import { useEffect, useState } from 'react'
import { useNavigate, useParams } from 'react-router-dom'

interface AssertionDto {
  id: string
  externalId: string
  text: string
  weight: number
}

interface EvalCaseDto {
  id: string
  externalId: number
  name?: string
  prompt: string
  expectedOutput?: string
  assertions: AssertionDto[]
}

interface EvalSuiteDto {
  id: string
  cases: EvalCaseDto[]
}

interface SkillVersionDto {
  id: string
  versionNumber: number
  frontmatter: string
  markdownBody: string
  sourceType?: string
  sourceRef?: string
  createdAt: string
}

interface SkillDetail {
  id: string
  name: string
  slug: string
  description?: string
  repositoryId: string
  repositoryName?: string
  latestVersion?: SkillVersionDto
  versions: SkillVersionDto[]
  versionCount: number
  evalSuite?: EvalSuiteDto
  createdAt: string
  updatedAt: string
}

type Tab = 'overview' | 'assertions' | 'versions'

function formatDate(iso: string) {
  return new Date(iso).toLocaleDateString('en-US', {
    month: 'short',
    day: 'numeric',
    year: 'numeric',
    hour: '2-digit',
    minute: '2-digit',
  })
}

function versionLabel(v: SkillVersionDto) {
  if (v.sourceType === 'repository_scan') return 'Initial import from repository scan'
  if (v.sourceRef) return `Imported from ${v.sourceRef}`
  return v.versionNumber === 1 ? 'Initial import from repository scan' : 'Updated from repository scan'
}

export default function SkillDetail() {
  const { id } = useParams<{ id: string }>()
  const navigate = useNavigate()
  const [skill, setSkill] = useState<SkillDetail | null>(null)
  const [loading, setLoading] = useState(true)
  const [notFound, setNotFound] = useState(false)
  const [activeTab, setActiveTab] = useState<Tab>('overview')
  const [copied, setCopied] = useState(false)

  useEffect(() => {
    if (!id) return
    fetch(`/api/skills/${id}`)
      .then(r => {
        if (r.status === 404) { setNotFound(true); return null }
        return r.ok ? r.json() : null
      })
      .then(data => { if (data) setSkill(data) })
      .finally(() => setLoading(false))
  }, [id])

  if (loading) {
    return (
      <div style={{ padding: 32, color: 'var(--ash)', fontSize: 'var(--fs-sm)' }}>Loading...</div>
    )
  }

  if (notFound || !skill) {
    return (
      <div style={{ padding: 32, color: 'var(--ash)', fontSize: 'var(--fs-sm)' }}>Skill not found.</div>
    )
  }

  const evalCaseCount = skill.evalSuite?.cases.length ?? 0
  const assertionCount = skill.evalSuite?.cases.reduce((sum, c) => sum + c.assertions.length, 0) ?? 0

  const codeContent = skill.latestVersion
    ? `---\n${skill.latestVersion.frontmatter}---\n\n${skill.latestVersion.markdownBody}`
    : ''

  function handleCopy() {
    navigator.clipboard.writeText(codeContent).then(() => {
      setCopied(true)
      setTimeout(() => setCopied(false), 1500)
    })
  }

  return (
    <div
      style={{
        maxWidth: 960,
        margin: '0 auto',
        padding: '32px 24px 80px',
        display: 'flex',
        flexDirection: 'column',
        gap: 24,
      }}
    >
      {/* Back link */}
      <button
        onClick={() => navigate('/skills')}
        style={{
          alignSelf: 'flex-start',
          background: 'none',
          border: 'none',
          color: 'var(--glacier-blue)',
          fontSize: 'var(--fs-sm)',
          cursor: 'pointer',
          padding: 0,
          display: 'flex',
          alignItems: 'center',
          gap: 4,
        }}
      >
        ← Back to Skills
      </button>

      {/* Header */}
      <div
        style={{
          display: 'flex',
          alignItems: 'flex-start',
          justifyContent: 'space-between',
          gap: 16,
        }}
      >
        <div style={{ display: 'flex', flexDirection: 'column', gap: 8, flex: 1, minWidth: 0 }}>
          {/* Title row */}
          <div style={{ display: 'flex', alignItems: 'center', gap: 10, flexWrap: 'wrap' }}>
            <h1
              style={{
                fontSize: 'var(--fs-xl)',
                fontWeight: 700,
                color: 'var(--slate)',
                margin: 0,
              }}
            >
              {skill.name}
            </h1>
            {skill.latestVersion && (
              <span
                style={{
                  fontSize: 'var(--fs-xs)',
                  fontWeight: 600,
                  color: 'var(--glacier-blue)',
                  background: 'var(--frost)',
                  padding: '2px 8px',
                  borderRadius: 'var(--radius-pill)',
                }}
              >
                v{skill.latestVersion.versionNumber}
              </span>
            )}
          </div>

          {/* Slug */}
          <p style={{ fontSize: 'var(--fs-xs)', color: 'var(--ash)', margin: 0 }}>
            {skill.repositoryName} / {skill.slug}
          </p>

          {/* Description */}
          {skill.description && (
            <p
              style={{
                fontSize: 'var(--fs-sm)',
                color: 'var(--ash)',
                margin: 0,
                lineHeight: 1.5,
                maxWidth: 600,
              }}
            >
              {skill.description}
            </p>
          )}

          {/* Meta badges */}
          <div style={{ display: 'flex', gap: 8, flexWrap: 'wrap' }}>
            {skill.repositoryName && (
              <span
                style={{
                  fontSize: 'var(--fs-xs)',
                  color: 'var(--ash)',
                  background: 'var(--snow)',
                  padding: '3px 10px',
                  borderRadius: 'var(--radius-pill)',
                  border: '1px solid var(--mist)',
                }}
              >
                {skill.repositoryName}
              </span>
            )}
            <span
              style={{
                fontSize: 'var(--fs-xs)',
                color: 'var(--ash)',
                background: 'var(--snow)',
                padding: '3px 10px',
                borderRadius: 'var(--radius-pill)',
                border: '1px solid var(--mist)',
              }}
            >
              {evalCaseCount} eval case{evalCaseCount !== 1 ? 's' : ''}
            </span>
            <span
              style={{
                fontSize: 'var(--fs-xs)',
                color: 'var(--ash)',
                background: 'var(--snow)',
                padding: '3px 10px',
                borderRadius: 'var(--radius-pill)',
                border: '1px solid var(--mist)',
              }}
            >
              {assertionCount} assertion{assertionCount !== 1 ? 's' : ''}
            </span>
          </div>
        </div>

        {/* Actions */}
        <div style={{ display: 'flex', gap: 8, flexShrink: 0 }}>
          <button
            style={{
              padding: '8px 18px',
              borderRadius: 'var(--radius-md)',
              border: 'none',
              background: 'var(--glacier-blue)',
              color: 'var(--pure-white)',
              fontSize: 'var(--fs-sm)',
              fontWeight: 600,
              cursor: 'pointer',
            }}
          >
            Run Eval
          </button>
          <button
            style={{
              padding: '8px 18px',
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
        </div>
      </div>

      {/* Tabs */}
      <div style={{ borderBottom: '1px solid var(--mist)', display: 'flex', gap: 0 }}>
        {(['overview', 'assertions', 'versions'] as Tab[]).map(tab => (
          <button
            key={tab}
            onClick={() => setActiveTab(tab)}
            style={{
              padding: '10px 16px',
              border: 'none',
              background: 'none',
              fontSize: 'var(--fs-sm)',
              fontWeight: activeTab === tab ? 600 : 400,
              color: activeTab === tab ? 'var(--glacier-blue)' : 'var(--ash)',
              borderBottom: activeTab === tab ? '2px solid var(--glacier-blue)' : '2px solid transparent',
              marginBottom: -1,
              cursor: 'pointer',
              textTransform: 'capitalize',
            }}
          >
            {tab}
          </button>
        ))}
      </div>

      {/* ── Overview tab ── */}
      {activeTab === 'overview' && (
        <>
          {skill.latestVersion ? (
            <div
              style={{
                background: 'var(--slate)',
                borderRadius: 'var(--radius-lg)',
                padding: 24,
                display: 'flex',
                flexDirection: 'column',
                gap: 16,
              }}
            >
              <div
                style={{
                  display: 'flex',
                  justifyContent: 'space-between',
                  alignItems: 'center',
                }}
              >
                <span style={{ fontFamily: 'var(--font-mono)', fontSize: 11, color: '#6B7A90' }}>
                  SKILL.md · frontmatter
                </span>
                <button
                  onClick={handleCopy}
                  style={{
                    background: 'none',
                    border: '1px solid #334155',
                    color: '#94A3B8',
                    borderRadius: 'var(--radius-sm)',
                    padding: '3px 12px',
                    fontSize: 11,
                    cursor: 'pointer',
                  }}
                >
                  {copied ? 'Copied!' : 'Copy'}
                </button>
              </div>
              <pre
                style={{
                  fontFamily: 'var(--font-mono)',
                  fontSize: 13,
                  color: '#CBD5E1',
                  whiteSpace: 'pre-wrap',
                  overflowX: 'auto',
                  lineHeight: 1.7,
                  margin: 0,
                }}
              >
                {codeContent}
              </pre>
            </div>
          ) : (
            <p style={{ color: 'var(--ash)', fontSize: 'var(--fs-sm)' }}>No version available yet.</p>
          )}
        </>
      )}

      {/* ── Assertions tab ── */}
      {activeTab === 'assertions' && (
        <div style={{ display: 'flex', flexDirection: 'column', gap: 16 }}>
          {(!skill.evalSuite || skill.evalSuite.cases.length === 0) ? (
            <p style={{ color: 'var(--ash)', fontSize: 'var(--fs-sm)' }}>No eval cases defined for this skill.</p>
          ) : (
            skill.evalSuite.cases.map((evalCase, idx) => (
              <div
                key={evalCase.id}
                style={{
                  background: 'var(--pure-white)',
                  border: '1px solid var(--mist)',
                  borderRadius: 'var(--radius-lg)',
                  padding: 20,
                  display: 'flex',
                  flexDirection: 'column',
                  gap: 16,
                }}
              >
                {/* Case header */}
                <div style={{ display: 'flex', alignItems: 'center', gap: 10 }}>
                  <span
                    style={{
                      width: 28,
                      height: 28,
                      borderRadius: '50%',
                      background: 'var(--glacier-blue)',
                      color: 'var(--pure-white)',
                      fontSize: 'var(--fs-xs)',
                      fontWeight: 700,
                      display: 'flex',
                      alignItems: 'center',
                      justifyContent: 'center',
                      flexShrink: 0,
                    }}
                  >
                    {idx + 1}
                  </span>
                  <span
                    style={{
                      fontSize: 'var(--fs-sm)',
                      fontWeight: 600,
                      color: 'var(--slate)',
                      flex: 1,
                    }}
                  >
                    {evalCase.name ?? `Case ${evalCase.externalId}`}
                  </span>
                </div>

                {/* Prompt */}
                <div>
                  <p
                    style={{
                      fontSize: 11,
                      fontWeight: 600,
                      color: 'var(--ash)',
                      letterSpacing: '0.06em',
                      textTransform: 'uppercase',
                      marginBottom: 6,
                    }}
                  >
                    Prompt
                  </p>
                  <p
                    style={{
                      fontSize: 'var(--fs-xs)',
                      color: 'var(--slate)',
                      lineHeight: 1.6,
                      background: 'var(--snow)',
                      padding: '10px 14px',
                      borderRadius: 'var(--radius-md)',
                      margin: 0,
                    }}
                  >
                    {evalCase.prompt}
                  </p>
                </div>

                {/* Assertions */}
                {evalCase.assertions.length > 0 && (
                  <div>
                    <p
                      style={{
                        fontSize: 11,
                        fontWeight: 600,
                        color: 'var(--ash)',
                        letterSpacing: '0.06em',
                        textTransform: 'uppercase',
                        marginBottom: 6,
                      }}
                    >
                      Assertions
                    </p>
                    <div
                      style={{
                        border: '1px solid var(--mist)',
                        borderRadius: 'var(--radius-md)',
                        overflow: 'hidden',
                      }}
                    >
                      {evalCase.assertions.map((assertion, aIdx) => (
                        <div
                          key={assertion.id}
                          style={{
                            display: 'flex',
                            alignItems: 'center',
                            gap: 10,
                            padding: '10px 14px',
                            borderTop: aIdx > 0 ? '1px solid var(--mist)' : 'none',
                            background: 'var(--pure-white)',
                          }}
                        >
                          <span
                            style={{
                              width: 14,
                              height: 14,
                              borderRadius: '50%',
                              background: 'var(--mist)',
                              flexShrink: 0,
                            }}
                          />
                          <span style={{ fontSize: 'var(--fs-xs)', color: 'var(--slate)', flex: 1 }}>
                            {assertion.text}
                          </span>
                        </div>
                      ))}
                    </div>
                  </div>
                )}
              </div>
            ))
          )}
        </div>
      )}

      {/* ── Versions tab ── */}
      {activeTab === 'versions' && (
        <div style={{ display: 'flex', flexDirection: 'column', gap: 12 }}>
          <p
            style={{
              fontSize: 11,
              fontWeight: 600,
              color: 'var(--ash)',
              letterSpacing: '0.06em',
              textTransform: 'uppercase',
              margin: 0,
            }}
          >
            Version Source &amp; Changes
          </p>
          {skill.versions.length === 0 ? (
            <p style={{ color: 'var(--ash)', fontSize: 'var(--fs-sm)' }}>No versions available.</p>
          ) : (
            skill.versions.map(v => (
              <div
                key={v.id}
                style={{
                  display: 'flex',
                  alignItems: 'center',
                  gap: 14,
                  padding: '12px 16px',
                  background: 'var(--pure-white)',
                  border: '1px solid var(--mist)',
                  borderRadius: 'var(--radius-lg)',
                }}
              >
                <span
                  style={{
                    fontSize: 'var(--fs-xs)',
                    fontWeight: 700,
                    color: 'var(--pure-white)',
                    background: 'var(--glacier-blue)',
                    padding: '2px 8px',
                    borderRadius: 'var(--radius-sm)',
                    flexShrink: 0,
                  }}
                >
                  v{v.versionNumber}
                </span>
                <span style={{ fontSize: 'var(--fs-xs)', color: 'var(--ash)', flexShrink: 0 }}>
                  {formatDate(v.createdAt)}
                </span>
                <span style={{ fontSize: 'var(--fs-xs)', color: 'var(--slate)', flex: 1 }}>
                  {versionLabel(v)}
                </span>
              </div>
            ))
          )}
        </div>
      )}
    </div>
  )
}
