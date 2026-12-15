import { useEffect, useMemo, useState } from 'react'
import { AI_CHAT_REVEAL } from '../validators/AIAssistant.validator'

/** The answers already shown in full in this browser tab (their conversation and message key), so an answer is revealed once, never again when the person comes back to it. */
const shownInFull = new Set<string>()

const WORD_WITH_SPACE = /\S+\s*/g
const MOTION_QUERY = '(prefers-reduced-motion: reduce)'

/** What the thread draws for an answer. */
export interface AIChatReveal {
  /** The part of the answer to draw now: the whole text when it is not being revealed. */
  text: string
  /** True while the answer is being revealed: the copy button, the cards and the suggested questions wait for the end. */
  revealing: boolean
  /** How many word groups are shown so far (it changes with every step, for the scroll key of the thread). */
  shownWords: number
}

/**
 * Reveals a new answer in steps, as if it were typed: its words appear in groups every `AI_CHAT_REVEAL.stepMs`, in at most `AI_CHAT_REVEAL.maxMs` whatever its length. Only an answer that just arrived is revealed
 * (`enabled`; an answer read from the server is drawn at once), never twice, never when the person asked for less motion, and a key press or a click shows the rest at once. The timer and the listeners end with
 * the reveal or when the thread goes away.
 * @param id What identifies the answer (its conversation and message key).
 * @param text The whole answer.
 * @param enabled True only for the answer that just arrived.
 */
export const useAIChatReveal = (id: string, text: string, enabled: boolean): AIChatReveal => {
  //#region States
  const [progress, setProgress] = useState({ id: '', count: 0 })
  //#endregion

  //#region Functions
  const words = useMemo(() => text.match(WORD_WITH_SPACE) ?? [], [text])
  const calm = globalThis.matchMedia(MOTION_QUERY).matches
  const count = progress.id === id ? progress.count : 0
  const done = shownInFull.has(id) || count >= words.length
  const revealing = enabled && !calm && !done && words.length > 0
  //#endregion

  //#region Effects
  useEffect(() => {
    if (enabled && done) shownInFull.add(id)
  }, [enabled, done, id])

  useEffect(() => {
    if (!revealing) return undefined
    const group = Math.max(1, Math.ceil(words.length / (AI_CHAT_REVEAL.maxMs / AI_CHAT_REVEAL.stepMs)))
    const timer = globalThis.setInterval(() => {
      setProgress((current) => ({ id, count: Math.min((current.id === id ? current.count : 0) + group, words.length) }))
    }, AI_CHAT_REVEAL.stepMs)
    const showAll = () => { setProgress({ id, count: words.length }) }
    document.addEventListener('keydown', showAll)
    document.addEventListener('pointerdown', showAll)
    return () => {
      globalThis.clearInterval(timer)
      document.removeEventListener('keydown', showAll)
      document.removeEventListener('pointerdown', showAll)
    }
  }, [revealing, id, words.length])
  //#endregion

  return { text: revealing ? words.slice(0, count).join('') : text, revealing, shownWords: revealing ? count : -1 }
}
