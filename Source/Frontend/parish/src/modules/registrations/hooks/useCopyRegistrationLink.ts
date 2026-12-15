import { useEffect, useRef, useState } from 'react'
import { REGISTRATION_LINK_DISPLAY } from '../validators/Registration.validator'

/**
 * Copies the registration link to the clipboard (the Copy Link button of New Registrations, 2026-12-14). `copied` is true for a moment after a successful
 * copy (the button shows it with its icon, no text is written); a refused copy (no permission, a page that is not secure) goes to `onError`, which the page
 * shows as a toast with the browser's own text.
 */
export const useCopyRegistrationLink = (onError: (error: unknown) => void) => {
  const [copied, setCopied] = useState(false)
  const timer = useRef<number | undefined>(undefined)

  useEffect(() => () => { window.clearTimeout(timer.current) }, [])

  const copy = async (text: string): Promise<void> => {
    try {
      await navigator.clipboard.writeText(text)
      setCopied(true)
      window.clearTimeout(timer.current)
      timer.current = window.setTimeout(() => { setCopied(false) }, REGISTRATION_LINK_DISPLAY.copiedMs)
    } catch (e) {
      onError(e)
    }
  }

  return { copied, copy }
}
