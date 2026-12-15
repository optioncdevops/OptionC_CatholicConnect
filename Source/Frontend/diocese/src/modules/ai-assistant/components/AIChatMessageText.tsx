import { Fragment } from 'react'
import { Row, Stack, Text } from '@app/components/layout'
import { parseAIChatBlocks, splitBoldText } from '../utils/aiAssistantUtils'

export interface AIChatMessageTextProps {
  /** The text of an assistant message; headings, bullet and numbered lists, paragraphs and `**bold**` are read, every other character is shown as written. */
  text: string
}

/** The pieces of one line of text: the words the assistant marked with double asterisks are drawn bold, the rest is plain text. */
function InlineText({ text }: { text: string }) {
  //#region Render
  return (
    <>
      {splitBoldText(text).map((part) => (part.bold ? <Text key={part.start} as="strong" weight="semibold">{part.text}</Text> : <Fragment key={part.start}>{part.text}</Fragment>))}
    </>
  )
  //#endregion
}

/**
 * The text of an assistant bubble. A plain answer (one paragraph) is drawn as it always was, with its bold words and line breaks. An answer with a heading, a list or several paragraphs is drawn block by block:
 * a heading as a bold line, a bulleted or numbered list with its markers, a paragraph as text. Only shared layout components are used, so no markup of the model's text ever becomes HTML.
 */
export function AIChatMessageText({ text }: AIChatMessageTextProps) {
  //#region Render
  const blocks = parseAIChatBlocks(text)
  if (blocks.length === 0 || (blocks.length === 1 && blocks[0]?.kind === 'paragraph')) return <InlineText text={text} />
  return (
    <Stack gap={2}>
      {blocks.map((block) => {
        if (block.kind === 'heading') return <Text key={block.line} as="p" weight="semibold"><InlineText text={block.text} /></Text>
        if (block.kind === 'paragraph') return <Text key={block.line} as="p"><InlineText text={block.text} /></Text>
        return (
          <Stack key={block.line} as={block.ordered ? 'ol' : 'ul'} gap={1}>
            {block.items.map((item) => (
              <Row key={item.line} as="li" align="start" gap={2}>
                <Text as="span" tone="muted">{item.marker}</Text>
                <Text as="p" breakWords><InlineText text={item.text} /></Text>
              </Row>
            ))}
          </Stack>
        )
      })}
    </Stack>
  )
  //#endregion
}
