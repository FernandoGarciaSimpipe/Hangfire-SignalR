/**
 * Prioridades aceitas pela API. A ordem reflete a ordem de drenagem de filas
 * no worker Hangfire: `Critical` é processada antes de `Default` antes de `Low`.
 */
export type JobPriority = 'Critical' | 'Default' | 'Low'

/** Estados de negócio de um job, espelhando o enum `JobStatus` do backend. */
export type JobStatus = 'Queued' | 'Processing' | 'Completed' | 'Failed' | 'Cancelled'

export interface Job {
  id: string
  priority: JobPriority
  status: JobStatus
  rows: number
  progress: number
  errorMessage: string | null
  hasFile: boolean
  createdAt: string
  startedAt: string | null
  completedAt: string | null
}

export interface EnqueueJobPayload {
  priority: JobPriority
  rows: number
}
