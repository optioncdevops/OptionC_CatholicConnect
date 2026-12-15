import { useEffect, useState } from 'react'
import { Row, Text } from '@app/components/layout'
import { Button, Spinner } from '@app/components/ui'
import { AI_CHAT_REVEAL, AI_CHAT_WAIT_STEPS } from '../validators/AIAssistant.validator'

export interface AIChatWaitingProps {
  /** Stops the wait: the request is canceled and the message goes back to the box. */
  onStop: () => void
}

/** The content of the waiting bubble: the loader, a status line that moves on every few seconds (read aloud politely) and the Stop button. */
export function AIChatWaiting({ onStop }: AIChatWaitingProps) {
  //#region States
  const [step, setStep] = useState(0)
  //#endregion

  //#region Effects
  useEffect(() => {
    const timer = globalThis.setInterval(() => { setStep((current) => Math.min(current + 1, AI_CHAT_WAIT_STEPS.length - 1)) }, AI_CHAT_REVEAL.waitStepMs)
    return () => { globalThis.clearInterval(timer) }
  }, [])
  //#endregion

  //#region Render
  return (
    <Row gap={3} aria-live="polite">
      <Spinner label="Waiting For Reply" />
      <Text as="span" tone="muted">{AI_CHAT_WAIT_STEPS[step]}</Text>
      <Button id="btnStopAIChat" size="xs" variant="ghost" onClick={onStop}>Stop</Button>
    </Row>
  )
  //#endregion
}
