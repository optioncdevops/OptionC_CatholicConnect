import { Fragment } from 'react'
import { Text } from '@app/components/layout'
import { splitBoldText } from '../utils/aiAssistantUtils'

export interface AIChatMessageTextProps {
  /** The text of an assistant message; only `**bold**` is read, every other character is shown as written. */
  text: string
}

/** The text of an assistant bubble: labels, names and key figures the assistant marked with double asterisks are drawn bold, the rest is plain text (the bubble keeps its line breaks). */
export function AIChatMessageText({ text }: AIChatMessageTextProps) {
  //#region Render
  const parts = splitBoldText(text)
  if (!parts.some((part) => part.bold)) return <>{text}</>
  return (
    <>
      {parts.map((part) => (part.bold ? <Text key={part.start} as="strong" weight="semibold">{part.text}</Text> : <Fragment key={part.start}>{part.text}</Fragment>))}
    </>
  )
  //#endregion
}
