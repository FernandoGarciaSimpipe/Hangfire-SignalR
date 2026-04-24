import type { JobPriority } from '../types/job'

const styles: Record<JobPriority, string> = {
  Critical: 'bg-red-500/20 text-red-200 ring-red-500/40',
  Default: 'bg-sky-500/20 text-sky-200 ring-sky-500/40',
  Low: 'bg-slate-500/20 text-slate-200 ring-slate-500/40',
}

const labels: Record<JobPriority, string> = {
  Critical: 'Crítica',
  Default: 'Padrão',
  Low: 'Baixa',
}

export function PriorityBadge({ priority }: { priority: JobPriority }) {
  return (
    <span
      className={`inline-flex items-center rounded-full px-2 py-0.5 text-xs font-medium ring-1 ring-inset ${styles[priority]}`}
    >
      {labels[priority]}
    </span>
  )
}
