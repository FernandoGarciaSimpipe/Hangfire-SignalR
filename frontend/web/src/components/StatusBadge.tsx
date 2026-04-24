import type { JobStatus } from '../types/job'

const styles: Record<JobStatus, string> = {
  Queued: 'bg-slate-500/20 text-slate-200 ring-slate-500/40',
  Processing: 'bg-amber-500/20 text-amber-200 ring-amber-500/40',
  Completed: 'bg-emerald-500/20 text-emerald-200 ring-emerald-500/40',
  Failed: 'bg-red-500/20 text-red-200 ring-red-500/40',
  Cancelled: 'bg-zinc-500/20 text-zinc-200 ring-zinc-500/40',
}

const labels: Record<JobStatus, string> = {
  Queued: 'Na fila',
  Processing: 'Processando',
  Completed: 'Concluído',
  Failed: 'Falhou',
  Cancelled: 'Cancelado',
}

export function StatusBadge({ status }: { status: JobStatus }) {
  return (
    <span
      className={`inline-flex items-center rounded-full px-2 py-0.5 text-xs font-medium ring-1 ring-inset ${styles[status]}`}
    >
      {labels[status]}
    </span>
  )
}
