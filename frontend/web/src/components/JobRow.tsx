import { useEffect, useState } from 'react'
import { useCancelJob, useRetryJob } from '../hooks/useJobs'
import { useJobProgress } from '../hooks/useJobProgress'
import { jobsApi } from '../api/jobsApi'
import { useQueryClient } from '@tanstack/react-query'
import { jobsQueryKey } from '../hooks/useJobs'
import type { Job } from '../types/job'
import { PriorityBadge } from './PriorityBadge'
import { StatusBadge } from './StatusBadge'
import { ProgressBar } from './ProgressBar'

interface JobRowProps {
  job: Job
}

/**
 * Linha da tabela com progresso em tempo real e ações contextuais.
 * Mescla o estado recebido via REST (`job`) com o progresso push via SignalR
 * (`livePercent`) — SignalR ganha quando ambos estão disponíveis.
 */
export function JobRow({ job }: JobRowProps) {
  const qc = useQueryClient()
  const cancel = useCancelJob()
  const retry = useRetryJob()
  const [livePercent, setLivePercent] = useState<number | null>(null)

  useEffect(() => {
    setLivePercent(null)
  }, [job.id])

  useJobProgress(job.id, {
    onProgress: (_, pct) => setLivePercent(pct),
    onCompleted: () => qc.invalidateQueries({ queryKey: jobsQueryKey }),
    onFailed: () => qc.invalidateQueries({ queryKey: jobsQueryKey }),
    onCancelled: () => qc.invalidateQueries({ queryKey: jobsQueryKey }),
    onStarted: () => qc.invalidateQueries({ queryKey: jobsQueryKey }),
  })

  const progress = livePercent ?? job.progress
  const canCancel = job.status === 'Queued' || job.status === 'Processing'
  const canRetry = job.status === 'Failed' || job.status === 'Cancelled'
  const canDownload = job.status === 'Completed' && job.hasFile

  const created = new Date(job.createdAt).toLocaleString('pt-BR')

  return (
    <tr className="border-b border-slate-800 last:border-b-0">
      <td className="px-3 py-3 align-top font-mono text-xs text-slate-400">
        {job.id.slice(0, 8)}
      </td>
      <td className="px-3 py-3 align-top">
        <PriorityBadge priority={job.priority} />
      </td>
      <td className="px-3 py-3 align-top">
        <StatusBadge status={job.status} />
      </td>
      <td className="px-3 py-3 align-top">
        <div className="flex items-center gap-2">
          <ProgressBar value={progress} className="w-40" />
          <span className="tabular-nums text-xs text-slate-400">{progress}%</span>
        </div>
        {job.errorMessage && (
          <p className="mt-1 text-xs text-red-400">{job.errorMessage}</p>
        )}
      </td>
      <td className="px-3 py-3 align-top text-xs text-slate-400">{job.rows}</td>
      <td className="px-3 py-3 align-top text-xs text-slate-400">{created}</td>
      <td className="px-3 py-3 align-top">
        <div className="flex flex-wrap gap-2">
          {canCancel && (
            <button
              onClick={() => cancel.mutate(job.id)}
              disabled={cancel.isPending}
              className="rounded bg-amber-500/90 px-2 py-1 text-xs font-medium text-white hover:bg-amber-400 disabled:opacity-50"
            >
              Cancelar
            </button>
          )}
          {canRetry && (
            <button
              onClick={() => retry.mutate(job.id)}
              disabled={retry.isPending}
              className="rounded bg-sky-500/90 px-2 py-1 text-xs font-medium text-white hover:bg-sky-400 disabled:opacity-50"
            >
              Reexecutar
            </button>
          )}
          {canDownload && (
            <button
              onClick={() => jobsApi.download(job.id)}
              className="rounded bg-emerald-500/90 px-2 py-1 text-xs font-medium text-white hover:bg-emerald-400"
            >
              Baixar .xlsx
            </button>
          )}
        </div>
      </td>
    </tr>
  )
}
