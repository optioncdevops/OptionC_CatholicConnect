import { useMemo, useState } from 'react'
import { BookOpen, ExternalLink, ZoomOut } from '@app/components/icons/fontAwesome'
import { Row, Show, Stack, Text } from '@app/components/layout'
import { ScripturePassage } from '@app/components/prayer'
import { Button, Icon } from '@app/components/ui'
import { Card } from '@app/components/workspace'
import { TextLink } from '@app/components/ui/TextLink'
import type { MassReading } from '../../types/Reading.types'
import { GOSPEL_TEXT_DEFAULT_STEP, GOSPEL_TEXT_SIZES, parseGospelVerses } from '../../utils/readingUtils'
import { LectioDivinaModal } from './LectioDivinaModal'

interface GospelCardProps {
  gospel: MassReading
  sourceUrl: string
}

/** Today's Gospel card: A- and A+ text size, the Gospel text, the translation note, the link to all readings and the Lectio Divina dialog. */
export function GospelCard({ gospel, sourceUrl }: GospelCardProps) {
  //#region States
  const [step, setStep] = useState(GOSPEL_TEXT_DEFAULT_STEP)
  const [lectioOpen, setLectioOpen] = useState(false)
  const verses = useMemo(() => parseGospelVerses(gospel.text), [gospel.text])
  //#endregion

  //#region Render
  const lastStep = GOSPEL_TEXT_SIZES.length - 1
  const hasText = gospel.text !== ''
  return (
    <Card
      id="cardTodaysGospel"
      title={gospel.reference === '' ? 'Today\u2019s Gospel' : `Today\u2019s Gospel \u00b7 ${gospel.reference}`}
      icon={<Icon as={BookOpen} />}
      header="band"
      actions={hasText ? (
        <Row gap={2}>
          <Button id="btnGospelSmaller" size="sm" variant="outline" aria-label="Smaller Text" disabled={step <= 0} startIcon={<Icon as={ZoomOut} />} onClick={() => { setStep(Math.max(step - 1, 0)) }}>A-</Button>
          <Button id="btnGospelLarger" size="sm" variant="outline" aria-label="Larger Text" disabled={step >= lastStep} onClick={() => { setStep(Math.min(step + 1, lastStep)) }}>A+</Button>
        </Row>
      ) : undefined}
    >
      <Stack gap={4}>
        <Show when={verses.length > 0}>
          <ScripturePassage id="txtGospelPassage" verses={verses} size={GOSPEL_TEXT_SIZES[step]} />
        </Show>
        <Show when={hasText && verses.length === 0}>
          <Text id="txtGospelText" size={GOSPEL_TEXT_SIZES[step]}>{gospel.text}</Text>
        </Show>
        <Show when={gospel.textNote !== ''}>
          <Text id="txtGospelNote" size="xs" tone="muted">{gospel.textNote}</Text>
        </Show>
        <Row gap={3} wrap>
          <Show when={sourceUrl !== ''}>
            <Row gap={1}>
              <TextLink id="lnkAllReadingsUsccb" href={sourceUrl}>All Readings At USCCB</TextLink>
              <Icon as={ExternalLink} />
            </Row>
          </Show>
          <Button id="btnLectioDivina" variant="outline" startIcon={<Icon as={BookOpen} />} onClick={() => { setLectioOpen(true) }}>Pray With Lectio Divina</Button>
        </Row>
      </Stack>
      <Show when={lectioOpen}>
        <LectioDivinaModal reference={gospel.reference} onClose={() => { setLectioOpen(false) }} />
      </Show>
    </Card>
  )
  //#endregion
}
