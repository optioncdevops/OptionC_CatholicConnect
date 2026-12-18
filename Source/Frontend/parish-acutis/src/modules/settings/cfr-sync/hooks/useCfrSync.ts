import { useCallback, useEffect, useRef, useState } from 'react'
import { keepPreviousData, useQuery, useQueryClient } from '@tanstack/react-query'
import { cfrSyncService } from '../services/cfrSyncService'
import type { CfrSyncHistoryQuery, CfrSyncKind, CfrSyncListQuery, CfrSyncProgress, CfrSyncRunOptions, CfrSyncRunOutcome, CfrSyncRunState } from '../types/CfrSync.types'
import { emptyCfrSyncProgress, runCfrSyncLoop, type CfrSyncKindConfig } from '../utils/cfrSyncUtils'
import { CFR_SYNC_MESSAGES } from '../validators/CfrSync.validator'

/** Query keys of the CFR sync module: one place, so the end of a run invalidates exactly what it changed. Every key holds the kind, so the two pages never share a cache entry. */
export const cfrSyncKeys = {
  all: (kind: CfrSyncKind) => ['cfr-sync', kind] as const,
  status: (kind: CfrSyncKind) => ['cfr-sync', kind, 'status'] as const,
  list: (kind: CfrSyncKind, query: CfrSyncListQuery) => ['cfr-sync', kind, 'list', query] as const,
  history: (kind: CfrSyncKind, query: CfrSyncHistoryQuery) => ['cfr-sync', kind, 'history', query] as const,
}

/** The overview at the top of the page. */
export const useCfrSyncStatus = (config: CfrSyncKindConfig) =>
  useQuery({ queryKey: cfrSyncKeys.status(config.kind), queryFn: () => cfrSyncService.status(config.controller), select: (result) => result.data })

/** The table of the organizations; the previous rows stay while the next page, sort, search or filter loads. `enabled` is false while the search text is longer than the API takes. */
export const useCfrSyncList = (config: CfrSyncKindConfig, query: CfrSyncListQuery, enabled: boolean) =>
  useQuery({ queryKey: cfrSyncKeys.list(config.kind, query), queryFn: () => cfrSyncService.list(config.controller, query), select: (result) => result.data, placeholderData: keepPreviousData, enabled })

/** The history table (every push of the page, newest first); the previous rows stay while the next page, sort, search or filter loads. `enabled` is false while the search text is longer than the API takes. */
export const useCfrSyncHistory = (config: CfrSyncKindConfig, query: CfrSyncHistoryQuery, enabled: boolean) =>
  useQuery({ queryKey: cfrSyncKeys.history(config.kind, query), queryFn: () => cfrSyncService.history(config.controller, query), select: (result) => result.data, placeholderData: keepPreviousData, enabled })

/** What the run hook gives the page. */
export interface CfrSyncRunControl {
  /** The progress of the current or the latest run, or `undefined` before the first one (or after `clear`). */
  progress: CfrSyncProgress | undefined
  /** True from the start of a run until it ends: the page disables every other action meanwhile. */
  isRunning: boolean
  /** True after Stop was pressed and before the current batch has ended. */
  stopRequested: boolean
  /** How the latest run ended, or `undefined` while it goes on (or before the first one). */
  finished: CfrSyncRunState | undefined
  /** Runs the batches of one run, one call after the other, until nothing remains or Stop is pressed; resolves with how it ended. */
  start: (options: CfrSyncRunOptions) => Promise<CfrSyncRunOutcome>
  /** Asks the loop to stop after the batch in flight. */
  stop: () => void
  /** Hides the statistics of the latest run (only when no run is going on). */
  clear: () => void
}

/**
 * The run of the CFR sync: one batch per call (at most 25 rows), looped by `runCfrSyncLoop` with the run id and the cursor of each answer, the live progress, and a Stop that ends the
 * loop after the current batch. A run refreshes the overview, the table and the history when it ends. A run still in flight when the page is left stops after its batch.
 * Messages and toasts are the page's: the outcome carries the last answer.
 */
export function useCfrSyncRun(config: CfrSyncKindConfig): CfrSyncRunControl {
  const client = useQueryClient()
  const [progress, setProgress] = useState<CfrSyncProgress>()
  const [isRunning, setIsRunning] = useState(false)
  const [stopRequested, setStopRequested] = useState(false)
  const [finished, setFinished] = useState<CfrSyncRunState>()
  const runningRef = useRef(false)
  const stopRef = useRef(false)

  useEffect(() => () => { stopRef.current = true }, [])

  const refresh = useCallback(() => client.invalidateQueries({ queryKey: cfrSyncKeys.all(config.kind) }), [client, config.kind])

  const start = useCallback(async (options: CfrSyncRunOptions): Promise<CfrSyncRunOutcome> => {
    if (runningRef.current) return { state: 'failed', progress: emptyCfrSyncProgress(options.dryRun), error: new Error(CFR_SYNC_MESSAGES.runInProgress) }
    runningRef.current = true
    stopRef.current = false
    setStopRequested(false)
    setFinished(undefined)
    setIsRunning(true)
    setProgress(emptyCfrSyncProgress(options.dryRun))
    const outcome = await runCfrSyncLoop(options, {
      send: (input) => cfrSyncService.run(config.controller, input),
      onProgress: setProgress,
      shouldStop: () => stopRef.current,
    })
    setProgress(outcome.progress)
    runningRef.current = false
    setIsRunning(false)
    setStopRequested(false)
    setFinished(outcome.state)
    await refresh()
    return outcome
  }, [refresh, config.controller])

  const stop = useCallback(() => {
    if (!runningRef.current) return
    stopRef.current = true
    setStopRequested(true)
  }, [])

  const clear = useCallback(() => {
    if (runningRef.current) return
    setProgress(undefined)
    setFinished(undefined)
  }, [])

  return { progress, isRunning, stopRequested, finished, start, stop, clear }
}
