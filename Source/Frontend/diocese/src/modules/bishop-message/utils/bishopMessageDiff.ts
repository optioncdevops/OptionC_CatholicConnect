import { isRichText } from '@app/utilities/richText'
import type { BishopMessageDiff, BishopMessageDiffRow, BishopMessageDiffSegment } from '../types/BishopMessage.types'

/**
 * The most table cells one comparison may fill (old items x new items, after the common start and end are removed). It is checked before the table is allocated, so a
 * very large change costs a bounded time (a few milliseconds) and memory (3 MB of 16-bit counts) and never freezes the tab. Because of this bound the comparison needs no Web Worker.
 */
export const MAX_DIFF_CELLS = 1_500_000

/** The most cells all the word-level comparisons of one message pair may fill together (several large paragraphs cannot add up to a freeze). */
export const MAX_DIFF_TOTAL_CELLS = MAX_DIFF_CELLS * 4

type StepKind = 'same' | 'added' | 'removed'

interface DiffStep {
  kind: StepKind
  value: string
}

/** The edit script of two lists. */
export interface ListDiff {
  steps: DiffStep[]
  /** True when the table limit was hit and the middle part is shown as replaced (all removed, then all added). */
  approximate: boolean
}

/** The cells still available to the word-level comparisons of one message pair. */
interface Budget {
  cells: number
}

/** Splits a text into words, each keeping the white space that follows it (and the white space before the first), so joining the tokens gives the text back exactly. */
export const tokens = (text: string): string[] => text.match(/\s*\S+\s*|\s+/g) ?? []

/** The word of a token without its white space: two tokens are the same when their words are. */
const wordOf = (token: string): string => token.trim()

/** The number of words in a text. */
const countWords = (text: string): number => (text.match(/\S+/g) ?? []).length

/**
 * The shortest edit script of two lists: the common start and end are cut off first, then a longest-common-subsequence table (one flat 16-bit array) is filled for what is left,
 * unless it would exceed `limit` cells (then the middle is returned as replaced). `same` steps carry the new item, so the new spacing is kept.
 */
export function diffLists(oldItems: readonly string[], newItems: readonly string[], keyOf: (item: string) => string = (item) => item, limit: number = MAX_DIFF_CELLS): ListDiff {
  const oldKeys = oldItems.map(keyOf)
  const newKeys = newItems.map(keyOf)
  let start = 0
  while (start < oldKeys.length && start < newKeys.length && oldKeys[start] === newKeys[start]) start += 1
  let oldEnd = oldKeys.length
  let newEnd = newKeys.length
  while (oldEnd > start && newEnd > start && oldKeys[oldEnd - 1] === newKeys[newEnd - 1]) {
    oldEnd -= 1
    newEnd -= 1
  }
  const steps: DiffStep[] = []
  for (let k = 0; k < start; k += 1) steps.push({ kind: 'same', value: newItems[k] ?? '' })

  const rows = oldEnd - start
  const cols = newEnd - start
  let approximate = false
  if (rows === 0 || cols === 0 || (rows + 1) * (cols + 1) > limit) {
    approximate = rows > 0 && cols > 0
    for (let i = start; i < oldEnd; i += 1) steps.push({ kind: 'removed', value: oldItems[i] ?? '' })
    for (let j = start; j < newEnd; j += 1) steps.push({ kind: 'added', value: newItems[j] ?? '' })
  } else {
    const width = cols + 1
    const table = new Uint16Array((rows + 1) * width)
    for (let i = rows - 1; i >= 0; i -= 1) {
      for (let j = cols - 1; j >= 0; j -= 1) {
        table[i * width + j] = oldKeys[start + i] === newKeys[start + j]
          ? (table[(i + 1) * width + j + 1] ?? 0) + 1
          : Math.max(table[(i + 1) * width + j] ?? 0, table[i * width + j + 1] ?? 0)
      }
    }
    let i = 0
    let j = 0
    while (i < rows && j < cols) {
      if (oldKeys[start + i] === newKeys[start + j]) {
        steps.push({ kind: 'same', value: newItems[start + j] ?? '' })
        i += 1
        j += 1
      } else if ((table[(i + 1) * width + j] ?? 0) >= (table[i * width + j + 1] ?? 0)) {
        steps.push({ kind: 'removed', value: oldItems[start + i] ?? '' })
        i += 1
      } else {
        steps.push({ kind: 'added', value: newItems[start + j] ?? '' })
        j += 1
      }
    }
    for (; i < rows; i += 1) steps.push({ kind: 'removed', value: oldItems[start + i] ?? '' })
    for (; j < cols; j += 1) steps.push({ kind: 'added', value: newItems[start + j] ?? '' })
  }
  for (let k = 0; k < oldItems.length - oldEnd; k += 1) steps.push({ kind: 'same', value: newItems[newEnd + k] ?? '' })
  return { steps, approximate }
}

/** The word-level pieces of one paragraph that changed (neighbouring pieces of the same kind are joined); `approximate` is true when the paragraph is shown as replaced. */
export function diffWords(oldText: string, newText: string, budget: Budget = { cells: MAX_DIFF_TOTAL_CELLS }): { segments: BishopMessageDiffSegment[]; approximate: boolean } {
  const oldTokens = tokens(oldText)
  const newTokens = tokens(newText)
  const result = diffLists(oldTokens, newTokens, wordOf, Math.min(MAX_DIFF_CELLS, budget.cells))
  if (!result.approximate) budget.cells -= (oldTokens.length + 1) * (newTokens.length + 1)
  const segments: BishopMessageDiffSegment[] = []
  for (const step of result.steps) {
    const last = segments.at(-1)
    if (last?.kind === step.kind) last.text += step.value
    else segments.push({ kind: step.kind, text: step.value })
  }
  return { segments, approximate: result.approximate }
}

/** Collapses the white space of a line and trims it. */
const tidy = (text: string): string => text.replace(/\s+/g, ' ').trim()

/** Tags that start and end a block of text (a line break between blocks). */
const BLOCK = new Set(['P', 'DIV', 'H1', 'H2', 'H3', 'H4', 'H5', 'H6', 'LI', 'UL', 'OL', 'BLOCKQUOTE', 'PRE', 'TABLE', 'TR', 'TD', 'TH', 'SECTION', 'ARTICLE'])

/**
 * The lines of a stored message for a comparison, one per block (paragraph, div, heading, list item, quote) and per line break, with the white space collapsed and empty lines
 * dropped. Only text nodes are read (`textContent`), so no markup or script of the message is ever inserted into the page.
 */
export function bishopMessageParagraphs(message: string | null | undefined): string[] {
  const source = message ?? ''
  if (!isRichText(source)) return source.split(/\r?\n/).map(tidy).filter((line) => line !== '')
  const lines: string[] = []
  let buffer = ''
  const flush = () => {
    const line = tidy(buffer)
    if (line !== '') lines.push(line)
    buffer = ''
  }
  const walk = (node: Node) => {
    if (node.nodeType === 3) {
      buffer += node.textContent ?? ''
      return
    }
    if (node.nodeType !== 1) return
    const name = (node as Element).tagName
    if (name === 'SCRIPT' || name === 'STYLE') return
    if (name === 'BR') {
      flush()
      return
    }
    const block = BLOCK.has(name)
    if (block) flush()
    node.childNodes.forEach(walk)
    if (block) flush()
  }
  walk(new DOMParser().parseFromString(source, 'text/html').body)
  flush()
  return lines
}

/**
 * Compares two versions of the message paragraph by paragraph: equal paragraphs are kept, a removed paragraph followed by an added one is a changed paragraph shown with its
 * word-level differences, the rest are added or removed whole. The summary counts the real differences; when no word changed but the saved markup differs it says so. A change
 * too large for the table limit is shown as replaced paragraphs and `approximate` is true.
 */
export function compareBishopMessages(oldMessage: string, newMessage: string): BishopMessageDiff {
  return compareParagraphs(bishopMessageParagraphs(oldMessage), bishopMessageParagraphs(newMessage), oldMessage.trim() !== newMessage.trim())
}

/** The comparison of two lists of paragraphs (the part of `compareBishopMessages` that needs no DOM). */
export function compareParagraphs(oldParagraphs: readonly string[], newParagraphs: readonly string[], markupDiffers: boolean): BishopMessageDiff {
  const list = diffLists(oldParagraphs, newParagraphs)
  const budget: Budget = { cells: MAX_DIFF_TOTAL_CELLS }
  const rows: BishopMessageDiffRow[] = []
  let approximate = list.approximate
  let wordsAdded = 0
  let wordsRemoved = 0
  let paragraphsUpdated = 0
  let paragraphsAdded = 0
  let paragraphsRemoved = 0
  const steps = list.steps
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
    const pairs = list.approximate ? 0 : Math.min(removed.length, added.length)
    for (let k = 0; k < pairs; k += 1) {
      const words = diffWords(removed[k] ?? '', added[k] ?? '', budget)
      approximate ||= words.approximate
      wordsAdded += words.segments.filter((s) => s.kind === 'added').reduce((total, s) => total + countWords(s.text), 0)
      wordsRemoved += words.segments.filter((s) => s.kind === 'removed').reduce((total, s) => total + countWords(s.text), 0)
      paragraphsUpdated += 1
      rows.push({ kind: 'changed', segments: words.segments })
    }
    for (const text of removed.slice(pairs)) {
      wordsRemoved += countWords(text)
      paragraphsRemoved += 1
      rows.push({ kind: 'removed', segments: [{ kind: 'removed', text }] })
    }
    for (const text of added.slice(pairs)) {
      wordsAdded += countWords(text)
      paragraphsAdded += 1
      rows.push({ kind: 'added', segments: [{ kind: 'added', text }] })
    }
  }
  const noWordChanged = paragraphsUpdated + paragraphsAdded + paragraphsRemoved === 0
  return {
    rows,
    approximate,
    summary: { paragraphsUpdated, paragraphsAdded, paragraphsRemoved, wordsAdded, wordsRemoved, formattingOnly: noWordChanged && markupDiffers },
  }
}
