import type { Job } from '../types/job'
import { JobRow } from './JobRow'

interface JobListProps {
  jobs: Job[]
  loading?: boolean
}

export function JobList({ jobs, loading }: JobListProps) {
  if (loading && jobs.length === 0) {
    return <p className="text-sm text-slate-400">Carregando jobs...</p>
  }
  if (jobs.length === 0) {
    return (
      <p className="rounded border border-dashed border-slate-700 p-6 text-center text-sm text-slate-400">
        Nenhum job ainda. Enfileire um acima para começar.
      </p>
    )
  }

  return (
    <div className="overflow-x-auto rounded-xl border border-slate-700 bg-slate-800/40">
      <table className="w-full text-sm">
        <thead className="bg-slate-800/80 text-left text-xs uppercase tracking-wide text-slate-400">
          <tr>
            <th className="px-3 py-2">ID</th>
            <th className="px-3 py-2">Prioridade</th>
            <th className="px-3 py-2">Status</th>
            <th className="px-3 py-2">Progresso</th>
            <th className="px-3 py-2">Linhas</th>
            <th className="px-3 py-2">Criado em</th>
            <th className="px-3 py-2">Ações</th>
          </tr>
        </thead>
        <tbody>
          {jobs.map((j) => (
            <JobRow key={j.id} job={j} />
          ))}
        </tbody>
      </table>
    </div>
  )
}
