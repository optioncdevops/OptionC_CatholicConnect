/**
 * Hooks that several event modules use and that belong to no feature: the last chosen event, the identity of an add or edit page and the
 * unsaved-changes question. Plain hooks with no feature knowledge, so that they can move to `src/app/hooks` unchanged (rule F-19).
 */
export { useLastEvent, type LastEvent } from './hooks/useLastEvent'
export { useOpenLastEvent } from './hooks/useOpenLastEvent'
export { useRouteIdentity, type RouteIdentity } from './hooks/useRouteIdentity'
export { useUnsavedChangesGuard, type UnsavedChangesDialogProps } from './hooks/useUnsavedChangesGuard'
export { EventBand, type EventBandProps } from './components/EventBand'
export { EventSummaryNote, type EventSummaryNoteProps } from './components/EventSummaryNote'
export { LastEventNote } from './components/LastEventNote'
export { EventMoreMenu, type EventMoreMenuProps } from './components/EventMoreMenu'
export type { EventBandData } from './services/eventBandService'
export { useEventBand, useEventCurrency } from './hooks/useEventBand'
export { useMergedSections, type MergedSectionItem, type MergedSections } from './hooks/useMergedSections'
export { MergedSectionsNav, type MergedSectionsNavProps } from './components/MergedSectionsNav'
export { toCurrencyOptions, type CurrencyRow } from './utils/currencyOptions'
export { answerColumns, answerKey, type AnswerQuestion, type AnswerValue } from './utils/answerColumns'
export { loadAllPages, EXPORT_PAGE_SIZE, type ExportPage } from './utils/exportAllPages'
export { eventPickLabel, type EventPickLabelSource } from './utils/eventPickLabel'
