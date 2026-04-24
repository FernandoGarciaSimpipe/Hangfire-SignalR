import { HubConnectionState } from '@microsoft/signalr'
import { useContext } from 'react'
import { JobList } from '../components/JobList'
import { UploadForm } from '../components/UploadForm'
import { useAuth } from '../hooks/useAuth'
import { useJobsQuery } from '../hooks/useJobs'
import { SignalRContext } from '../context/SignalRContext'
import { API_BASE_URL } from '../api/httpClient'

export function DashboardPage() {
  const { auth, logout } = useAuth()
  const { state } = useContext(SignalRContext)
  const jobs = useJobsQuery()

  const hubLabel: Record<HubConnectionState, string> = {
    [HubConnectionState.Connected]: 'SignalR conectado',
    [HubConnectionState.Connecting]: 'Conectando...',
    [HubConnectionState.Disconnected]: 'Desconectado',
    [HubConnectionState.Disconnecting]: 'Desconectando...',
    [HubConnectionState.Reconnecting]: 'Reconectando...',
  }

  return (
    <div className="mx-auto max-w-6xl px-4 py-8">
      <header className="mb-6 flex items-center justify-between">
        <div>
          <h1 className="text-2xl font-semibold">Hangfire + SignalR Study</h1>
          <p className="text-sm text-slate-400">
            Logado como <span className="text-slate-200">{auth?.email}</span>
            {auth?.role === 'admin' && (
              <>
                {' · '}
                <a
                  href={`${API_BASE_URL}/hangfire`}
                  target="_blank"
                  rel="noreferrer"
                  className="text-sky-400 hover:underline"
                >
                  abrir Hangfire Dashboard
                </a>
              </>
            )}
          </p>
        </div>
        <div className="flex items-center gap-3">
          <span
            className={`rounded-full px-2 py-0.5 text-xs ring-1 ring-inset ${
              state === HubConnectionState.Connected
                ? 'bg-emerald-500/20 text-emerald-200 ring-emerald-500/40'
                : 'bg-amber-500/20 text-amber-200 ring-amber-500/40'
            }`}
          >
            {hubLabel[state]}
          </span>
          <button
            onClick={logout}
            className="rounded border border-slate-600 px-3 py-1 text-sm text-slate-300 hover:bg-slate-700"
          >
            Sair
          </button>
        </div>
      </header>

      <section className="mb-6">
        <h2 className="mb-2 text-sm font-semibold uppercase tracking-wide text-slate-400">
          Enfileirar novo job
        </h2>
        <UploadForm />
      </section>

      <section>
        <h2 className="mb-2 text-sm font-semibold uppercase tracking-wide text-slate-400">
          Meus jobs
        </h2>
        <JobList jobs={jobs.data ?? []} loading={jobs.isLoading} />
      </section>
    </div>
  )
}
