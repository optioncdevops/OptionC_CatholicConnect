import { useCallback, useEffect, useRef, useState } from 'react'
import { keepPreviousData, skipToken, useQuery, useQueryClient } from '@tanstack/react-query'
import { cfrSyncService } from '../services/cfrSyncService'
import type { CfrSyncEntityRef, CfrSyncKind, CfrSyncListQuery, CfrSyncProgress, CfrSyncRunOptions, CfrSyncRunOutcome } from '../types/CfrSync.types'
import { addBatchToProgress, emptyCfrSyncProgress, runCfrSyncLoop, type CfrSyncKindConfig } from '../utils/cfrSyncUtils'
import { CFR_SYNC_MESSAGES, validateCfrSyncEntity } from '../validators/CfrSync.validator'

/** Query keys of the CFR sync module: one place, so the end of a run invalidates exactly what it changed. Every key holds the kind, so the two pages never share a cache entry. */
export const cfrSyncKeys = {
  all: (kind: CfrSyncKind) => ['cfr-sync', kind] as const,
  status: (kind: CfrSyncKind) => ['cfr-sync', kind, 'status'] as const,
  list: (kind: CfrSyncKind, query: CfrSyncListQuery) => ['cfr-sync', kind, 'list', query] as const,
  audit: (kind: CfrSyncKind, entity: CfrSyncEntityRef) => ['cfr-sync', kind, 'audit', entity.entityType, entity.entityId] as const,
}

/** The overview at the top of the page. */
export const useCfrSyncStatus = (config: CfrSyncKindConfig) =>
  useQuery({ queryKey: cfrSyncKeys.status(config.kind), queryFn: () => cfrSyncService.status(config.controller), select: (result) => result.data })

/** The table; the previous rows stay while the next page, sort, search or filter loads. `enabled` is false while the search text is longer than the API takes. */
export const useCfrSyncList = (config: CfrSyncKindConfig, query: CfrSyncListQuery, enabled: boolean) =>
  useQuery({ queryKey: cfrSyncKeys.list(config.kind, query), queryFn: () => cfrSyncService.list(config.controller, query), select: (result) => result.data, placeholderData: keepPreviousData, enabled })

/** The history of one entity; it is fetched only for a chosen row. */
export const useCfrSyncAudit = (config: CfrSyncKindConfig, entity: CfrSyncEntityRef | undefined) =>
  useQuery({
    queryKey: entity ? cfrSyncKeys.audit(config.kind, entity) : ['cfr-sync', config.kind, 'audit', 'none'],
    queryFn: entity ? () => cfrSyncService.audit(config.controller, entity) : skipToken,
    select: (result) => result.data,
    retry: false,
  })

/** What the run hook gives the page. */
export interface CfrSyncRunControl {
  /** The progress of the current or the latest run, or `undefined` before the first one. */
  progress: CfrSyncProgress | undefined
  /** True from the start of a run (or a retry) until it ends: the page disables every other action meanwhile. */
  isRunning: boolean
  /** True after Stop was pressed and before the current batch has ended. */
  stopRequested: boolean
  /** Runs the batches of one run, one call after the other, until nothing remains or Stop is pressed; resolves with how it ended. */
  start: (options: CfrSyncRunOptions) => Promise<CfrSyncRunOutcome>
  /** Asks the loop to stop after the batch in flight. */
  stop: () => void
  /** Pushes one row again and shows its result as the progress. */
  retryRow: (entity: CfrSyncEntityRef) => Promise<CfrSyncRunOutcome>
}

/**
 * The run of the CFR sync: one batch per call (at most 25 rows), looped by `runCfrSyncLoop` with the run id and the cursor of each answer, the live progress, and a Stop that ends the
 * loop after the current batch. A real run or retry refreshes the overview and the table when it ends (a preview changes nothing). A run still in flight when the page is left stops
 * after its batch. Messages and toasts are the page's: the outcome carries the last answer.
 */
export function useCfrSyncRun(config: CfrSyncKindConfig): CfrSyncRunControl {
  const client = useQueryClient()
  const [progress, setProgress] = useState<CfrSyncProgress>()
  const [isRunning, setIsRunning] = useState(false)
  const [stopRequested, setStopRequested] = useState(false)
  const runningRef = useRef(false)
  const stopRef = useRef(false)

  useEffect(() => () => { stopRef.current = true }, [])

  const refresh = useCallback(() => client.invalidateQueries({ queryKey: cfrSyncKeys.all(config.kind) }), [client, config.kind])

  const start = useCallback(async (options: CfrSyncRunOptions): Promise<CfrSyncRunOutcome> => {
    if (runningRef.current) return { state: 'failed', progress: emptyCfrSyncProgress(options.dryRun), error: new Error(CFR_SYNC_MESSAGES.runInProgress) }
    runningRef.current = true
    stopRef.current = false
    setStopRequested(false)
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
    if (!options.dryRun || outcome.state === 'failed') await refresh()
    return outcome
  }, [refresh, config.controller])

  const stop = useCallback(() => {
    if (!runningRef.current) return
    stopRef.current = true
    setStopRequested(true)
  }, [])

  const retryRow = useCallback(async (entity: CfrSyncEntityRef): Promise<CfrSyncRunOutcome> => {
    const empty = emptyCfrSyncProgress(false)
    const problem = validateCfrSyncEntity(config.kind, entity)
    if (problem) return { state: 'failed', progress: empty, error: new Error(problem) }
    if (runningRef.current) return { state: 'failed', progress: empty, error: new Error(CFR_SYNC_MESSAGES.runInProgress) }
    runningRef.current = true
    setIsRunning(true)
    try {
      const last = await cfrSyncService.retry(config.controller, entity)
      const done = addBatchToProgress(empty, last.data)
      setProgress(done)
      return { state: 'completed', progress: done, last }
    } catch (error) {
      return { state: 'failed', progress: empty, error }
    } finally {
      runningRef.current = false
      setIsRunning(false)
      await refresh()
    }
  }, [refresh, config.kind, config.controller])

  return { progress, isRunning, stopRequested, start, stop, retryRow }
}
