import { useState } from 'react'
import { Pencil, Trash2, X } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Fact, Grid, Heading, Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Button, ConfirmDialog, Icon, Modal, Spinner } from '@app/components/ui'
import { useCalendarReadings, useDeleteCalendarItem } from '../../hooks/useParishCalendar'
import type { ParishCalendarEntry } from '../../types/ParishCalendar.types'
import { CALENDAR_ITEM_SOURCE, CALENDAR_SOURCES, LITURGY_READING_SOURCE, entryDetailLines, readingLines } from '../../utils/parishCalendarUtils'

export interface CalendarEntryModalProps {
  entry: ParishCalendarEntry
  /** The day that was clicked (`yyyy-MM-dd`): a recurring item and a mass come once per day. */
  day: string
  categoryName: string | undefined
  canWrite: boolean
  pageTitle: string
  onClose: () => void
}

/**
 * The details of one entry of the calendar. A calendar item can be edited or deleted here (with the right to write); an entry of another page shows where it
 * is changed; a reading shows its texts, read for its day.
 */
export function CalendarEntryModal({ entry, day, categoryName, canWrite, pageTitle, onClose }: CalendarEntryModalProps) {
  //#region Hooks
  const navigate = useNavigate()
  const isItem = entry.sourceKind === CALENDAR_ITEM_SOURCE
  const isReading = entry.sourceKind === LITURGY_READING_SOURCE
  const readings = useCalendarReadings(isReading ? day : undefined)
  const remove = useDeleteCalendarItem()
  //#endregion

  //#region States
  const [confirming, setConfirming] = useState(false)
  const reading = readings.data?.find((item) => item.id === entry.sourceId)
  const note = CALENDAR_SOURCES[entry.sourceKind].note
  //#endregion

  //#region Handlers
  const confirmDelete = async () => {
    try {
      notify.result(pageTitle, await remove.mutateAsync(entry.sourceId))
      setConfirming(false)
      onClose()
    } catch (e) {
      notify.failure(pageTitle, e)
    }
  }
  //#endregion

  //#region Render
  return (
    <>
      <Modal
        id="dlgCalendarEntry"
        open
        onClose={onClose}
        title={entry.title}
        size="lg"
        footer={
          <Row gap={2} justify="center" wrap>
            <Show when={isItem && canWrite}>
              <Button id="btnDeleteCalendarItem" variant="outline" startIcon={<Icon as={Trash2} />} onClick={() => { setConfirming(true) }}>Delete</Button>
              <Button id="btnEditCalendarItem" startIcon={<Icon as={Pencil} />} onClick={() => { void navigate('/edit-calendar-item', { state: { id: entry.sourceId } }) }}>Edit</Button>
            </Show>
            <Button id="btnCancelCalendarEntry" variant="outline" startIcon={<Icon as={X} />} onClick={onClose}>Cancel</Button>
          </Row>
        }
      >
        <Stack gap={5}>
          <Grid cols={2}>
            {entryDetailLines(entry, day, categoryName).map((line) => (
              <Fact key={line.id} id={line.id} label={line.label} value={line.value} multiline={line.id === 'txtEntryNotes'} />
            ))}
          </Grid>
          <Show when={note !== ''}>
            <Alert tone="info">{note}</Alert>
          </Show>
          <Show when={isReading}>
            <Stack gap={3}>
              <Heading level={4}>Readings</Heading>
              <Show when={readings.isLoading}>
                <Spinner label="Loading Readings" />
              </Show>
              <Show when={readings.error}>
                <Alert tone="danger" title={pageTitle}>{errorMessage(readings.error)}</Alert>
              </Show>
              {reading ? readingLines(reading).map((line) => <Fact key={line.id} id={line.id} label={line.label} value={line.value} multiline />) : null}
              <Show when={!readings.isLoading && !readings.error && !reading}>
                <Text tone="muted">The texts of this reading are not available.</Text>
              </Show>
            </Stack>
          </Show>
        </Stack>
      </Modal>
      <ConfirmDialog
        id="dlgDeleteCalendarItem"
        open={confirming}
        title="Delete Calendar Item"
        message={`${entry.title} will be deleted. This cannot be undone.`}
        confirmLabel="Delete"
        tone="danger"
        loading={remove.isPending}
        onConfirm={() => { void confirmDelete() }}
        onCancel={() => { setConfirming(false) }}
      />
    </>
  )
  //#endregion
}
