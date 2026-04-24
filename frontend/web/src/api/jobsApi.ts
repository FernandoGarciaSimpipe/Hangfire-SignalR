import { httpClient } from './httpClient'
import type { EnqueueJobPayload, Job } from '../types/job'

export const jobsApi = {
  list() {
    return httpClient.get<Job[]>('/api/jobs').then((r) => r.data)
  },
  get(id: string) {
    return httpClient.get<Job>(`/api/jobs/${id}`).then((r) => r.data)
  },
  enqueue(payload: EnqueueJobPayload) {
    return httpClient.post<Job>('/api/jobs', payload).then((r) => r.data)
  },
  cancel(id: string) {
    return httpClient.post<Job>(`/api/jobs/${id}/cancel`).then((r) => r.data)
  },
  retry(id: string) {
    return httpClient.post<Job>(`/api/jobs/${id}/retry`).then((r) => r.data)
  },
  /**
   * Baixa o .xlsx gerado e dispara o download no navegador.
   * Faz a requisição autenticada via axios e cria um blob URL temporário —
   * evita expor o JWT na URL.
   */
  async download(id: string, fileName = `report_${id}.xlsx`) {
    const res = await httpClient.get<Blob>(`/api/jobs/${id}/download`, {
      responseType: 'blob',
    })
    const url = URL.createObjectURL(res.data)
    const a = document.createElement('a')
    a.href = url
    a.download = fileName
    document.body.appendChild(a)
    a.click()
    a.remove()
    URL.revokeObjectURL(url)
  },
}
