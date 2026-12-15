import { useEffect, useState } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { readingService } from '../services/readingService'
import type { ReadingPlanItemInput } from '../types/Reading.types'
import { toPlanList } from '../utils/readingUtils'

/** Query keys of the Bible Readings module. */
export const readingKeys = {
  today: ['readings', 'today'] as const,
  plan: ['readings', 'plan'] as const,
}

/** The readings of the Mass of today. */
export const useTodayReadings = () =>
  useQuery({ queryKey: readingKeys.today, queryFn: () => readingService.getToday(), select: (result) => result.data })

/** The readings of one day (`yyyy-MM-dd`; empty for today) with their full text. */
export const useReadingsByDate = (date: string) =>
  useQuery({ queryKey: [...readingKeys.today, 'day', date], queryFn: () => readingService.getByDate(date), select: (result) => result.data })

/** Every reading plan that runs today with the member's progress. */
export const useReadingPlan = () =>
  useQuery({ queryKey: readingKeys.plan, queryFn: () => readingService.getPlan(), select: (result) => toPlanList(result.data) })

export function useCheckPlanItem() {
  const client = useQueryClient()
  return useMutation({ mutationFn: (input: ReadingPlanItemInput): Promise<ApiResult<null>> => readingService.checkPlanItem(input), onSuccess: () => client.invalidateQueries({ queryKey: readingKeys.plan }) })
}

/**
 * A client-side countdown in whole seconds: `start` runs it down from `seconds`, `reset` stops it and returns to `seconds`. It stops by itself at zero.
 */
export function useCountdown(seconds: number) {
  const [remaining, setRemaining] = useState(seconds)
  const [running, setRunning] = useState(false)

  useEffect(() => {
    if (!running) return undefined
    const timer = window.setInterval(() => {
      setRemaining((current) => Math.max(current - 1, 0))
    }, 1000)
    return () => { window.clearInterval(timer) }
  }, [running])

  const active = running && remaining > 0
  const start = () => {
    setRemaining((current) => (current <= 0 ? seconds : current))
    setRunning(true)
  }
  const reset = () => {
    setRunning(false)
    setRemaining(seconds)
  }
  return { remaining, running: active, start, reset }
}
