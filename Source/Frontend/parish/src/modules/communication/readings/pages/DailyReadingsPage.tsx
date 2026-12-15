import { useState } from 'react'
import { useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { BookOpen, Calendar, ChevronLeft, ChevronRight, Copy, ExternalLink, Printer } from '@app/components/icons/fontAwesome'
import { Row, Show, Stack, Text } from '@app/components/layout'
import { ReadingLayout, ReadingNav, ReadingSection } from '@app/components/prayer'
import { Alert, Button, EmptyState, Icon, Skeleton } from '@app/components/ui'
import { TextLink } from '@app/components/ui/TextLink'
import { Card } from '@app/components/workspace'
import { formatLongDate, isoDatePart, shiftIsoDate, todayIsoDate } from '@app/utilities/dateFormat'
import { intToText } from '@app/utilities/valueConvert'
import { useReadingsByDate } from '../hooks/useReadings'
import { GOSPEL_TEXT_DEFAULT_STEP, GOSPEL_TEXT_SIZES, READING_KIND, orderedReadings, readingAnchorId, readingDateFromState, readingEmptyText, readingKindLabel, readingSectionKind, readingsAsText } from '../utils/readingUtils'

const PAGE_TITLE = 'Daily Readings'

/**
 * The full Daily Readings page (`/bible-readings`), opened by Read More on the Bible Readings tab: the liturgical day with the date, a toolbar (previous day, today, next day, text size,
 * copy, print), the list of the day's readings with the translation credit, and every reading in full (the psalm with its response). The day comes from the router state (F-22), else today.
 */
export default function DailyReadingsPage() {
  //#region Hooks
  const navigate = useNavigate()
  const location = useLocation()
  const [date, setDate] = useState(readingDateFromState(location.state))
  const [step, setStep] = useState(GOSPEL_TEXT_DEFAULT_STEP)
  const day = useReadingsByDate(date)
  //#endregion

  //#region Handlers
  const data = day.data
  const shownDate = date === '' ? todayIsoDate() : date
  const moveDay = (days: number) => { setDate(shiftIsoDate(shownDate, 0, days)) }
  const lastStep = GOSPEL_TEXT_SIZES.length - 1
  const copyReadings = () => { if (data) void navigator.clipboard.writeText(readingsAsText(data)) }
  //#endregion

  //#region Render
  const readings = data ? orderedReadings(data) : []
  const isEmpty = !day.isLoading && !day.error && readings.length === 0
  const textSize = GOSPEL_TEXT_SIZES[step]
  return (
    <Stack gap={4}>
      <Card
        id="cardDailyReadingsHeader"
        title={data && data.title !== '' ? data.title : PAGE_TITLE}
        icon={<Icon as={BookOpen} />}
        header="band"
        actions={
          <Row gap={2} wrap>
            <Button id="btnDailyReadingsPrevious" size="sm" variant="outline" aria-label="Previous Day" startIcon={<Icon as={ChevronLeft} />} onClick={() => { moveDay(-1) }} />
            <Button id="btnDailyReadingsToday" size="sm" variant="outline" startIcon={<Icon as={Calendar} />} onClick={() => { setDate('') }}>Today</Button>
            <Button id="btnDailyReadingsNext" size="sm" variant="outline" aria-label="Next Day" startIcon={<Icon as={ChevronRight} />} onClick={() => { moveDay(1) }} />
            <Button id="btnDailyReadingsSmaller" size="sm" variant="outline" aria-label="Smaller Text" disabled={step <= 0} onClick={() => { setStep(Math.max(step - 1, 0)) }}>A-</Button>
            <Button id="btnDailyReadingsNormal" size="sm" variant="outline" aria-label="Normal Text" onClick={() => { setStep(GOSPEL_TEXT_DEFAULT_STEP) }}>A</Button>
            <Button id="btnDailyReadingsLarger" size="sm" variant="outline" aria-label="Larger Text" disabled={step >= lastStep} onClick={() => { setStep(Math.min(step + 1, lastStep)) }}>A+</Button>
            <Button id="btnDailyReadingsCopy" size="sm" variant="outline" startIcon={<Icon as={Copy} />} disabled={readings.length === 0} onClick={copyReadings}>Copy</Button>
            <Button id="btnDailyReadingsPrint" size="sm" variant="outline" startIcon={<Icon as={Printer} />} disabled={readings.length === 0} onClick={() => { window.print() }}>Print</Button>
            <Button id="btnDailyReadingsBack" size="sm" variant="outline" onClick={() => { void navigate('/prayer') }}>Back</Button>
          </Row>
        }
      >
        <Text id="txtDailyReadingsDate" weight="semibold">{formatLongDate(data ? isoDatePart(data.readingDate) : shownDate)}</Text>
      </Card>
      <Show when={day.error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(day.error)}</Alert>
      </Show>
      <Show when={day.isLoading}>
        <Skeleton height="lg" />
      </Show>
      <Show when={isEmpty}>
        <Card id="cardDailyReadingsEmpty" title={PAGE_TITLE} icon={<Icon as={BookOpen} />} header="band">
          <EmptyState title="No Readings" description={readingEmptyText(shownDate)} icon={<Icon as={BookOpen} />} />
        </Card>
      </Show>
      <Show when={data && readings.length > 0}>
        {data ? (
          <ReadingLayout
            rail={
              <ReadingNav items={readings.map((reading) => ({ id: readingAnchorId(reading.kind), label: readingKindLabel(reading.kind), reference: reading.reference }))}>
                <Show when={data.translation !== ''}>
                  <Stack gap={1}>
                    <Text size="xs" weight="semibold">Translation</Text>
                    <Text size="sm">{data.translation}</Text>
                    <Text size="xs" tone="muted">Readings from the USCCB Daily Bible Reading feed, shown unaltered and read-only with attribution. All rights remain with their owners.</Text>
                  </Stack>
                </Show>
                <Show when={data.sourceUrl !== ''}>
                  <Row gap={1}>
                    <TextLink id="lnkDailyReadingsUsccb" href={data.sourceUrl}>View On USCCB</TextLink>
                    <Icon as={ExternalLink} />
                  </Row>
                </Show>
              </ReadingNav>
            }
          >
            {readings.map((reading) => (
              <ReadingSection
                key={`reading-${intToText(reading.kind)}`}
                id={readingAnchorId(reading.kind)}
                label={readingKindLabel(reading.kind)}
                reference={reading.reference}
                response={reading.kind === READING_KIND.psalm ? reading.summary : ''}
                text={reading.text === '' && reading.kind !== READING_KIND.psalm ? reading.summary : reading.text}
                kind={readingSectionKind(reading.kind)}
                size={textSize}
              />
            ))}
          </ReadingLayout>
        ) : null}
      </Show>
    </Stack>
  )
  //#endregion
}
