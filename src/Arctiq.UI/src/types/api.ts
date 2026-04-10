// Shared API types — single source of truth for all DTOs

export interface SkillDto {
  id: string
  name: string
  slug: string
  description?: string
  repositoryName?: string
  evalCaseCount: number
  assertionCount: number
  updatedAt: string
}

export interface ProviderDto {
  id: string
  displayName: string
  status: string
  providerType: string
  maskedApiKey?: string
  baseUrl?: string
}

export interface RunDto {
  id: string
  skillId: string
  skillName: string
  skillVersion?: number
  providerId: string
  providerName: string
  model: string
  status: string
  score?: number
  totalCostDollars?: number
  createdAt: string
}

export interface AssertionResult {
  text: string
  passed: boolean
}

export interface RunCase {
  id: string
  name: string
  displayOrder: number
  caseStatus: string
  score?: number
  latencySeconds?: number
  costDollars?: number
  assertions: AssertionResult[]
  prompt?: string
  llmResponse?: string
  files?: string
  errorMessage?: string
}

export interface RunDetail extends RunDto {
  cases: RunCase[]
  skillContent?: string
}
