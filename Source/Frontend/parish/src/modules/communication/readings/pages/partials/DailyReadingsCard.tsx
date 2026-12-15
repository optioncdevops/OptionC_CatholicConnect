import { useState } from 'react'
import { useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { ArrowRight, BookOpen, Calendar, ChevronLeft, ChevronRight, Copy, Printer } from '@app/components/icons/fontAwesome'
import { Row, Show, Stack, Text } from '@app/components/layout'
import { ReadingLayout, ReadingNav, ReadingPanel } from '@app/components/prayer'
import { Alert, Button, EmptyState, Icon, Skeleton } from '@app/components/ui'
import { Card } from '@app/components/workspace'
import { formatLongDate, isoDatePart, shiftIsoDate, todayIsoDate } from '@app/utilities/dateFormat'
import { intToText } from '@app/utilities/valueConvert'
import { useReadingsByDate } from '../../hooks/useReadings'
import type { DailyReadingsState } from '../../types/Reading.types'
import { DAILY_READINGS_PATH, GOSPEL_TEXT_DEFAULT_STEP, GOSPEL_TEXT_SIZES, READING_KIND, READING_PREVIEW_LINES, orderedReadings, readingAnchorId, readingEmptyText, readingKindLabel, readingSectionKind, readingTextLines } from '../../utils/readingUtils'

const CARD_TITLE = 'Today’s Mass Readings'

/**
 * The Mass readings of the Bible Readings tab: the day and its date with previous day, Today and next day, the rail "In Today's Readings" (pick a reading), and beside it the chosen
 * reading with its reference, the first lines of its text, A- and A+, Copy, Print and Read More, which opens the full readings page (`/bible-readings`) for the same day. The footer
 * shows the translation and a link to the next reading.
 */
export function DailyReadingsCard() {
  //#region Hooks
  const navigate = useNavigate()
  const [date, setDate] = useState('')
  const [chosenKind, setChosenKind] = useState(0)
  const [step, setStep] = useState(GOSPEL_TEXT_DEFAULT_STEP)
  const day = useReadingsByDate(date)
  //#endregion

  //#region Handlers
  const data = day.data
  const readings = data ? orderedReadings(data) : []
  const chosen = readings.find((reading) => reading.kind === chosenKind) ?? readings[0]
  const next = chosen ? readings[readings.indexOf(chosen) + 1] : undefined
  const shownDate = date === '' ? todayIsoDate() : date
  const moveDay = (days: number) => { setDate(shiftIsoDate(shownDate, 0, days)); setChosenKind(0) }
  const lastStep = GOSPEL_TEXT_SIZES.length - 1
  const lines = chosen ? readingTextLines(chosen.text) : []
  const preview = (lines.length > 0 ? lines.slice(0, READING_PREVIEW_LINES) : [chosen?.kind === READING_KIND.psalm ? '' : (chosen?.summary ?? '')]).filter((line) => line !== '').join('\n')
  const copyReading = () => { if (chosen) void navigator.clipboard.writeText([readingKindLabel(chosen.kind), chosen.reference, ...lines].filter((part) => part !== '').join('\n')) }
  const readMore = () => {
    const state: DailyReadingsState = { date: data ? isoDatePart(data.readingDate) : shownDate }
    void navigate(DAILY_READINGS_PATH, { state })
  }
  //#endregion

  //#region Render
  const isEmpty = !day.isLoading && !day.error && readings.length === 0
  return (
    <Card
      id="cardDailyReadings"
      title={CARD_TITLE}
      icon={<Icon as={BookOpen} />}
      header="band"
      actions={
        <Row gap={2}>
          <Button id="btnDailyReadingsPrevious" size="sm" variant="outline" aria-label="Previous Day" startIcon={<Icon as={ChevronLeft} />} onClick={() => { moveDay(-1) }} />
          <Button id="btnDailyReadingsToday" size="sm" variant="outline" startIcon={<Icon as={Calendar} />} onClick={() => { setDate(''); setChosenKind(0) }}>Today</Button>
          <Button id="btnDailyReadingsNext" size="sm" variant="outline" aria-label="Next Day" startIcon={<Icon as={ChevronRight} />} onClick={() => { moveDay(1) }} />
        </Row>
      }
    >
      <Stack gap={4}>
        <Stack gap={1}>
          <Text id="txtDailyReadingsDay" as="h2" size="xl" weight="bold">{data && data.title !== '' ? data.title : 'Readings For Mass'}</Text>
          <Text id="txtDailyReadingsDate" tone="muted">{formatLongDate(data ? isoDatePart(data.readingDate) : shownDate)}</Text>
        </Stack>
        <Show when={day.error}>
          <Alert tone="danger" title={CARD_TITLE}>{errorMessage(day.error)}</Alert>
        </Show>
        <Show when={day.isLoading}>
          <Skeleton height="lg" />
        </Show>
        <Show when={isEmpty}>
          <EmptyState title="No Readings" description={readingEmptyText(shownDate)} icon={<Icon as={BookOpen} />} />
        </Show>
        <Show when={data && chosen}>
          {data && chosen ? (
            <ReadingLayout
              rail={
                <ReadingNav
                  items={readings.map((reading) => ({ id: readingAnchorId(reading.kind), label: readingKindLabel(reading.kind), reference: reading.reference }))}
                  selectedId={readingAnchorId(chosen.kind)}
                  onSelect={(id) => { setChosenKind(readings.find((reading) => readingAnchorId(reading.kind) === id)?.kind ?? 0) }}
                />
              }
            >
              <ReadingPanel
                id={`panelDailyReading${intToText(chosen.kind)}`}
                label={readingKindLabel(chosen.kind)}
                reference={chosen.reference}
                response={chosen.kind === READING_KIND.psalm ? chosen.summary : ''}
                text={preview}
                kind={readingSectionKind(chosen.kind)}
                size={GOSPEL_TEXT_SIZES[step]}
                actions={
                  <>
                    <Button id="btnDailyReadingsSmaller" size="sm" variant="outline" aria-label="Smaller Text" disabled={step <= 0} onClick={() => { setStep(Math.max(step - 1, 0)) }}>A-</Button>
                    <Button id="btnDailyReadingsLarger" size="sm" variant="outline" aria-label="Larger Text" disabled={step >= lastStep} onClick={() => { setStep(Math.min(step + 1, lastStep)) }}>A+</Button>
                    <Button id="btnDailyReadingsCopy" size="sm" variant="outline" startIcon={<Icon as={Copy} />} onClick={copyReading}>Copy</Button>
                    <Button id="btnDailyReadingsPrint" size="sm" variant="outline" startIcon={<Icon as={Printer} />} onClick={() => { window.print() }}>Print</Button>
                  </>
                }
                more={<Button id="btnDailyReadingsReadMore" onClick={readMore}>Read More</Button>}
                footer={
                  <>
                    <Text as="span" tone="muted">{data.translation}</Text>
                    <Show when={next}>
                      {next ? <Button id="btnDailyReadingsNextReading" variant="ghost" endIcon={<Icon as={ArrowRight} />} onClick={() => { setChosenKind(next.kind) }}>{`Next: ${readingKindLabel(next.kind)}`}</Button> : null}
                    </Show>
                  </>
                }
              />
            </ReadingLayout>
          ) : null}
        </Show>
      </Stack>
    </Card>
  )
  //#endregion
}
