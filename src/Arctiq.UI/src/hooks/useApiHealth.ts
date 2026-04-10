import { useState, useEffect, useCallback } from 'react'

export type HealthStatus = 'checking' | 'ok' | 'error'

export interface ApiHealth {
  status: HealthStatus
  latencyMs: number | null
  error: string | null
  lastChecked: Date | null
}

async function checkHealth(): Promise<ApiHealth> {
  const start = performance.now()
  try {
    const res = await fetch('/api/health/ready', {
      signal: AbortSignal.timeout(5_000),
    })
    const latencyMs = Math.round(performance.now() - start)
    if (res.ok) {
      return { status: 'ok', latencyMs, error: null, lastChecked: new Date() }
    }
    return {
      status: 'error',
      latencyMs,
      error: `HTTP ${res.status}`,
      lastChecked: new Date(),
    }
  } catch (err) {
    return {
      status: 'error',
      latencyMs: null,
      error: err instanceof Error ? err.message : 'Unreachable',
      lastChecked: new Date(),
    }
  }
}

export function useApiHealth(intervalMs = 10_000): ApiHealth {
  const [health, setHealth] = useState<ApiHealth>({
    status: 'checking',
    latencyMs: null,
    error: null,
    lastChecked: null,
  })

  const run = useCallback(async () => {
    const result = await checkHealth()
    setHealth(result)
  }, [])

  useEffect(() => {
    run()
    const id = setInterval(run, intervalMs)
    return () => clearInterval(id)
  }, [run, intervalMs])

  return health
}
