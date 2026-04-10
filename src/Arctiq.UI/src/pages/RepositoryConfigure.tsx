import { useEffect, useState } from 'react'
import { useNavigate, useParams } from 'react-router-dom'

// ── Types ────────────────────────────────────────────────────
interface Repository {
  id: string
  provider: string
  displayName: string
  url: string
  organization?: string
  defaultBranch: string
  skillsPath?: string
  status: string
  description?: string
  isPrivate: boolean
  stars?: number
  hasToken: boolean
  createdAt: string
  updatedAt: string
}

interface FormState {
  displayName: string
  url: string
  token: string
  organization: string
  defaultBranch: string
  skillsPath: string
}

const providerLabel: Record<string, string> = {
  github: 'GitHub',
  gitlab: 'GitLab',
  bitbucket: 'Bitbucket',
  'azure-devops': 'Azure DevOps',
}

const providerAuthHelp: Record<string, string> = {
  github:
    'Generate a Fine-grained Personal Access Token (PAT) with App scope or GitHub App installation.',
  gitlab:
    'Create a Personal Access Token or Deploy Token with read_repository scope.',
  bitbucket:
    'Use App Passwords or Repository Access Tokens — Read permissions.',
  'azure-devops':
    'Azure DevOps requires a Personal Access Token (PAT) with Code > Read scope. Organization required.',
}

const providerTokenLabel: Record<string, string> = {
  github: 'Personal Access Token',
  gitlab: 'Access Token',
  bitbucket: 'App Password',
  'azure-devops': 'Personal Access Token (PAT)',
}

// ── Info box component ───────────────────────────────────────
function InfoBox({ color, children }: { color: 'blue' | 'amber'; children: React.ReactNode }) {
  const styles = {
    blue: { bg: '#EFF6FF', border: '#BFDBFE', fg: '#1E40AF' },
    amber: { bg: '#FFFBEB', border: '#FDE68A', fg: '#92400E' },
  }
  const s = styles[color]
  return (
    <div
      style={{
        padding: '10px 14px',
        borderRadius: 'var(--radius-md)',
        background: s.bg,
        border: `1px solid ${s.border}`,
        fontSize: 'var(--fs-xs)',
        color: s.fg,
        lineHeight: 1.5,
      }}
    >
      {children}
    </div>
  )
}

// ── Provider requirements sidebar ────────────────────────────
function ProviderRequirements({ active }: { active: string }) {
  const reqs: Record<string, string> = {
    github: 'Fine-grained Personal Access Token (PAT) with App scope or GitHub App installation.',
    gitlab: 'Personal Access Token or Deploy Token with read_repository scope.',
    bitbucket: 'App Passwords or Repository Access Tokens — Read permissions.',
    'azure-devops': 'Personal Access Token (PAT) with Code > Read scope. Organization required.',
  }

  return (
    <div
      style={{
        background: 'var(--pure-white)',
        border: '1px solid var(--mist)',
        borderRadius: 'var(--radius-xl)',
        padding: 24,
        display: 'flex',
        flexDirection: 'column',
        gap: 16,
      }}
    >
      <h3
        style={{
          fontSize: 'var(--fs-sm)',
          fontWeight: 600,
          color: 'var(--slate)',
        }}
      >
        Provider Requirements
      </h3>
      {Object.entries(reqs).map(([key, text]) => (
        <div key={key} style={{ display: 'flex', flexDirection: 'column', gap: 4 }}>
          <span
            style={{
              fontSize: 'var(--fs-xs)',
              fontWeight: 600,
              color: key === active ? 'var(--glacier-blue)' : 'var(--ash)',
              textDecoration: key === active ? 'underline' : 'none',
            }}
          >
            {providerLabel[key]}
          </span>
          <span style={{ fontSize: 'var(--fs-xs)', color: 'var(--ash)', lineHeight: 1.4 }}>
            {text}
          </span>
        </div>
      ))}

      <div style={{ borderTop: '1px solid var(--mist)', paddingTop: 16 }}>
        <InfoBox color="amber">
          <strong>Security</strong>
          <br />
          Tokens are encrypted at rest with AES-256 and never logged.
          Arctiq only reads skill definition files — no code access is required.
          You can revoke access at any time from this settings page.
        </InfoBox>
      </div>
    </div>
  )
}

// ── Main page ────────────────────────────────────────────────
export default function RepositoryConfigure() {
  const { id } = useParams<{ id: string }>()
  const navigate = useNavigate()

  const [repo, setRepo] = useState<Repository | null>(null)
  const [loading, setLoading] = useState(!!id)
  const [form, setForm] = useState<FormState>({
    displayName: '',
    url: '',
    token: '',
    organization: '',
    defaultBranch: 'main',
    skillsPath: '/skills',
  })
  const [testResult, setTestResult] = useState<{
    success: boolean
    message: string
  } | null>(null)
  const [saving, setSaving] = useState(false)
  const [testing, setTesting] = useState(false)
  const [scanning, setScanning] = useState(false)
  const [scanResult, setScanResult] = useState<{
    skillsFound: number
    skillsImported: number
    skillsUpdated: number
    errors: string[]
  } | null>(null)

  useEffect(() => {
    if (id) {
      fetch(`/api/repositories/${id}`)
        .then(r => (r.ok ? r.json() : null))
        .then((data: Repository | null) => {
          if (data) {
            setRepo(data)
            setForm({
              displayName: data.displayName,
              url: data.url,
              token: '',
              organization: data.organization ?? '',
              defaultBranch: data.defaultBranch,
              skillsPath: data.skillsPath ?? '/skills',
            })
          }
        })
        .finally(() => setLoading(false))
    }
  }, [id])

  async function handleTestConnection() {
    if (!id) return
    setTesting(true)
    setTestResult(null)

    try {
      const resp = await fetch('/api/repositories/test', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({
          repositoryId: id,
          provider: repo?.provider,
          url: form.url,
          token: form.token || undefined,
        }),
      })
      if (resp.ok) {
        const result = await resp.json()
        setTestResult(result)
        if (result.success) {
          const repoResp = await fetch(`/api/repositories/${id}`)
          if (repoResp.ok) setRepo(await repoResp.json())
        }
      }
    } catch {
      setTestResult({ success: false, message: 'Network error.' })
    } finally {
      setTesting(false)
    }
  }

  async function handleSave() {
    if (!id) return
    setSaving(true)
    try {
      const resp = await fetch(`/api/repositories/${id}`, {
        method: 'PUT',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({
          displayName: form.displayName || undefined,
          url: form.url || undefined,
          token: form.token || undefined,
          organization: form.organization || undefined,
          defaultBranch: form.defaultBranch,
          skillsPath: form.skillsPath,
        }),
      })
      if (resp.ok) {
        navigate('/repositories')
      }
    } finally {
      setSaving(false)
    }
  }

  async function handleDelete() {
    if (!id) return
    if (!window.confirm('Remove this repository? This cannot be undone.')) return
    await fetch(`/api/repositories/${id}`, { method: 'DELETE' })
    navigate('/repositories')
  }

  async function handleScan() {
    if (!id) return
    setScanning(true)
    setScanResult(null)
    try {
      const resp = await fetch(`/api/repositories/${id}/scan`, { method: 'POST' })
      if (resp.ok) {
        setScanResult(await resp.json())
      } else {
        setScanResult({ skillsFound: 0, skillsImported: 0, skillsUpdated: 0, errors: ['Scan failed. Check connection and try again.'] })
      }
    } catch {
      setScanResult({ skillsFound: 0, skillsImported: 0, skillsUpdated: 0, errors: ['Network error.'] })
    } finally {
      setScanning(false)
    }
  }

  if (loading) {
    return (
      <div style={{ maxWidth: 960, margin: '0 auto', padding: '32px 24px', color: 'var(--ash)' }}>
        Loading...
      </div>
    )
  }

  if (id && !repo) {
    return (
      <div style={{ maxWidth: 960, margin: '0 auto', padding: '32px 24px', color: 'var(--error)' }}>
        Repository not found.
      </div>
    )
  }

  const provider = repo?.provider ?? 'github'
  const showOrg = provider === 'azure-devops'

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
        onClick={() => navigate('/repositories')}
        style={{
          alignSelf: 'flex-start',
          background: 'none',
          border: 'none',
          color: 'var(--glacier-blue)',
          fontSize: 'var(--fs-sm)',
          cursor: 'pointer',
          padding: 0,
          fontWeight: 500,
        }}
      >
        ← Back to repositories
      </button>

      {/* Header */}
      <div>
        <h1
          style={{
            fontSize: 'var(--fs-xl)',
            fontWeight: 700,
            color: 'var(--slate)',
            marginBottom: 6,
          }}
        >
          Configure Connection
        </h1>
        <p style={{ fontSize: 'var(--fs-sm)', color: 'var(--ash)' }}>
          Set up authentication and import settings for this repository.
        </p>
      </div>

      {/* Two-column layout */}
      <div style={{ display: 'flex', gap: 32, alignItems: 'flex-start' }}>
        {/* Left column — form */}
        <div
          style={{
            flex: 1,
            display: 'flex',
            flexDirection: 'column',
            gap: 24,
          }}
        >
          {/* Repo info card */}
          {repo && (
            <div
              style={{
                display: 'flex',
                alignItems: 'center',
                gap: 12,
                padding: '14px 18px',
                background: 'var(--pure-white)',
                border: '1px solid var(--mist)',
                borderRadius: 'var(--radius-lg)',
              }}
            >
              <span
                style={{
                  width: 8,
                  height: 8,
                  borderRadius: '50%',
                  background:
                    repo.status === 'connected'
                      ? 'var(--success)'
                      : repo.status === 'error'
                        ? 'var(--error)'
                        : 'var(--warning)',
                  flexShrink: 0,
                }}
              />
              <div>
                <span
                  style={{
                    fontSize: 'var(--fs-sm)',
                    fontWeight: 600,
                    color: 'var(--slate)',
                  }}
                >
                  {repo.displayName}
                </span>
                <div
                  style={{
                    fontSize: 'var(--fs-xs)',
                    color: 'var(--ash)',
                  }}
                >
                  {providerLabel[repo.provider]} &middot; {repo.defaultBranch}
                </div>
              </div>
            </div>
          )}

          {/* Repository details section */}
          <div
            style={{
              background: 'var(--pure-white)',
              border: '1px solid var(--mist)',
              borderRadius: 'var(--radius-xl)',
              padding: 24,
              display: 'flex',
              flexDirection: 'column',
              gap: 16,
            }}
          >
            <h2
              style={{
                fontSize: 'var(--fs-base)',
                fontWeight: 600,
                color: 'var(--slate)',
              }}
            >
              📁 Repository Details
            </h2>

            <div style={{ display: 'flex', flexDirection: 'column', gap: 6 }}>
              <label style={{ fontSize: 'var(--fs-xs)', fontWeight: 600, color: 'var(--slate)' }}>
                Display Name
              </label>
              <input
                type="text"
                placeholder="e.g. acme-corp / my-skills"
                value={form.displayName}
                onChange={e => setForm(f => ({ ...f, displayName: e.target.value }))}
                style={{
                  padding: '10px 14px',
                  borderRadius: 'var(--radius-md)',
                  border: '1px solid var(--mist)',
                  fontSize: 'var(--fs-sm)',
                  color: 'var(--slate)',
                  outline: 'none',
                }}
                onFocus={e => (e.currentTarget.style.borderColor = 'var(--glacier-blue)')}
                onBlur={e => (e.currentTarget.style.borderColor = 'var(--mist)')}
              />
            </div>

            <div style={{ display: 'flex', flexDirection: 'column', gap: 6 }}>
              <label style={{ fontSize: 'var(--fs-xs)', fontWeight: 600, color: 'var(--slate)' }}>
                Repository URL
              </label>
              <input
                type="text"
                placeholder="https://github.com/owner/repo"
                value={form.url}
                onChange={e => setForm(f => ({ ...f, url: e.target.value }))}
                style={{
                  padding: '10px 14px',
                  borderRadius: 'var(--radius-md)',
                  border: '1px solid var(--mist)',
                  fontSize: 'var(--fs-sm)',
                  fontFamily: 'var(--font-mono)',
                  color: 'var(--slate)',
                  outline: 'none',
                }}
                onFocus={e => (e.currentTarget.style.borderColor = 'var(--glacier-blue)')}
                onBlur={e => (e.currentTarget.style.borderColor = 'var(--mist)')}
              />
            </div>
          </div>

          {/* Authentication section */}
          <div
            style={{
              background: 'var(--pure-white)',
              border: '1px solid var(--mist)',
              borderRadius: 'var(--radius-xl)',
              padding: 24,
              display: 'flex',
              flexDirection: 'column',
              gap: 16,
            }}
          >
            <h2
              style={{
                fontSize: 'var(--fs-base)',
                fontWeight: 600,
                color: 'var(--slate)',
              }}
            >
              🔒 Authentication
            </h2>

            <InfoBox color="amber">ⓘ {providerAuthHelp[provider]}</InfoBox>

            {/* Token field */}
            <div style={{ display: 'flex', flexDirection: 'column', gap: 6 }}>
              <label
                style={{
                  fontSize: 'var(--fs-xs)',
                  fontWeight: 600,
                  color: 'var(--slate)',
                }}
              >
                {providerTokenLabel[provider]} *
              </label>
              <input
                type="password"
                placeholder={repo?.hasToken ? '••••••••••••••••' : 'Enter token...'}
                value={form.token}
                onChange={e => setForm(f => ({ ...f, token: e.target.value }))}
                style={{
                  padding: '10px 14px',
                  borderRadius: 'var(--radius-md)',
                  border: '1px solid var(--mist)',
                  fontSize: 'var(--fs-sm)',
                  fontFamily: 'var(--font-mono)',
                  color: 'var(--slate)',
                  outline: 'none',
                }}
                onFocus={e => (e.currentTarget.style.borderColor = 'var(--glacier-blue)')}
                onBlur={e => (e.currentTarget.style.borderColor = 'var(--mist)')}
              />
              <span style={{ fontSize: 11, color: 'var(--ash)' }}>
                Generate a token at your provider&apos;s settings page.
              </span>
            </div>

            {/* Organization (Azure DevOps) */}
            {showOrg && (
              <div style={{ display: 'flex', flexDirection: 'column', gap: 6 }}>
                <label
                  style={{
                    fontSize: 'var(--fs-xs)',
                    fontWeight: 600,
                    color: 'var(--slate)',
                  }}
                >
                  Organization *
                </label>
                <input
                  type="text"
                  placeholder="acme-corp"
                  value={form.organization}
                  onChange={e => setForm(f => ({ ...f, organization: e.target.value }))}
                  style={{
                    padding: '10px 14px',
                    borderRadius: 'var(--radius-md)',
                    border: '1px solid var(--mist)',
                    fontSize: 'var(--fs-sm)',
                    color: 'var(--slate)',
                    outline: 'none',
                  }}
                  onFocus={e => (e.currentTarget.style.borderColor = 'var(--glacier-blue)')}
                  onBlur={e => (e.currentTarget.style.borderColor = 'var(--mist)')}
                />
              </div>
            )}
          </div>

          {/* Import settings section */}
          <div
            style={{
              background: 'var(--pure-white)',
              border: '1px solid var(--mist)',
              borderRadius: 'var(--radius-xl)',
              padding: 24,
              display: 'flex',
              flexDirection: 'column',
              gap: 16,
            }}
          >
            <h2
              style={{
                fontSize: 'var(--fs-base)',
                fontWeight: 600,
                color: 'var(--slate)',
              }}
            >
              📥 Import Settings
            </h2>

            <div style={{ display: 'flex', flexDirection: 'column', gap: 6 }}>
              <label
                style={{ fontSize: 'var(--fs-xs)', fontWeight: 600, color: 'var(--slate)' }}
              >
                Default Branch
              </label>
              <input
                type="text"
                value={form.defaultBranch}
                onChange={e => setForm(f => ({ ...f, defaultBranch: e.target.value }))}
                style={{
                  padding: '10px 14px',
                  borderRadius: 'var(--radius-md)',
                  border: '1px solid var(--mist)',
                  fontSize: 'var(--fs-sm)',
                  fontFamily: 'var(--font-mono)',
                  color: 'var(--slate)',
                  outline: 'none',
                }}
                onFocus={e => (e.currentTarget.style.borderColor = 'var(--glacier-blue)')}
                onBlur={e => (e.currentTarget.style.borderColor = 'var(--mist)')}
              />
            </div>

            <div style={{ display: 'flex', flexDirection: 'column', gap: 6 }}>
              <label
                style={{ fontSize: 'var(--fs-xs)', fontWeight: 600, color: 'var(--slate)' }}
              >
                Skills Directory Path
              </label>
              <input
                type="text"
                placeholder="/skills"
                value={form.skillsPath}
                onChange={e => setForm(f => ({ ...f, skillsPath: e.target.value }))}
                style={{
                  padding: '10px 14px',
                  borderRadius: 'var(--radius-md)',
                  border: '1px solid var(--mist)',
                  fontSize: 'var(--fs-sm)',
                  fontFamily: 'var(--font-mono)',
                  color: 'var(--slate)',
                  outline: 'none',
                }}
                onFocus={e => (e.currentTarget.style.borderColor = 'var(--glacier-blue)')}
                onBlur={e => (e.currentTarget.style.borderColor = 'var(--mist)')}
              />
              <span style={{ fontSize: 11, color: 'var(--ash)' }}>
                Relative path in the directory containing skill definition files. Leave empty to scan the entire repo.
              </span>
            </div>
          </div>

          {/* Test result */}
          {testResult && (
            <InfoBox color={testResult.success ? 'blue' : 'amber'}>
              {testResult.success ? '✓ ' : '✗ '}
              {testResult.message}
            </InfoBox>
          )}

          {/* Scan for skills */}
          {repo?.status === 'connected' && (
            <div
              style={{
                background: 'var(--pure-white)',
                border: '1px solid var(--mist)',
                borderRadius: 'var(--radius-xl)',
                padding: 24,
                display: 'flex',
                flexDirection: 'column',
                gap: 16,
              }}
            >
              <h2
                style={{
                  fontSize: 'var(--fs-base)',
                  fontWeight: 600,
                  color: 'var(--slate)',
                }}
              >
                🔎 Skill Detection
              </h2>
              <p style={{ fontSize: 'var(--fs-sm)', color: 'var(--ash)', lineHeight: 1.5 }}>
                Scan this repository to detect and import skill definitions (SKILL.md files) and their eval suites.
              </p>
              <button
                onClick={handleScan}
                disabled={scanning}
                style={{
                  alignSelf: 'flex-start',
                  padding: '9px 20px',
                  borderRadius: 'var(--radius-md)',
                  border: '1px solid var(--glacier-blue)',
                  background: 'var(--pure-white)',
                  color: 'var(--glacier-blue)',
                  fontSize: 'var(--fs-sm)',
                  fontWeight: 600,
                  cursor: scanning ? 'wait' : 'pointer',
                  opacity: scanning ? 0.6 : 1,
                }}
              >
                {scanning ? 'Scanning...' : '🔍 Scan for Skills'}
              </button>

              {scanResult && (
                <div
                  style={{
                    padding: '14px 18px',
                    borderRadius: 'var(--radius-md)',
                    background: scanResult.errors.length > 0 ? '#FFFBEB' : '#F0FDF4',
                    border: `1px solid ${scanResult.errors.length > 0 ? '#FDE68A' : '#BBF7D0'}`,
                    fontSize: 'var(--fs-sm)',
                    display: 'flex',
                    flexDirection: 'column',
                    gap: 8,
                  }}
                >
                  <div style={{ display: 'flex', gap: 24, color: 'var(--slate)' }}>
                    <span><strong>{scanResult.skillsFound}</strong> found</span>
                    <span><strong>{scanResult.skillsImported}</strong> imported</span>
                    <span><strong>{scanResult.skillsUpdated}</strong> updated</span>
                  </div>
                  {scanResult.errors.length > 0 && (
                    <div style={{ fontSize: 'var(--fs-xs)', color: '#92400E' }}>
                      {scanResult.errors.map((e, i) => (
                        <div key={i}>{e}</div>
                      ))}
                    </div>
                  )}
                  {scanResult.skillsFound > 0 && scanResult.errors.length === 0 && (
                    <button
                      onClick={() => navigate('/skills')}
                      style={{
                        alignSelf: 'flex-start',
                        background: 'none',
                        border: 'none',
                        color: 'var(--glacier-blue)',
                        fontSize: 'var(--fs-sm)',
                        fontWeight: 500,
                        cursor: 'pointer',
                        padding: 0,
                      }}
                    >
                      View skills →
                    </button>
                  )}
                </div>
              )}
            </div>
          )}
        </div>

        {/* Right column — requirements sidebar */}
        <div style={{ width: 320, flexShrink: 0 }}>
          <ProviderRequirements active={provider} />
        </div>
      </div>

      {/* Bottom action bar */}
      <div
        style={{
          display: 'flex',
          alignItems: 'center',
          justifyContent: 'space-between',
          padding: '16px 0',
          borderTop: '1px solid var(--mist)',
        }}
      >
        <button
          onClick={handleDelete}
          style={{
            padding: '9px 18px',
            borderRadius: 'var(--radius-md)',
            border: '1px solid var(--mist)',
            background: 'var(--pure-white)',
            color: 'var(--ash)',
            fontSize: 'var(--fs-sm)',
            cursor: 'pointer',
          }}
        >
          Cancel
        </button>

        <div style={{ display: 'flex', gap: 10 }}>
          <button
            onClick={handleTestConnection}
            disabled={testing}
            style={{
              padding: '9px 20px',
              borderRadius: 'var(--radius-md)',
              border: '1px solid var(--glacier-blue)',
              background: 'var(--pure-white)',
              color: 'var(--glacier-blue)',
              fontSize: 'var(--fs-sm)',
              fontWeight: 600,
              cursor: testing ? 'wait' : 'pointer',
              opacity: testing ? 0.6 : 1,
            }}
          >
            {testing ? 'Testing...' : '⚡ Test Connection'}
          </button>
          <button
            onClick={handleSave}
            disabled={saving}
            style={{
              padding: '9px 24px',
              borderRadius: 'var(--radius-md)',
              border: 'none',
              background: 'var(--glacier-blue)',
              color: 'var(--pure-white)',
              fontSize: 'var(--fs-sm)',
              fontWeight: 600,
              cursor: saving ? 'wait' : 'pointer',
              opacity: saving ? 0.6 : 1,
              transition: 'background 0.15s',
            }}
            onMouseEnter={e =>
              !saving && ((e.currentTarget as HTMLButtonElement).style.background = 'var(--royal-blue)')
            }
            onMouseLeave={e =>
              ((e.currentTarget as HTMLButtonElement).style.background = 'var(--glacier-blue)')
            }
          >
            {saving ? 'Saving...' : '🔗 Connect Repository'}
          </button>
        </div>
      </div>
    </div>
  )
}
