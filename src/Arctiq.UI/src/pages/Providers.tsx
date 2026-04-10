import { useEffect, useState } from 'react'

interface ProviderDto {
  id: string
  providerType: string
  displayName: string
  maskedApiKey?: string
  baseUrl?: string
  status: string
  statusMessage?: string
  createdAt: string
  updatedAt: string
}

const PROVIDER_TYPES = [
  { value: 'anthropic',  label: 'Anthropic' },
  { value: 'openai',     label: 'OpenAI' },
  { value: 'azure',      label: 'Azure OpenAI' },
  { value: 'aifoundry',  label: 'Azure AI Foundry' },
  { value: 'ollama',     label: 'Local (Ollama / LM Studio)' },
]

const PROVIDER_MODELS: Record<string, string> = {
  anthropic:  'claude-opus-4-20250514, claude-sonnet-4-20250514, claude-haiku-4',
  openai:     'gpt-4o, gpt-4o-mini, o3',
  azure:      'gpt-4o, gpt-4o-mini',
  aifoundry:  'defined by deployment',
  ollama:     'defined by base URL',
}

const PROVIDER_INITIALS: Record<string, string> = {
  anthropic:  'A',
  openai:     'O',
  azure:      'Az',
  aifoundry:  'AF',
  ollama:     'L',
}

const PROVIDER_COLORS: Record<string, string> = {
  anthropic:  'var(--arctic-navy)',
  openai:     'var(--slate)',
  azure:      'var(--glacier-blue)',
  aifoundry:  'var(--frost)',
  ollama:     'var(--ash)',
}

const LOCAL_PROVIDER = 'ollama'

function StatusPill({ status }: { status: string }) {
  const cfg: Record<string, { color: string; bg: string; border: string }> = {
    connected: { color: 'var(--success)', bg: '#DCFCE7', border: 'var(--success)' },
    error: { color: 'var(--error)', bg: '#FEE2E2', border: 'var(--error)' },
    pending: { color: 'var(--ash)', bg: 'var(--mist)', border: 'var(--ash)' },
  }
  const s = cfg[status] ?? cfg.pending
  return (
    <span
      style={{
        fontSize: 'var(--fs-xs)',
        fontWeight: 500,
        color: s.color,
        background: s.bg,
        border: `1px solid ${s.border}`,
        borderRadius: 'var(--radius-pill)',
        padding: '3px 10px',
        whiteSpace: 'nowrap',
      }}
    >
      {status.charAt(0).toUpperCase() + status.slice(1)}
    </span>
  )
}

interface PanelForm {
  providerType: string
  displayName: string
  apiKey: string
  baseUrl: string
}

const EMPTY_FORM: PanelForm = { providerType: '', displayName: '', apiKey: '', baseUrl: '' }

export default function Providers() {
  const [providers, setProviders] = useState<ProviderDto[]>([])
  const [loading, setLoading] = useState(true)
  const [panelOpen, setPanelOpen] = useState(false)
  const [editingId, setEditingId] = useState<string | null>(null)
  const [form, setForm] = useState<PanelForm>(EMPTY_FORM)
  const [saving, setSaving] = useState(false)

  function load() {
    return fetch('/api/providers')
      .then(r => (r.ok ? r.json() : []))
      .then(setProviders)
      .finally(() => setLoading(false))
  }

  useEffect(() => { load() }, [])

  function openAdd() {
    setEditingId(null)
    setForm(EMPTY_FORM)
    setPanelOpen(true)
  }

  function openEdit(p: ProviderDto) {
    setEditingId(p.id)
    setForm({
      providerType: p.providerType,
      displayName: p.displayName,
      apiKey: '',
      baseUrl: p.baseUrl ?? '',
    })
    setPanelOpen(true)
  }

  function closePanel() {
    setPanelOpen(false)
    setEditingId(null)
    setForm(EMPTY_FORM)
  }

  async function handleSave() {
    setSaving(true)
    try {
      const body = editingId
        ? {
            displayName: form.displayName || undefined,
            apiKey: form.apiKey || undefined,
            baseUrl: form.baseUrl || undefined,
          }
        : {
            providerType: form.providerType,
            displayName: form.displayName,
            apiKey: form.apiKey || undefined,
            baseUrl: form.baseUrl || undefined,
          }

      const res = await fetch(
        editingId ? `/api/providers/${editingId}` : '/api/providers',
        {
          method: editingId ? 'PUT' : 'POST',
          headers: { 'Content-Type': 'application/json' },
          body: JSON.stringify(body),
        },
      )

      if (res.ok) {
        await load()
        closePanel()
      }
    } finally {
      setSaving(false)
    }
  }

  async function handleDelete(id: string) {
    if (!confirm('Delete this provider?')) return
    await fetch(`/api/providers/${id}`, { method: 'DELETE' })
    await load()
  }

  return (
    <div
      style={{
        display: 'flex',
        alignItems: 'stretch',
        width: '100%',
        minHeight: 'calc(100vh - 56px)',
      }}
    >
      {/* ── Main content ── */}
      <div
        style={{
          flex: 1,
          minWidth: 0,
          padding: '32px 80px',
          display: 'flex',
          flexDirection: 'column',
          gap: 24,
        }}
      >
        {/* Header */}
        <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between' }}>
          <h1
            style={{
              fontSize: 'var(--fs-xl)',
              fontWeight: 600,
              color: 'var(--slate)',
              margin: 0,
            }}
          >
            Provider Settings
          </h1>
          <button
            onClick={openAdd}
            style={{
              padding: '9px 18px',
              borderRadius: 'var(--radius-md)',
              border: 'none',
              background: 'var(--glacier-blue)',
              color: 'var(--pure-white)',
              fontSize: 'var(--fs-sm)',
              fontWeight: 500,
              cursor: 'pointer',
            }}
          >
            Add Provider
          </button>
        </div>

        {/* Loading */}
        {loading && (
          <p style={{ color: 'var(--ash)', fontSize: 'var(--fs-sm)' }}>Loading…</p>
        )}

        {/* Empty state */}
        {!loading && providers.length === 0 && (
          <div
            style={{
              textAlign: 'center',
              padding: '64px 24px',
              background: 'var(--pure-white)',
              border: '1px solid var(--mist)',
              borderRadius: 'var(--radius-xl)',
            }}
          >
            <p
              style={{
                fontSize: 'var(--fs-base)',
                fontWeight: 600,
                color: 'var(--slate)',
                marginBottom: 8,
              }}
            >
              No providers configured
            </p>
            <p style={{ fontSize: 'var(--fs-sm)', color: 'var(--ash)', marginBottom: 16 }}>
              Add an AI provider to start running evaluations.
            </p>
            <button
              onClick={openAdd}
              style={{
                padding: '9px 20px',
                borderRadius: 'var(--radius-md)',
                border: 'none',
                background: 'var(--glacier-blue)',
                color: 'var(--pure-white)',
                fontSize: 'var(--fs-sm)',
                fontWeight: 600,
                cursor: 'pointer',
              }}
            >
              Add Provider
            </button>
          </div>
        )}

        {/* Provider cards grid */}
        {!loading && providers.length > 0 && (
          <div
            style={{
              display: 'grid',
              gridTemplateColumns: 'repeat(auto-fill, minmax(320px, 1fr))',
              gap: 16,
            }}
          >
            {providers.map(p => (
              <div
                key={p.id}
                style={{
                  background: 'var(--pure-white)',
                  border: '1px solid var(--mist)',
                  borderRadius: 'var(--radius-lg)',
                  boxShadow: '0 1px 3px rgba(13,34,87,0.07)',
                  display: 'flex',
                  flexDirection: 'column',
                }}
              >
                {/* Card header */}
                <div
                  style={{
                    display: 'flex',
                    alignItems: 'center',
                    gap: 12,
                    padding: '20px 20px 16px',
                  }}
                >
                  <div
                    style={{
                      width: 40,
                      height: 40,
                      borderRadius: 'var(--radius-md)',
                      background: PROVIDER_COLORS[p.providerType] ?? 'var(--ash)',
                      display: 'flex',
                      alignItems: 'center',
                      justifyContent: 'center',
                      flexShrink: 0,
                      color: 'var(--pure-white)',
                      fontSize: 'var(--fs-base)',
                      fontWeight: 700,
                    }}
                  >
                    {PROVIDER_INITIALS[p.providerType] ?? p.providerType[0].toUpperCase()}
                  </div>
                  <div style={{ flex: 1, minWidth: 0, display: 'flex', flexDirection: 'column', gap: 2 }}>
                    <span
                      style={{ fontSize: 'var(--fs-base)', fontWeight: 600, color: 'var(--slate)' }}
                    >
                      {p.displayName}
                    </span>
                    {p.maskedApiKey && (
                      <span
                        style={{
                          fontFamily: 'var(--font-mono)',
                          fontSize: 'var(--fs-xs)',
                          color: 'var(--ash)',
                        }}
                      >
                        {p.maskedApiKey}
                      </span>
                    )}
                  </div>
                  <StatusPill status={p.status} />
                </div>

                {/* Card body — model list + error message */}
                <div style={{ padding: '0 20px 16px', display: 'flex', flexDirection: 'column', gap: 6 }}>
                  <p
                    style={{
                      fontSize: 'var(--fs-xs)',
                      color: 'var(--ash)',
                      margin: 0,
                      lineHeight: 1.5,
                    }}
                  >
                    Models: {PROVIDER_MODELS[p.providerType] ?? '—'}
                  </p>
                  {p.status === 'error' && p.statusMessage && (
                    <p
                      style={{
                        fontSize: 'var(--fs-xs)',
                        color: 'var(--error)',
                        margin: 0,
                        lineHeight: 1.5,
                        display: 'flex',
                        alignItems: 'flex-start',
                        gap: 4,
                      }}
                    >
                      <span style={{ flexShrink: 0 }}>⚠</span>
                      {p.statusMessage}
                    </p>
                  )}
                </div>

                {/* Card actions */}
                <div
                  style={{
                    display: 'flex',
                    justifyContent: 'flex-end',
                    gap: 8,
                    padding: '12px 20px',
                    borderTop: '1px solid var(--mist)',
                  }}
                >
                  <button
                    onClick={() => openEdit(p)}
                    style={ghostBtn}
                  >
                    Edit
                  </button>
                  <button
                    onClick={() => handleDelete(p.id)}
                    style={{ ...ghostBtn, color: 'var(--error)' }}
                  >
                    Delete
                  </button>
                </div>
              </div>
            ))}
          </div>
        )}
      </div>

      {/* ── Add/Edit panel ── */}
      {panelOpen && (
        <div
          style={{
            width: 420,
            flexShrink: 0,
            background: 'var(--pure-white)',
            borderLeft: '1px solid var(--mist)',
            display: 'flex',
            flexDirection: 'column',
          }}
        >
          {/* Panel header */}
          <div
            style={{
              display: 'flex',
              alignItems: 'center',
              justifyContent: 'space-between',
              padding: '20px 24px',
              borderBottom: '1px solid var(--mist)',
            }}
          >
            <span
              style={{ fontSize: 'var(--fs-lg)', fontWeight: 600, color: 'var(--slate)' }}
            >
              {editingId ? 'Edit Provider' : 'Add Provider'}
            </span>
            <button
              onClick={closePanel}
              style={{
                background: 'none',
                border: 'none',
                fontSize: 'var(--fs-base)',
                color: 'var(--ash)',
                cursor: 'pointer',
                padding: '0 4px',
                lineHeight: 1,
              }}
            >
              ✕
            </button>
          </div>

          {/* Panel body */}
          <div
            style={{
              flex: 1,
              padding: 24,
              display: 'flex',
              flexDirection: 'column',
              gap: 20,
              overflowY: 'auto',
            }}
          >
            {/* Provider Type */}
            {!editingId && (
              <label style={fieldGroup}>
                <span style={fieldLabel}>Provider Type</span>
                <select
                  value={form.providerType}
                  onChange={e => setForm(f => ({ ...f, providerType: e.target.value }))}
                  style={fieldInput}
                >
                  <option value="">Select provider…</option>
                  {PROVIDER_TYPES.map(pt => (
                    <option key={pt.value} value={pt.value}>{pt.label}</option>
                  ))}
                </select>
              </label>
            )}

            {/* API Key — optional for local */}
            {form.providerType !== LOCAL_PROVIDER && (
              <label style={fieldGroup}>
                <span style={fieldLabel}>API Key{editingId ? ' (leave blank to keep current)' : ''}</span>
                <input
                  type="password"
                  placeholder="sk-…"
                  value={form.apiKey}
                  onChange={e => setForm(f => ({ ...f, apiKey: e.target.value }))}
                  style={fieldInput}
                  onFocus={e => (e.currentTarget.style.borderColor = 'var(--glacier-blue)')}
                  onBlur={e => (e.currentTarget.style.borderColor = 'var(--mist)')}
                />
              </label>
            )}

            {/* Display Name */}
            <label style={fieldGroup}>
              <span style={fieldLabel}>Display Name</span>
              <input
                type="text"
                placeholder={form.providerType === LOCAL_PROVIDER ? 'My Local Model' : 'My Anthropic Account'}
                value={form.displayName}
                onChange={e => setForm(f => ({ ...f, displayName: e.target.value }))}
                style={fieldInput}
                onFocus={e => (e.currentTarget.style.borderColor = 'var(--glacier-blue)')}
                onBlur={e => (e.currentTarget.style.borderColor = 'var(--mist)')}
              />
            </label>

            {/* Base URL — required for local */}
            <label style={fieldGroup}>
              <span style={fieldLabel}>
                Base URL{form.providerType === LOCAL_PROVIDER ? '' : ' (optional)'}
              </span>
              <input
                type="text"
                placeholder={
                  form.providerType === LOCAL_PROVIDER
                    ? 'http://localhost:11434'
                    : 'https://api.anthropic.com'
                }
                value={form.baseUrl}
                onChange={e => setForm(f => ({ ...f, baseUrl: e.target.value }))}
                style={fieldInput}
                onFocus={e => (e.currentTarget.style.borderColor = 'var(--glacier-blue)')}
                onBlur={e => (e.currentTarget.style.borderColor = 'var(--mist)')}
              />
              {form.providerType === LOCAL_PROVIDER && (
                <span style={{ fontSize: 'var(--fs-xs)', color: 'var(--ash)' }}>
                  OpenAI-compatible endpoint (Ollama: port 11434, LM Studio: port 1234)
                </span>
              )}
            </label>
          </div>

          {/* Panel actions */}
          <div
            style={{
              display: 'flex',
              justifyContent: 'flex-end',
              gap: 12,
              padding: '16px 24px',
              borderTop: '1px solid var(--mist)',
            }}
          >
            <button onClick={closePanel} style={outlineBtn}>Cancel</button>
            <button
              onClick={handleSave}
              disabled={saving || (!editingId && (!form.providerType || (form.providerType === LOCAL_PROVIDER && !form.baseUrl)))}
              style={{
                padding: '9px 20px',
                borderRadius: 'var(--radius-md)',
                border: 'none',
                background: saving || (!editingId && (!form.providerType || (form.providerType === LOCAL_PROVIDER && !form.baseUrl)))
                  ? 'var(--mist)'
                  : 'var(--glacier-blue)',
                color: saving || (!editingId && (!form.providerType || (form.providerType === LOCAL_PROVIDER && !form.baseUrl)))
                  ? 'var(--ash)'
                  : 'var(--pure-white)',
                fontSize: 'var(--fs-sm)',
                fontWeight: 500,
                cursor: saving || (!editingId && (!form.providerType || (form.providerType === LOCAL_PROVIDER && !form.baseUrl))) ? 'not-allowed' : 'pointer',
              }}
            >
              {saving ? 'Saving…' : 'Save Provider'}
            </button>
          </div>
        </div>
      )}
    </div>
  )
}

// ── Shared micro-styles ──────────────────────────────────────

const ghostBtn: React.CSSProperties = {
  background: 'none',
  border: 'none',
  color: 'var(--glacier-blue)',
  fontSize: 'var(--fs-sm)',
  fontWeight: 500,
  cursor: 'pointer',
  padding: '4px 8px',
}

const outlineBtn: React.CSSProperties = {
  padding: '9px 20px',
  borderRadius: 'var(--radius-md)',
  border: '1px solid var(--mist)',
  background: 'var(--pure-white)',
  color: 'var(--slate)',
  fontSize: 'var(--fs-sm)',
  fontWeight: 500,
  cursor: 'pointer',
}

const fieldGroup: React.CSSProperties = {
  display: 'flex',
  flexDirection: 'column',
  gap: 6,
}

const fieldLabel: React.CSSProperties = {
  fontSize: 'var(--fs-sm)',
  fontWeight: 500,
  color: 'var(--slate)',
}

const fieldInput: React.CSSProperties = {
  padding: '10px 14px',
  borderRadius: 'var(--radius-md)',
  border: '1px solid var(--mist)',
  fontSize: 'var(--fs-sm)',
  color: 'var(--slate)',
  background: 'var(--pure-white)',
  outline: 'none',
  width: '100%',
  transition: 'border-color 0.15s',
}
