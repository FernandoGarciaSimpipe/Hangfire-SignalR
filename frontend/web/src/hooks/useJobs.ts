import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { jobsApi } from '../api/jobsApi'
import type { EnqueueJobPayload } from '../types/job'

export const jobsQueryKey = ['jobs'] as const

export function useJobsQuery() {
  return useQuery({
    queryKey: jobsQueryKey,
    queryFn: jobsApi.list,
    refetchInterval: 5_000, // fallback caso o SignalR esteja desconectado
    staleTime: 1_000,
  })
}

export function useEnqueueJob() {
  const qc = useQueryClient()
  return useMutation({
    mutationFn: (payload: EnqueueJobPayload) => jobsApi.enqueue(payload),
    onSuccess: () => qc.invalidateQueries({ queryKey: jobsQueryKey }),
  })
}

export function useCancelJob() {
  const qc = useQueryClient()
  return useMutation({
    mutationFn: (id: string) => jobsApi.cancel(id),
    onSuccess: () => qc.invalidateQueries({ queryKey: jobsQueryKey }),
  })
}

export function useRetryJob() {
  const qc = useQueryClient()
  return useMutation({
    mutationFn: (id: string) => jobsApi.retry(id),
    onSuccess: () => qc.invalidateQueries({ queryKey: jobsQueryKey }),
  })
}
