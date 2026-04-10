import { useEffect, useState } from 'react'
import { useNavigate, useParams } from 'react-router-dom'
import type { SkillDto, ProviderDto, RunDto } from '../types/api'
import {
  STEPS,
  Stepper,
  StepSkill,
  StepProviderModel,
  StepPlaceholder,
  RunSummary,
} from '../components/RunWizard'

export default function EditRun() {
  const { id } = useParams<{ id: string }>()
  const navigate = useNavigate()

  const [step, setStep] = useState(0)
  const [skills, setSkills] = useState<SkillDto[]>([])
  const [providers, setProviders] = useState<ProviderDto[]>([])
  const [selectedSkillId, setSelectedSkillId] = useState<string | null>(null)
  const [selectedProviderId, setSelectedProviderId] = useState('')
  const [model, setModel] = useState('')
  const [saving, setSaving] = useState(false)
  const [loading, setLoading] = useState(true)

  useEffect(() => {
    const controller = new AbortController()
    Promise.all([
      fetch('/api/skills', { signal: controller.signal }).then(r => r.ok ? r.json() : []),
      fetch('/api/providers', { signal: controller.signal }).then(r => r.ok ? r.json() : []),
      fetch(`/api/runs/${id}`, { signal: controller.signal }).then(r => r.ok ? r.json() : null),
    ]).then(([s, p, run]: [SkillDto[], ProviderDto[], RunDto | null]) => {
      setSkills(s)
      setProviders(p)
      if (run) {
        setSelectedSkillId(run.skillId)
        setSelectedProviderId(run.providerId)
        setModel(run.model)
      }
    }).finally(() => setLoading(false))
    return () => controller.abort()
  }, [id])

  const selectedSkill = skills.find(s => s.id === selectedSkillId)
  const selectedProvider = providers.find(p => p.id === selectedProviderId)

  const canAdvance =
    step === 0 ? !!selectedSkillId :
    step === 1 ? !!selectedProviderId && !!model :
    true

  async function handleSave() {
    if (!selectedSkillId || !selectedProviderId || !model) return
    setSaving(true)
    try {
      const res = await fetch(`/api/runs/${id}`, {
        method: 'PUT',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ skillId: selectedSkillId, providerId: selectedProviderId, model }),
      })
      if (res.ok) navigate(`/runs/${id}/confirm`)
    } finally {
      setSaving(false)
    }
  }

  if (loading) {
    return (
      <div style={{ background: 'var(--snow)', minHeight: 'calc(100vh - 56px)', display: 'flex', alignItems: 'center', justifyContent: 'center' }}>
        <span style={{ color: 'var(--ash)', fontSize: 'var(--fs-sm)' }}>Loading…</span>
      </div>
    )
  }

  return (
    <div style={{ background: 'var(--snow)', minHeight: 'calc(100vh - 56px)' }}>
      <div
        style={{
          maxWidth: 1280,
          margin: '0 auto',
          padding: '24px 24px',
          display: 'flex',
          gap: 24,
          alignItems: 'flex-start',
        }}
      >
        <div style={{ flex: 1, maxWidth: 800 }}>
          <h1
            style={{
              fontSize: 'var(--fs-xl)',
              fontWeight: 700,
              color: 'var(--slate)',
              letterSpacing: '-0.3px',
              marginBottom: 24,
            }}
          >
            Edit Run
          </h1>

          <Stepper currentStep={step} />

          <div style={{ marginTop: 32 }}>
            {step === 0 && (
              <StepSkill skills={skills} selectedId={selectedSkillId} onSelect={setSelectedSkillId} />
            )}
            {step === 1 && (
              <StepProviderModel
                providers={providers}
                selectedProviderId={selectedProviderId}
                model={model}
                onProviderChange={setSelectedProviderId}
                onModelChange={setModel}
              />
            )}
            {step === 2 && <StepPlaceholder label="Parameters" />}
            {step === 3 && <StepPlaceholder label="Judge" />}
          </div>
        </div>

        <div style={{ width: 360, flexShrink: 0 }}>
          <RunSummary
            skill={selectedSkill}
            provider={selectedProvider}
            model={model}
            isLastStep={step === STEPS.length - 1}
            canAdvance={canAdvance}
            saving={saving}
            onNext={() => setStep(s => s + 1)}
            onSave={handleSave}
            onBack={() => (step > 0 ? setStep(s => s - 1) : navigate('/runs'))}
            backLabel={step === 0 ? 'Cancel' : '← Back'}
          />
        </div>
      </div>
    </div>
  )
}
