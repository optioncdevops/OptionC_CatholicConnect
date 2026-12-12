import { useEffect, useRef, useState } from 'react'
import { AI_CHAT_DISPLAY } from '../validators/AIAssistant.validator'

/**
 * Copies a text to the clipboard. `copied` is true for a moment after a successful copy (the button shows it with its icon, no text is written); a refused copy (no permission, a page that is not secure) goes to
 * `onError`, which the page shows as a toast with the browser's own text.
 */
export const useAIChatCopy = (onError: (error: unknown) => void) => {
  const [copied, setCopied] = useState(false)
  const timer = useRef<number | undefined>(undefined)

  useEffect(() => () => { window.clearTimeout(timer.current) }, [])

  const copy = async (text: string): Promise<void> => {
    try {
      await navigator.clipboard.writeText(text)
      setCopied(true)
      window.clearTimeout(timer.current)
      timer.current = window.setTimeout(() => { setCopied(false) }, AI_CHAT_DISPLAY.copiedMs)
    } catch (e) {
      onError(e)
    }
  }

  return { copied, copy }
}
