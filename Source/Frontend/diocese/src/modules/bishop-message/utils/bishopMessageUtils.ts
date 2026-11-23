import type { PageQuery } from '@app/api/unwrapEnvelope'
import type { TableState } from '@app/components/dataTable'
import { richTextToParagraphs } from '@app/utilities/richText'
import type {
  BishopMessage,
  BishopMessageDiff,
  BishopMessageDiffRow,
  BishopMessageDiffSegment,
  BishopMessageFormValues,
  BishopMessageHistoryQuery,
  BishopMessageInput,
} from '../types/BishopMessage.types'

/** The page title and toast title of the Bishop's Message screen. */
export const BISHOP_MESSAGE_TITLE = "Bishop's Message"

/** The route of the Bishop's Message screen (also the menu route that carries the feature right). */
export const BISHOP_MESSAGE_PATH = '/bishop-message'

/** The change types of a version, as the API sends them. */
export const BISHOP_MESSAGE_CHANGE = Object.freeze({ created: 1, updated: 2, restored: 3 } as const)

/** Fills the form from the API record. */
export const toBishopMessageFormValues = (message: BishopMessage): BishopMessageFormValues => ({ message: message.message })

/** The body of a save call: the text trimmed and the version the person saw (a newer one is refused by the API). */
export const toBishopMessageInput = (values: BishopMessageFormValues, versionNo: number | undefined): BishopMessageInput => ({
  message: values.message.trim(),
  ...(versionNo !== undefined && versionNo > 0 ? { expectedVersionNo: versionNo } : {}),
})

/** The query of the Message History from the table state and the filters (the page number counts from 1; a blank filter is left out). */
export const toBishopMessageHistoryQuery = (state: TableState, dateFrom: string, dateTo: string): BishopMessageHistoryQuery => {
  const base: PageQuery = { pageNumber: state.pageIndex + 1, pageSize: state.pageSize }
  return {
    ...base,
    ...(state.search.trim() !== '' ? { search: state.search.trim() } : {}),
    ...(dateFrom !== '' ? { dateFrom } : {}),
    ...(dateTo !== '' ? { dateTo } : {}),
  }
}

/** Splits a text into words and the white space between them, so a comparison keeps the spacing. */
const tokens = (text: string): string[] => text.split(/(\s+)/).filter((token) => token !== '')

/**
 * The longest common run of two lists as a table of lengths, then the walk back that tells which items are the same, which only the old list has and which only the new one has.
 * Used for paragraphs and for words, so both comparisons share one algorithm.
 */
export function diffLists(oldItems: readonly string[], newItems: readonly string[]): { kind: 'same' | 'added' | 'removed'; value: string }[] {
  const lengths = Array.from({ length: oldItems.length + 1 }, () => new Array<number>(newItems.length + 1).fill(0))
  const lengthAt = (i: number, j: number): number => lengths[i]?.[j] ?? 0
  for (let i = oldItems.length - 1; i >= 0; i -= 1) {
    for (let j = newItems.length - 1; j >= 0; j -= 1) {
      const row = lengths[i]
      if (row) row[j] = oldItems[i] === newItems[j] ? lengthAt(i + 1, j + 1) + 1 : Math.max(lengthAt(i + 1, j), lengthAt(i, j + 1))
    }
  }
  const steps: { kind: 'same' | 'added' | 'removed'; value: string }[] = []
  let i = 0
  let j = 0
  while (i < oldItems.length && j < newItems.length) {
    const oldItem = oldItems[i] ?? ''
    const newItem = newItems[j] ?? ''
    if (oldItem === newItem) {
      steps.push({ kind: 'same', value: oldItem })
      i += 1
      j += 1
    } else if (lengthAt(i + 1, j) >= lengthAt(i, j + 1)) {
      steps.push({ kind: 'removed', value: oldItem })
      i += 1
    } else {
      steps.push({ kind: 'added', value: newItem })
      j += 1
    }
  }
  for (; i < oldItems.length; i += 1) steps.push({ kind: 'removed', value: oldItems[i] ?? '' })
  for (; j < newItems.length; j += 1) steps.push({ kind: 'added', value: newItems[j] ?? '' })
  return steps
}

/** The word-level pieces of one paragraph that changed (neighbouring pieces of the same kind are joined). */
export function diffWords(oldText: string, newText: string): BishopMessageDiffSegment[] {
  const segments: BishopMessageDiffSegment[] = []
  for (const step of diffLists(tokens(oldText), tokens(newText))) {
    const last = segments.at(-1)
    if (last?.kind === step.kind) last.text += step.value
    else segments.push({ kind: step.kind, text: step.value })
  }
  return segments
}

/** The number of words (not spaces) in the pieces of the given kind. */
const wordsOf = (segments: readonly BishopMessageDiffSegment[], kind: 'added' | 'removed'): number =>
  segments.filter((segment) => segment.kind === kind).reduce((total, segment) => total + tokens(segment.text).filter((token) => token.trim() !== '').length, 0)

/**
 * Compares two versions of the message paragraph by paragraph: equal paragraphs are kept, a removed paragraph followed by an added one is a changed paragraph shown with its
 * word-level differences, the rest are added or removed whole. The summary counts the real differences; when no word changed but the saved markup differs it says so.
 */
export function compareBishopMessages(oldMessage: string, newMessage: string): BishopMessageDiff {
  const steps = diffLists(richTextToParagraphs(oldMessage), richTextToParagraphs(newMessage))
  const rows: BishopMessageDiffRow[] = []
  let wordsAdded = 0
  let wordsRemoved = 0
  let paragraphsUpdated = 0
  let paragraphsAdded = 0
  let paragraphsRemoved = 0
  let index = 0
  while (index < steps.length) {
    const step = steps[index]
    if (step === undefined) break
    if (step.kind === 'same') {
      rows.push({ kind: 'same', segments: [{ kind: 'same', text: step.value }] })
      index += 1
      continue
    }
    const removed: string[] = []
    const added: string[] = []
    for (let next = steps[index]; next !== undefined && next.kind !== 'same'; next = steps[index]) {
      if (next.kind === 'removed') removed.push(next.value)
      else added.push(next.value)
      index += 1
    }
    const pairs = Math.min(removed.length, added.length)
    for (let k = 0; k < pairs; k += 1) {
      const segments = diffWords(removed[k] ?? '', added[k] ?? '')
      wordsAdded += wordsOf(segments, 'added')
      wordsRemoved += wordsOf(segments, 'removed')
      paragraphsUpdated += 1
      rows.push({ kind: 'changed', segments })
    }
    for (const text of removed.slice(pairs)) {
      wordsRemoved += tokens(text).filter((token) => token.trim() !== '').length
      paragraphsRemoved += 1
      rows.push({ kind: 'removed', segments: [{ kind: 'removed', text }] })
    }
    for (const text of added.slice(pairs)) {
      wordsAdded += tokens(text).filter((token) => token.trim() !== '').length
      paragraphsAdded += 1
      rows.push({ kind: 'added', segments: [{ kind: 'added', text }] })
    }
  }
  const noWordChanged = paragraphsUpdated + paragraphsAdded + paragraphsRemoved === 0
  return {
    rows,
    summary: { paragraphsUpdated, paragraphsAdded, paragraphsRemoved, wordsAdded, wordsRemoved, formattingOnly: noWordChanged && oldMessage.trim() !== newMessage.trim() },
  }
}
