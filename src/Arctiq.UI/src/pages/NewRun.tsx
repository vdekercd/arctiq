import { useEffect, useState } from 'react'
import { useNavigate } from 'react-router-dom'
import type { SkillDto, ProviderDto } from '../types/api'
import {
  STEPS,
  Stepper,
  StepSkill,
  StepProviderModel,
  StepPlaceholder,
  RunSummary,
} from '../components/RunWizard'

export default function NewRun() {
  const navigate = useNavigate()
  const [step, setStep] = useState(0)
  const [skills, setSkills] = useState<SkillDto[]>([])
  const [providers, setProviders] = useState<ProviderDto[]>([])
  const [selectedSkillId, setSelectedSkillId] = useState<string | null>(null)
  const [selectedProviderId, setSelectedProviderId] = useState('')
  const [model, setModel] = useState('')
  const [saving, setSaving] = useState(false)

  useEffect(() => {
    fetch('/api/skills').then(r => r.ok ? r.json() : []).then(setSkills)
    fetch('/api/providers').then(r => r.ok ? r.json() : []).then(setProviders)
  }, [])

  const selectedSkill = skills.find(s => s.id === selectedSkillId)
  const selectedProvider = providers.find(p => p.id === selectedProviderId)

  const canAdvance =
    step === 0 ? !!selectedSkillId :
    step === 1 ? !!selectedProviderId && !!model :
    true

  function handleNext() {
    if (step < STEPS.length - 1) setStep(s => s + 1)
  }

  function handleBack() {
    if (step > 0) setStep(s => s - 1)
    else navigate('/runs')
  }

  async function handleSave() {
    if (!selectedSkillId || !selectedProviderId || !model) return
    setSaving(true)
    try {
      const res = await fetch('/api/runs', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ skillId: selectedSkillId, providerId: selectedProviderId, model }),
      })
      if (res.ok) {
        const created = await res.json()
        navigate(`/runs/${created.id}/confirm`)
      }
    } finally {
      setSaving(false)
    }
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
            Configure Eval Run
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
            onNext={handleNext}
            onSave={handleSave}
            onBack={handleBack}
            backLabel={step === 0 ? 'Cancel' : '← Back'}
          />
        </div>
      </div>
    </div>
  )
}
