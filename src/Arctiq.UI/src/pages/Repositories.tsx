import { useEffect, useState } from 'react'
import { useNavigate } from 'react-router-dom'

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

const PROVIDERS = ['All', 'GitHub', 'GitLab', 'Bitbucket', 'Azure DevOps'] as const
const providerKey: Record<string, string> = {
  All: '',
  GitHub: 'github',
  GitLab: 'gitlab',
  Bitbucket: 'bitbucket',
  'Azure DevOps': 'azure-devops',
}
const providerLabel: Record<string, string> = {
  github: 'GitHub',
  gitlab: 'GitLab',
  bitbucket: 'Bitbucket',
  'azure-devops': 'Azure DevOps',
}

// ── Provider icons (small coloured dots) ─────────────────────
function ProviderBadge({ provider }: { provider: string }) {
  const colors: Record<string, string> = {
    github: '#24292F',
    gitlab: '#FC6D26',
    bitbucket: '#2684FF',
    'azure-devops': '#0078D4',
  }
  return (
    <span
      style={{
        display: 'inline-flex',
        alignItems: 'center',
        gap: 5,
        padding: '2px 8px',
        borderRadius: 'var(--radius-xl)',
        background: 'var(--snow)',
        border: '1px solid var(--mist)',
        fontSize: 'var(--fs-xs)',
        color: 'var(--ash)',
      }}
    >
      <span
        style={{
          width: 7,
          height: 7,
          borderRadius: '50%',
          backgroundColor: colors[provider] ?? 'var(--ash)',
          flexShrink: 0,
        }}
      />
      {providerLabel[provider] ?? provider}
    </span>
  )
}

// ── Status badge ─────────────────────────────────────────────
function StatusBadge({ status }: { status: string }) {
  const config: Record<string, { bg: string; fg: string; label: string }> = {
    connected: { bg: '#DCFCE7', fg: '#16A34A', label: 'Connected' },
    pending: { bg: '#FEF3C7', fg: '#D97706', label: 'Pending' },
    error: { bg: '#FEE2E2', fg: '#DC2626', label: 'Error' },
  }
  const c = config[status] ?? config.pending
  return (
    <span
      style={{
        padding: '3px 10px',
        borderRadius: 'var(--radius-xl)',
        background: c.bg,
        color: c.fg,
        fontSize: 'var(--fs-xs)',
        fontWeight: 600,
      }}
    >
      {c.label}
    </span>
  )
}

// ── Main page ────────────────────────────────────────────────
export default function Repositories() {
  const navigate = useNavigate()
  const [repos, setRepos] = useState<Repository[]>([])
  const [loading, setLoading] = useState(true)
  const [search, setSearch] = useState('')
  const [activeFilter, setActiveFilter] = useState('All')
  const [importUrl, setImportUrl] = useState('')

  useEffect(() => {
    fetchRepos()
  }, [])

  async function fetchRepos() {
    try {
      const resp = await fetch('/api/repositories')
      if (resp.ok) setRepos(await resp.json())
    } catch {
      /* ignore */
    } finally {
      setLoading(false)
    }
  }

  async function handleQuickImport() {
    if (!importUrl.trim()) return
    // Detect provider from URL
    let provider = 'github'
    const lower = importUrl.toLowerCase()
    if (lower.includes('gitlab')) provider = 'gitlab'
    else if (lower.includes('bitbucket')) provider = 'bitbucket'
    else if (lower.includes('dev.azure.com') || lower.includes('visualstudio.com'))
      provider = 'azure-devops'

    // Extract display name from URL
    const parts = importUrl.replace(/\.git$/, '').split('/').filter(Boolean)
    const displayName = parts.slice(-2).join(' / ')

    try {
      const resp = await fetch('/api/repositories', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ provider, displayName, url: importUrl }),
      })
      if (resp.ok) {
        const created = await resp.json()
        setImportUrl('')
        navigate(`/repositories/configure/${created.id}`)
      }
    } catch {
      /* ignore */
    }
  }

  const filtered = repos.filter(r => {
    const matchesProvider =
      activeFilter === 'All' || r.provider === providerKey[activeFilter]
    const matchesSearch =
      !search ||
      r.displayName.toLowerCase().includes(search.toLowerCase()) ||
      r.url.toLowerCase().includes(search.toLowerCase())
    return matchesProvider && matchesSearch
  })

  return (
    <div
      style={{
        maxWidth: 960,
        margin: '0 auto',
        padding: '32px 24px 80px',
        display: 'flex',
        flexDirection: 'column',
        gap: 32,
      }}
    >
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
          <span style={{ marginRight: 8 }}>🔗</span>
          Link Repository
        </h1>
        <p style={{ fontSize: 'var(--fs-sm)', color: 'var(--ash)' }}>
          Connect a repository from any Git provider to import skills and track versions.
        </p>
      </div>

      {/* Search bar */}
      <div
        style={{
          position: 'relative',
        }}
      >
        <input
          type="text"
          placeholder="Search repositories by name or URL..."
          value={search}
          onChange={e => setSearch(e.target.value)}
          style={{
            width: '100%',
            padding: '10px 14px 10px 38px',
            borderRadius: 'var(--radius-lg)',
            border: '1px solid var(--mist)',
            background: 'var(--pure-white)',
            fontSize: 'var(--fs-sm)',
            color: 'var(--slate)',
            outline: 'none',
          }}
          onFocus={e => (e.currentTarget.style.borderColor = 'var(--glacier-blue)')}
          onBlur={e => (e.currentTarget.style.borderColor = 'var(--mist)')}
        />
        <span
          style={{
            position: 'absolute',
            left: 12,
            top: '50%',
            transform: 'translateY(-50%)',
            color: 'var(--ash)',
            fontSize: 'var(--fs-sm)',
            pointerEvents: 'none',
          }}
        >
          🔍
        </span>
      </div>

      {/* Filter pills */}
      <div style={{ display: 'flex', gap: 8, flexWrap: 'wrap' }}>
        {PROVIDERS.map(p => (
          <button
            key={p}
            onClick={() => setActiveFilter(p)}
            style={{
              padding: '6px 16px',
              borderRadius: 'var(--radius-xl)',
              border: activeFilter === p ? 'none' : '1px solid var(--mist)',
              background:
                activeFilter === p ? 'var(--glacier-blue)' : 'var(--pure-white)',
              color: activeFilter === p ? 'var(--pure-white)' : 'var(--ash)',
              fontSize: 'var(--fs-xs)',
              fontWeight: 600,
              cursor: 'pointer',
              transition: 'all 0.15s',
            }}
          >
            {p}
          </button>
        ))}
      </div>

      {/* Repository list */}
      <div
        style={{
          display: 'flex',
          flexDirection: 'column',
          gap: 0,
          background: 'var(--pure-white)',
          borderRadius: 'var(--radius-xl)',
          border: '1px solid var(--mist)',
          boxShadow: 'var(--shadow-sm)',
          overflow: 'hidden',
        }}
      >
        {loading ? (
          <div
            style={{
              padding: 40,
              textAlign: 'center',
              color: 'var(--ash)',
              fontSize: 'var(--fs-sm)',
            }}
          >
            Loading repositories...
          </div>
        ) : filtered.length === 0 ? (
          <div
            style={{
              padding: 40,
              textAlign: 'center',
              color: 'var(--ash)',
              fontSize: 'var(--fs-sm)',
            }}
          >
            {repos.length === 0
              ? 'No repositories linked yet. Paste a URL below to get started.'
              : 'No repositories match your search.'}
          </div>
        ) : (
          filtered.map((repo, i) => (
            <div
              key={repo.id}
              style={{
                display: 'flex',
                alignItems: 'center',
                justifyContent: 'space-between',
                padding: '16px 20px',
                borderTop: i > 0 ? '1px solid var(--mist)' : 'none',
                cursor: 'pointer',
                transition: 'background 0.1s',
              }}
              onMouseEnter={e =>
                (e.currentTarget.style.background = 'var(--snow)')
              }
              onMouseLeave={e =>
                (e.currentTarget.style.background = 'transparent')
              }
              onClick={() => navigate(`/repositories/configure/${repo.id}`)}
            >
              <div style={{ display: 'flex', flexDirection: 'column', gap: 4, minWidth: 0 }}>
                <div style={{ display: 'flex', alignItems: 'center', gap: 8 }}>
                  <span
                    style={{
                      fontSize: 'var(--fs-sm)',
                      fontWeight: 600,
                      color: 'var(--royal-blue)',
                    }}
                  >
                    {repo.displayName}
                  </span>
                  {repo.isPrivate && (
                    <span
                      style={{
                        fontSize: 'var(--fs-xs)',
                        color: 'var(--ash)',
                        background: 'var(--snow)',
                        border: '1px solid var(--mist)',
                        borderRadius: 'var(--radius-sm)',
                        padding: '1px 6px',
                      }}
                    >
                      Private
                    </span>
                  )}
                  {repo.stars != null && repo.stars > 0 && (
                    <span style={{ fontSize: 'var(--fs-xs)', color: 'var(--ash)' }}>
                      ★ {repo.stars.toLocaleString()}
                    </span>
                  )}
                </div>
                <div
                  style={{
                    fontSize: 'var(--fs-xs)',
                    color: 'var(--ash)',
                    display: 'flex',
                    alignItems: 'center',
                    gap: 8,
                    overflow: 'hidden',
                    textOverflow: 'ellipsis',
                    whiteSpace: 'nowrap',
                  }}
                >
                  <ProviderBadge provider={repo.provider} />
                  {repo.description && (
                    <span style={{ overflow: 'hidden', textOverflow: 'ellipsis' }}>
                      {repo.description}
                    </span>
                  )}
                </div>
              </div>

              <div style={{ display: 'flex', alignItems: 'center', gap: 10, flexShrink: 0 }}>
                <StatusBadge status={repo.status} />
                <button
                  onClick={e => {
                    e.stopPropagation()
                    navigate(`/repositories/configure/${repo.id}`)
                  }}
                  style={{
                    padding: '5px 14px',
                    borderRadius: 'var(--radius-md)',
                    border: '1px solid var(--mist)',
                    background: 'var(--pure-white)',
                    color: 'var(--slate)',
                    fontSize: 'var(--fs-xs)',
                    fontWeight: 500,
                    cursor: 'pointer',
                  }}
                >
                  Configure
                </button>
              </div>
            </div>
          ))
        )}
      </div>

      {/* Quick import bar */}
      <div
        style={{
          display: 'flex',
          flexDirection: 'column',
          gap: 8,
        }}
      >
        <span style={{ fontSize: 'var(--fs-xs)', color: 'var(--ash)', fontWeight: 500 }}>
          Paste a repository URL from any provider
        </span>
        <div style={{ display: 'flex', gap: 8 }}>
          <input
            type="text"
            placeholder="https://github.com/owner/repo  or  https://gitlab.com/owner/repo  ..."
            value={importUrl}
            onChange={e => setImportUrl(e.target.value)}
            onKeyDown={e => e.key === 'Enter' && handleQuickImport()}
            style={{
              flex: 1,
              padding: '10px 14px',
              borderRadius: 'var(--radius-lg)',
              border: '1px solid var(--mist)',
              background: 'var(--pure-white)',
              fontSize: 'var(--fs-sm)',
              fontFamily: 'var(--font-mono)',
              color: 'var(--slate)',
              outline: 'none',
            }}
            onFocus={e => (e.currentTarget.style.borderColor = 'var(--glacier-blue)')}
            onBlur={e => (e.currentTarget.style.borderColor = 'var(--mist)')}
          />
          <button
            onClick={handleQuickImport}
            style={{
              padding: '10px 24px',
              borderRadius: 'var(--radius-lg)',
              border: 'none',
              background: 'var(--glacier-blue)',
              color: 'var(--pure-white)',
              fontSize: 'var(--fs-sm)',
              fontWeight: 600,
              cursor: 'pointer',
              whiteSpace: 'nowrap',
              transition: 'background 0.15s',
            }}
            onMouseEnter={e =>
              ((e.currentTarget as HTMLButtonElement).style.background = 'var(--royal-blue)')
            }
            onMouseLeave={e =>
              ((e.currentTarget as HTMLButtonElement).style.background = 'var(--glacier-blue)')
            }
          >
            + Import
          </button>
        </div>
      </div>

      {/* Footer hint */}
      <p
        style={{
          textAlign: 'center',
          fontSize: 'var(--fs-xs)',
          color: 'var(--ash)',
        }}
      >
        Arctiq only reads skill definition files — no code access required. Supports GitHub, GitLab, Bitbucket, and Azure DevOps.
      </p>
    </div>
  )
}
