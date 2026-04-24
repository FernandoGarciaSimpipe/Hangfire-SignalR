import { useState } from 'react'
import { z } from 'zod'
import { useEnqueueJob } from '../hooks/useJobs'
import type { JobPriority } from '../types/job'
import { extractApiError } from '../api/httpClient'

const schema = z.object({
  priority: z.enum(['Critical', 'Default', 'Low']),
  rows: z.number().int().min(1).max(50_000),
})

/**
 * Formulário de criação de job. A ideia é só parametrizar um processamento
 * simulado — não há upload real de arquivo nesta versão de estudo.
 */
export function UploadForm() {
  const [priority, setPriority] = useState<JobPriority>('Default')
  const [rows, setRows] = useState(500)
  const [error, setError] = useState<string | null>(null)
  const enqueue = useEnqueueJob()

  async function handleSubmit(e: React.FormEvent) {
    e.preventDefault()
    setError(null)
    const parsed = schema.safeParse({ priority, rows })
    if (!parsed.success) {
      setError('Entrada inválida.')
      return
    }
    try {
      await enqueue.mutateAsync(parsed.data)
    } catch (err) {
      setError(extractApiError(err))
    }
  }

  return (
    <form
      onSubmit={handleSubmit}
      className="flex flex-wrap items-end gap-4 rounded-xl border border-slate-700 bg-slate-800/60 p-4"
    >
      <div className="flex flex-col">
        <label className="mb-1 text-xs uppercase tracking-wide text-slate-400">Prioridade</label>
        <select
          className="rounded border border-slate-600 bg-slate-900 px-3 py-2 text-sm"
          value={priority}
          onChange={(e) => setPriority(e.target.value as JobPriority)}
        >
          <option value="Critical">Crítica</option>
          <option value="Default">Padrão</option>
          <option value="Low">Baixa</option>
        </select>
      </div>

      <div className="flex flex-col">
        <label className="mb-1 text-xs uppercase tracking-wide text-slate-400">Linhas</label>
        <input
          type="number"
          min={1}
          max={50_000}
          className="w-32 rounded border border-slate-600 bg-slate-900 px-3 py-2 text-sm"
          value={rows}
          onChange={(e) => setRows(Number(e.target.value))}
        />
      </div>

      <button
        type="submit"
        disabled={enqueue.isPending}
        className="rounded bg-sky-500 px-4 py-2 text-sm font-medium text-white hover:bg-sky-400 disabled:cursor-not-allowed disabled:bg-slate-600"
      >
        {enqueue.isPending ? 'Enfileirando...' : 'Enfileirar job'}
      </button>

      {error && <p className="text-sm text-red-400">{error}</p>}
    </form>
  )
}
